using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Http11Probe.Response;

public static class ResponseParser
{
    private static readonly Regex StatusLine = new(@"\GHTTP/\d\.\d (\d{3})");

    /// <summary>
    /// Goes through the bytes message by message and returns the status of the second final (non-1xx) response, if there
    /// is one. It stops where a message has no usable framing: everything behind it is then part of its body.
    /// </summary>
    private static int? FindSecondFinalStatus(string text)
    {
        var finalResponses = 0;
        int? position = 0;

        while (position is { } start && StatusLine.Match(text, start) is { Success: true } match)
        {
            var status = int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
            if (status >= 200 && ++finalResponses == 2)
                return status;

            var headerEnd = text.IndexOf("\r\n\r\n", start, StringComparison.Ordinal);
            position = headerEnd < 0 ? null : FindMessageEnd(text, text[start..headerEnd], headerEnd + 4, status);
        }

        return null;
    }

    private static int? FindMessageEnd(string text, string headers, int body, int status)
    {
        // A response to HEAD has no body, whatever its Content-Length says: the next status line follows at once.
        if (status is < 200 or 204 or 304 || StatusLine.IsMatch(text, body))
            return body;

        if (Regex.IsMatch(headers, @"\r\nTransfer-Encoding:[^\r]*chunked", RegexOptions.IgnoreCase))
        {
            while (true)
            {
                var lineEnd = text.IndexOf("\r\n", body, StringComparison.Ordinal);
                if (lineEnd < 0 || !int.TryParse(text[body..lineEnd].Split(';')[0].Trim(), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var size))
                    return null;

                if (size == 0)
                {
                    var trailerEnd = text.IndexOf("\r\n\r\n", lineEnd, StringComparison.Ordinal);
                    return trailerEnd < 0 ? null : trailerEnd + 4;
                }

                if (size < 0 || size > text.Length - lineEnd - 4)
                    return null;
                body = lineEnd + 2 + size + 2;
            }
        }

        var length = Regex.Match(headers, @"\r\nContent-Length:[ \t]*(\d+)", RegexOptions.IgnoreCase);
        return length.Success && int.TryParse(length.Groups[1].Value, out var octets) && octets <= text.Length - body
            ? body + octets
            : null;
    }

    public static HttpResponse? TryParse(ReadOnlySpan<byte> data, int length)
    {
        if (length == 0)
            return null;

        var text = Encoding.ASCII.GetString(data[..length]);

        // Find end of status line
        var lineEnd = text.IndexOf('\n');
        if (lineEnd < 0)
            return null;

        var statusLine = text[..lineEnd].TrimEnd('\r');

        // Parse "HTTP/x.x SSS Reason"
        var firstSpace = statusLine.IndexOf(' ');
        if (firstSpace < 0)
            return null;

        var httpVersion = statusLine[..firstSpace];

        var rest = statusLine[(firstSpace + 1)..];
        var secondSpace = rest.IndexOf(' ');

        string statusCodeStr;
        string reasonPhrase;

        if (secondSpace >= 0)
        {
            statusCodeStr = rest[..secondSpace];
            reasonPhrase = rest[(secondSpace + 1)..];
        }
        else
        {
            statusCodeStr = rest;
            reasonPhrase = string.Empty;
        }

        if (!int.TryParse(statusCodeStr, out var statusCode))
            return null;

        // Parse headers
        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var pos = lineEnd + 1;

        while (pos < text.Length)
        {
            var nextLineEnd = text.IndexOf('\n', pos);
            if (nextLineEnd < 0)
                nextLineEnd = text.Length;

            var line = text[pos..nextLineEnd].TrimEnd('\r');

            // Empty line = end of headers
            if (line.Length == 0)
                break;

            var colonIndex = line.IndexOf(':');
            if (colonIndex > 0)
            {
                var name = line[..colonIndex].Trim();
                var value = line[(colonIndex + 1)..].Trim();

                // If duplicate header, append with comma (RFC 9110 §5.3)
                if (headers.TryGetValue(name, out var existing))
                    headers[name] = existing + ", " + value;
                else
                    headers[name] = value;
            }

            pos = nextLineEnd + 1;
        }

        // Extract body after \r\n\r\n
        string? body = null;
        var headerEnd = text.IndexOf("\r\n\r\n", StringComparison.Ordinal);
        if (headerEnd >= 0)
        {
            var bodyStart = headerEnd + 4;
            if (bodyStart < text.Length)
            {
                var bodyText = text[bodyStart..];
                body = bodyText.Length > 4096 ? bodyText[..4096] : bodyText;
            }
        }

        return new HttpResponse
        {
            StatusCode = statusCode,
            ReasonPhrase = reasonPhrase,
            HttpVersion = httpVersion,
            SecondFinalStatus = FindSecondFinalStatus(text),
            Headers = headers,
            IsEmpty = false,
            RawResponse = Truncate(text),
            Body = body
        };
    }

    /// <summary>
    /// The bytes as text for the report, for an answer that <see cref="TryParse"/> cannot read. Bytes that are not
    /// printable ASCII, as in HTTP/2 frames, are written as \xNN.
    /// </summary>
    public static string Describe(ReadOnlySpan<byte> data)
    {
        var text = new StringBuilder(data.Length);
        foreach (var b in data)
        {
            if (b is >= 0x20 and < 0x7F or (byte)'\r' or (byte)'\n' or (byte)'\t')
                text.Append((char)b);
            else
                text.Append($"\\x{b:X2}");
        }

        return Truncate(text.ToString());
    }

    private static string Truncate(string text) => text.Length > 8192
        ? text[..8192] + $"\n\n[Truncated — showing 8,192 of {text.Length:N0} bytes]"
        : text;
}
