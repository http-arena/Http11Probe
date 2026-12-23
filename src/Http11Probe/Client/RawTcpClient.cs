using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;

namespace Http11Probe.Client;

public sealed class RawTcpClient : IAsyncDisposable
{
    // Responses are read into a single fixed buffer and truncated at its size. Keep this above the
    // largest payload any test sends — 100,000 bytes (MAL-LONG-URL, MAL-LONG-HEADER-NAME,
    // MAL-LONG-HEADER-VALUE, MAL-LONG-METHOD) — so a server that echoes one back in an error
    // response doesn't get cut off and misread as a truncated reply.
    private const int ReadBufferSize = 128 * 1024;

    // A response to HEAD has no body, whatever its Content-Length says.
    private bool _sentHead;

    private Socket? _socket;
    private readonly TimeSpan _connectTimeout;
    private readonly TimeSpan _readTimeout;
    private bool _sendingSideClosed;

    public RawTcpClient(TimeSpan connectTimeout, TimeSpan readTimeout)
    {
        _connectTimeout = connectTimeout;
        _readTimeout = readTimeout;
    }

    public async Task<ConnectionState> ConnectAsync(string host, int port)
    {
        try
        {
            using var cts = new CancellationTokenSource(_connectTimeout);
            var addresses = await Dns.GetHostAddressesAsync(host, cts.Token);
            var ipv4 = Array.Find(addresses, a => a.AddressFamily == AddressFamily.InterNetwork);
            if (ipv4 is null)
                return ConnectionState.Error;

            _socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp)
            {
                NoDelay = true
            };

            await _socket.ConnectAsync(new IPEndPoint(ipv4, port), cts.Token);
            return ConnectionState.Open;
        }
        catch (OperationCanceledException)
        {
            return ConnectionState.TimedOut;
        }
        catch
        {
            return ConnectionState.Error;
        }
    }

    public async Task SendAsync(ReadOnlyMemory<byte> data)
    {
        if (_socket is null)
            throw new InvalidOperationException("Not connected.");

        _sentHead = data.Span.StartsWith("HEAD "u8);
        var sent = 0;
        while (sent < data.Length)
        {
            sent += await _socket.SendAsync(data[sent..], SocketFlags.None);
        }
    }

    /// <summary>Tells the server that no more data will come. What it still sends can be read as before.</summary>
    public void CloseSendingSide()
    {
        _sendingSideClosed = true;
        try
        {
            _socket?.Shutdown(SocketShutdown.Send);
        }
        catch (SocketException)
        {
            // The server has already reset the connection; reading reports that.
        }
    }

    public async Task<(byte[] Data, int Length, ConnectionState State, bool DrainCaughtData)> ReadResponseAsync()
    {
        if (_socket is null)
            return ([], 0, ConnectionState.Error, false);

        var buffer = new byte[ReadBufferSize];
        var totalRead = 0;

        using var cts = new CancellationTokenSource(_readTimeout);

        try
        {
            // Phase 1: Read until we have the complete headers (\r\n\r\n)
            while (totalRead < buffer.Length)
            {
                var read = await _socket.ReceiveAsync(
                    buffer.AsMemory(totalRead),
                    SocketFlags.None,
                    cts.Token);

                if (read == 0)
                    return (buffer, totalRead, ConnectionState.ClosedByServer, false);

                totalRead += read;

                if (FindHeaderTerminator(buffer.AsSpan(0, totalRead)) >= 0)
                    break;
            }

            // Phase 2: Wait briefly for the body to arrive, then drain
            await Task.Delay(100, cts.Token);
            var beforeDrain = totalRead;
            totalRead = await DrainAvailable(buffer, totalRead, cts.Token);

            // A body that is still shorter than its own framing says gets up to 1 s more
            for (var i = 0; i < 10 && !IsBodyComplete(buffer.AsSpan(0, totalRead)) && CheckConnectionState() == ConnectionState.Open; i++)
            {
                await Task.Delay(100);
                totalRead = await DrainAvailable(buffer, totalRead, CancellationToken.None);
            }
            var drainCaughtData = totalRead > beforeDrain;

            return (buffer, totalRead, ConnectionState.Open, drainCaughtData);
        }
        catch (OperationCanceledException)
        {
            return (buffer, totalRead, ConnectionState.TimedOut, false);
        }
        catch (SocketException)
        {
            return (buffer, totalRead, ConnectionState.ClosedByServer, false);
        }
        catch
        {
            return (buffer, totalRead, ConnectionState.Error, false);
        }
    }

    /// <summary>
    /// Reads on behind the first response until a second final (non-1xx) one is there, at most for <paramref name="time"/>.
    /// </summary>
    public async Task<(int Length, ConnectionState State)> ReadSecondResponseAsync(byte[] buffer, int length, TimeSpan time)
    {
        if (_socket is null)
            return (length, ConnectionState.Error);

        using var cts = new CancellationTokenSource(time);

        try
        {
            while (length < buffer.Length && Regex.Count(Encoding.Latin1.GetString(buffer, 0, length), @"HTTP/\d\.\d [2-9]\d\d") < 2)
            {
                var read = await _socket.ReceiveAsync(buffer.AsMemory(length), SocketFlags.None, cts.Token);
                if (read == 0)
                    return (length, ConnectionState.ClosedByServer);

                // The rest of the response can come in another segment.
                await Task.Delay(100);
                length = await DrainAvailable(buffer, length + read, CancellationToken.None);
            }

            return (length, ConnectionState.Open);
        }
        catch (OperationCanceledException)
        {
            return (length, ConnectionState.Open);
        }
        catch (SocketException)
        {
            return (length, ConnectionState.ClosedByServer);
        }
    }

    /// <summary>
    /// Non-blocking drain: reads whatever bytes are already in the socket buffer
    /// without waiting for more data to arrive.
    /// </summary>
    private async Task<int> DrainAvailable(byte[] buffer, int totalRead, CancellationToken ct)
    {
        if (_socket is null) return totalRead;

        while (totalRead < buffer.Length)
        {
            // Poll with zero timeout — returns true only if data is ready right now
            if (!_socket.Poll(0, SelectMode.SelectRead))
                break;

            int read;
            try
            {
                read = await _socket.ReceiveAsync(buffer.AsMemory(totalRead), SocketFlags.None, ct);
            }
            catch (SocketException)
            {
                break; // reset: keep what has arrived before it
            }

            if (read == 0) break; // peer closed
            totalRead += read;
        }

        return totalRead;
    }

    public ConnectionState CheckConnectionState()
    {
        // Socket.Connected is false after a Shutdown of our own as well, so it says nothing about the server then.
        if (_socket is null || !_socket.Connected && !_sendingSideClosed)
            return ConnectionState.ClosedByServer;

        try
        {
            // Poll for readability with zero timeout — if readable and Receive would return 0, peer closed
            if (_socket.Poll(0, SelectMode.SelectRead))
            {
                var buf = new byte[1];
                var read = _socket.Receive(buf, SocketFlags.Peek);
                return read == 0 ? ConnectionState.ClosedByServer : ConnectionState.Open;
            }

            return ConnectionState.Open;
        }
        catch
        {
            return ConnectionState.ClosedByServer;
        }
    }

    /// <summary>
    /// Polls up to <paramref name="checks"/> times (<paramref name="intervalMs"/> apart), returning as
    /// soon as the peer closes. Gives slow-to-close peers — e.g. proxies that tear the socket down shortly
    /// after responding — time to actually close, instead of a single early snapshot.
    /// What still arrives is read and dropped: unread data would hide the close behind it.
    /// </summary>
    public async Task<ConnectionState> WaitForCloseAsync(int checks, int intervalMs)
    {
        var dropped = new byte[ReadBufferSize];
        for (var i = 0; ; i++)
        {
            await DrainAvailable(dropped, 0, CancellationToken.None);
            var state = CheckConnectionState();
            if (state != ConnectionState.Open || i >= checks)
                return state;
            await Task.Delay(intervalMs);
        }
    }

    /// <summary>
    /// False if the body of the first response is shorter than its own framing says. A body without a length ends with
    /// the connection, so there is nothing to compare it with.
    /// </summary>
    private bool IsBodyComplete(ReadOnlySpan<byte> data)
    {
        var text = Encoding.Latin1.GetString(data);
        var headerEnd = text.IndexOf("\r\n\r\n", StringComparison.Ordinal);
        if (_sentHead || headerEnd < 0 || Regex.IsMatch(text, @"^HTTP/\d\.\d (1\d\d|204|304)"))
            return true;

        var headers = text[..headerEnd];
        var body = text[(headerEnd + 4)..];
        if (Regex.IsMatch(headers, @"\r\nTransfer-Encoding:[^\r]*chunked", RegexOptions.IgnoreCase))
            return Regex.IsMatch(body, @"(^|\r\n)0+[ \t]*(;[^\r\n]*)?\r\n([^\r\n]+\r\n)*\r\n");

        var length = Regex.Match(headers, @"\r\nContent-Length:[ \t]*(\d+)", RegexOptions.IgnoreCase);
        return !length.Success || !long.TryParse(length.Groups[1].Value, out var octets) || body.Length >= octets;
    }

    private static int FindHeaderTerminator(ReadOnlySpan<byte> data)
    {
        ReadOnlySpan<byte> terminator = "\r\n\r\n"u8;
        return data.IndexOf(terminator);
    }

    public async ValueTask DisposeAsync()
    {
        if (_socket is not null)
        {
            try
            {
                _socket.Shutdown(SocketShutdown.Both);
            }
            catch
            {
                // Ignore — socket may already be closed
            }

            _socket.Dispose();
            _socket = null;
        }

        await ValueTask.CompletedTask;
    }
}
