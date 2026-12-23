using System.Diagnostics;
using System.Net.Sockets;
using System.Text;
using Http11Probe.Client;
using Http11Probe.Response;
using Http11Probe.TestCases;

namespace Http11Probe.Runner;

public sealed class TestRunner
{
    private readonly TestRunOptions _options;

    // Whether waiting for a server that is down makes sense: it has accepted a connection, and we have not given up on it.
    private bool _serverSeen;

    public TestRunner(TestRunOptions options)
    {
        _options = options;
    }

    public async Task<TestRunReport> RunAsync(IEnumerable<ITestCase> testCases, Action<TestResult>? onResult = null)
    {
        var results = new List<TestResult>();
        var totalSw = Stopwatch.StartNew();

        var context = new TestContext
        {
            Host = _options.Host,
            Port = _options.Port
        };

        foreach (var testCase in testCases)
        {
            if (_options.CategoryFilter.HasValue && testCase.Category != _options.CategoryFilter.Value
                || _options.TestIdFilter is { Count: > 0 } ids && !ids.Contains(testCase.Id))
            {
                var skip = new TestResult
                {
                    TestCase = testCase,
                    Verdict = TestVerdict.Skip,
                    ConnectionState = ConnectionState.Open,
                    Duration = TimeSpan.Zero
                };
                results.Add(skip);
                continue;
            }

            var result = await RunTestAsync(testCase, context);
            results.Add(result);
            onResult?.Invoke(result);
        }

        totalSw.Stop();

        return new TestRunReport
        {
            Results = results,
            TotalDuration = totalSw.Elapsed
        };
    }

    /// <summary>
    /// Runs a test, and repeats it once if the server is down. The test that notices is not always the one that caused
    /// it: a server can die of an earlier request that it kept working on after the probe had hung up. So the server gets
    /// time to come back, and only a test that brings it down again is blamed.
    /// </summary>
    private async Task<TestResult> RunTestAsync(ITestCase testCase, TestContext context)
    {
        var result = await RunOnceAsync(testCase, context);
        if (!result.ServerDown || !_serverSeen)
            return result;

        _serverSeen = await WaitForServerAsync();
        if (!_serverSeen)
            return result;

        result = await RunOnceAsync(testCase, context);
        if (result.ServerDown)
            _serverSeen = await WaitForServerAsync();
        return result;
    }

    private async Task<TestResult> RunOnceAsync(ITestCase testCase, TestContext context) => testCase switch
    {
        SequenceTestCase seq => await RunSequenceAsync(seq, context),
        TestCase single => await RunSingleAsync(single, context),
        _ => throw new InvalidOperationException($"Unknown test case type: {testCase.GetType().Name}")
    };

    private async Task<TestResult> RunSingleAsync(TestCase testCase, TestContext context)
    {
        var sw = Stopwatch.StartNew();

        try
        {
            await using var client = new RawTcpClient(_options.ConnectTimeout, _options.ReadTimeout);
            var connectState = await client.ConnectAsync(_options.Host, _options.Port);

            if (connectState != ConnectionState.Open)
            {
                return new TestResult
                {
                    TestCase = testCase,
                    Verdict = TestVerdict.Error,
                    ConnectionState = connectState,
                    ErrorMessage = $"Failed to connect: {connectState}",
                    ServerDown = connectState == ConnectionState.Error,
                    Duration = sw.Elapsed
                };
            }

            _serverSeen = true;

            // Send the primary payload
            var payload = testCase.PayloadFactory(context);
            var rawRequest = payload.Length > 8192
                ? Encoding.ASCII.GetString(payload, 0, 8192) + $"\n\n[Truncated — showing 8,192 of {payload.Length:N0} bytes]"
                : Encoding.ASCII.GetString(payload);
            await client.SendAsync(payload);
            if (testCase.EndStreamAfterPayload)
            {
                client.CloseSendingSide();
                rawRequest += "\n\n[Sending side closed]";
            }

            // Read primary response
            var (data, length, readState, drainCaughtData) = await client.ReadResponseAsync();
            var response = ResponseParser.TryParse(data.AsSpan(), length);
            var bytesWithoutStatusLine = response is null && length > 0
                ? ResponseParser.Describe(data.AsSpan(0, length))
                : null;

            var connectionState = readState;

            if (connectionState == ConnectionState.Open)
            {
                connectionState = await ResolveCloseAsync(client, response, testCase.EndStreamAfterPayload);
            }
            if (connectionState == ConnectionState.Open)
            {
                connectionState = await WaitForLateCloseAsync(client, state => testCase.Expected.Evaluate(response, state));
            }

            var verdict = testCase.Expected.Evaluate(response, connectionState, bytesWithoutStatusLine is not null);
            var behavioralNote = testCase.BehavioralAnalyzer?.Invoke(response);

            // The verdict so far is about the first response. RFC 9110 §15 allows "exactly one" final response to a request.
            if (response?.SecondFinalStatus is { } second && !testCase.Expected.BytesAfterRequest)
            {
                // Refused twice (400, 400) and then closed: the request is still refused, so the test cannot fail for it.
                // Otherwise the server took a part of the request for another request (200, 400), served what it had just
                // refused (505, 200), or left an answer on an open connection that belongs to no request.
                var refusedTwice = response.StatusCode >= 400 && second is 400 or >= 500 && connectionState == ConnectionState.ClosedByServer;
                if (!refusedTwice)
                    verdict = TestVerdict.Fail;
                else if (verdict == TestVerdict.Pass)
                    verdict = TestVerdict.Warn;

                behavioralNote = $"Two final responses to one request: {response.StatusCode}, then {second}";
            }

            // Many tests accept a close with no response as a rejection, and a crash looks the same on the wire.
            // If the server no longer accepts connections, this request took it down: that is a failure.
            var crashed = response is null && connectionState == ConnectionState.ClosedByServer && !await IsServerAliveAsync();
            if (crashed)
            {
                verdict = TestVerdict.Fail;
                behavioralNote = CrashNote;
            }

            return new TestResult
            {
                TestCase = testCase,
                Verdict = verdict,
                Response = response,
                BytesWithoutStatusLine = bytesWithoutStatusLine,
                ConnectionState = connectionState,
                BehavioralNote = behavioralNote,
                RawRequest = rawRequest,
                DrainCaughtData = drainCaughtData,
                ServerDown = crashed,
                Duration = sw.Elapsed
            };
        }
        catch (Exception ex)
        {
            return new TestResult
            {
                TestCase = testCase,
                Verdict = TestVerdict.Error,
                ConnectionState = ConnectionState.Error,
                ErrorMessage = ex.Message,
                ServerDown = !await IsServerAliveAsync(),
                Duration = sw.Elapsed
            };
        }
    }

    private const string CrashNote = "Server stopped accepting connections after this request (crashed)";

    /// <summary>
    /// True unless the server refuses a new connection. A busy server still completes the TCP handshake (the kernel
    /// queues the connection), so a refusal right after the close means the process is gone. Checked once, at once:
    /// a restart policy can bring a crashed server back within half a second.
    /// </summary>
    private async Task<bool> IsServerAliveAsync()
    {
        await using var probe = new RawTcpClient(_options.ConnectTimeout, _options.ReadTimeout);
        return await probe.ConnectAsync(_options.Host, _options.Port) != ConnectionState.Error;
    }

    /// <summary>
    /// Waits up to 20 s for a server that is down to accept connections again (a restart policy can bring it back),
    /// so the remaining tests measure the server rather than its absence. False if it did not come back.
    /// </summary>
    private async Task<bool> WaitForServerAsync()
    {
        var sw = Stopwatch.StartNew();
        while (sw.Elapsed < TimeSpan.FromSeconds(20))
        {
            await Task.Delay(500);
            await using var probe = new RawTcpClient(_options.ConnectTimeout, _options.ReadTimeout);
            if (await probe.ConnectAsync(_options.Host, _options.Port) == ConnectionState.Open)
                return true;
        }

        return false;
    }

    private async Task<TestResult> RunSequenceAsync(SequenceTestCase seq, TestContext context)
    {
        var sw = Stopwatch.StartNew();
        var client = new RawTcpClient(_options.ConnectTimeout, _options.ReadTimeout);

        try
        {
            var connectState = await client.ConnectAsync(_options.Host, _options.Port);

            if (connectState != ConnectionState.Open)
            {
                return new TestResult
                {
                    TestCase = seq,
                    Verdict = TestVerdict.Error,
                    ConnectionState = connectState,
                    ErrorMessage = $"Failed to connect: {connectState}",
                    ServerDown = connectState == ConnectionState.Error,
                    Duration = sw.Elapsed
                };
            }

            _serverSeen = true;

            var stepResults = new List<StepResult>();
            var rawRequestParts = new List<string>();
            HttpResponse? lastResponse = null;
            var connectionState = ConnectionState.Open;
            var drainCaughtData = false;

            for (var i = 0; i < seq.Steps.Count; i++)
            {
                var step = seq.Steps[i];
                var label = step.Label ?? $"Step {i + 1}";

                if (step.NewConnection)
                {
                    await client.DisposeAsync();
                    client = new RawTcpClient(_options.ConnectTimeout, _options.ReadTimeout);
                    connectionState = await client.ConnectAsync(_options.Host, _options.Port);
                    lastResponse = null; // the result shows the answer on the last connection
                }

                if (connectionState != ConnectionState.Open)
                {
                    stepResults.Add(new StepResult
                    {
                        Label = label,
                        Executed = false,
                        ConnectionState = connectionState
                    });
                    rawRequestParts.Add($"── {label} ──\n[Not executed — connection closed]");
                    continue;
                }

                var parts = step.SendPartsFactory?.Invoke(context);
                if (parts is null)
                {
                    Func<TestContext, byte[]>? effectiveFactory = null;

                    if (step.DynamicPayloadFactory is not null)
                        effectiveFactory = ctx => step.DynamicPayloadFactory(ctx, stepResults);
                    else if (step.PayloadFactory is not null)
                        effectiveFactory = step.PayloadFactory;

                    if (effectiveFactory is null)
                        throw new InvalidOperationException($"Sequence step '{label}' has no payload factory.");

                    parts = [new SequenceSendPart { PayloadFactory = effectiveFactory }];
                }

                var partPayloads = new List<(byte[] Bytes, TimeSpan DelayAfter, string? PartLabel)>();
                foreach (var part in parts)
                {
                    var bytes = part.PayloadFactory(context);
                    partPayloads.Add((bytes, part.DelayAfter, part.Label));
                }

                string rawReq;
                if (partPayloads.Count == 1 && partPayloads[0].DelayAfter == TimeSpan.Zero && string.IsNullOrWhiteSpace(partPayloads[0].PartLabel))
                {
                    var payload = partPayloads[0].Bytes;
                    rawReq = payload.Length > 8192
                        ? Encoding.ASCII.GetString(payload, 0, 8192) + "\n\n[Truncated]"
                        : Encoding.ASCII.GetString(payload);
                }
                else
                {
                    var sb = new StringBuilder();
                    for (var pi = 0; pi < partPayloads.Count; pi++)
                    {
                        var (bytes, delayAfter, partLabel) = partPayloads[pi];
                        var partHeader = partLabel is null ? $"Part {pi + 1}" : $"Part {pi + 1} — {partLabel}";
                        var rawPart = bytes.Length > 8192
                            ? Encoding.ASCII.GetString(bytes, 0, 8192) + "\n\n[Truncated]"
                            : Encoding.ASCII.GetString(bytes);

                        sb.AppendLine($"[{partHeader}]");
                        sb.AppendLine(rawPart);

                        if (delayAfter > TimeSpan.Zero)
                            sb.AppendLine($"[Pause {delayAfter.TotalMilliseconds:0} ms]");
                    }

                    rawReq = sb.ToString().TrimEnd('\r', '\n');
                }
                rawRequestParts.Add($"── {label} ──\n{rawReq}");

                foreach (var (bytes, delayAfter, _) in partPayloads)
                {
                    try
                    {
                        await client.SendAsync(bytes);
                    }
                    catch (SocketException)
                    {
                        connectionState = ConnectionState.ClosedByServer;
                        break;
                    }
                    catch
                    {
                        connectionState = ConnectionState.Error;
                        break;
                    }

                    if (delayAfter > TimeSpan.Zero)
                    {
                        await Task.Delay(delayAfter);

                        if (client.CheckConnectionState() != ConnectionState.Open)
                        {
                            connectionState = ConnectionState.ClosedByServer;
                            break;
                        }
                    }
                }

                var (data, length, readState, drain) = await client.ReadResponseAsync();
                if (readState == ConnectionState.Open && step.WaitForSecondResponse > TimeSpan.Zero)
                    (length, readState) = await client.ReadSecondResponseAsync(data, length, step.WaitForSecondResponse);
                var response = ResponseParser.TryParse(data.AsSpan(), length);
                if (response is not null) lastResponse = response;
                connectionState = readState;
                if (drain) drainCaughtData = true;

                if (connectionState == ConnectionState.Open)
                {
                    connectionState = await ResolveCloseAsync(client, response);
                }

                StepResult Result(ConnectionState state) => new()
                {
                    Label = label,
                    Executed = true,
                    Response = response,
                    ConnectionState = state,
                    RawRequest = rawReq
                };

                if (connectionState == ConnectionState.Open && i == seq.Steps.Count - 1)
                {
                    connectionState = await WaitForLateCloseAsync(client, state => seq.Validator([.. stepResults, Result(state)]));
                }

                stepResults.Add(Result(connectionState));
            }

            var verdict = seq.Validator(stepResults);
            var behavioralNote = seq.BehavioralAnalyzer?.Invoke(stepResults);

            // The same rule as for a single request: a crash is not a close
            var crashed = stepResults.FindLast(s => s.Executed) is { Response: null, ConnectionState: ConnectionState.ClosedByServer }
                && !await IsServerAliveAsync();
            if (crashed)
            {
                verdict = TestVerdict.Fail;
                behavioralNote = CrashNote;
            }

            // Build combined raw response for display
            var rawResponseParts = new List<string>();
            foreach (var sr in stepResults)
            {
                if (!sr.Executed)
                    rawResponseParts.Add($"── {sr.Label} ──\n[Not executed — connection closed]");
                else if (sr.Response is not null)
                    rawResponseParts.Add($"── {sr.Label} ──\n{sr.Response.RawResponse}");
                else
                    rawResponseParts.Add($"── {sr.Label} ──\n[No response]");
            }

            // Synthetic response with combined raw output for the UI
            HttpResponse? resultResponse = null;
            if (lastResponse is not null)
            {
                resultResponse = new HttpResponse
                {
                    StatusCode = lastResponse.StatusCode,
                    ReasonPhrase = lastResponse.ReasonPhrase,
                    HttpVersion = lastResponse.HttpVersion,
                    Headers = lastResponse.Headers,
                    Body = lastResponse.Body,
                    RawResponse = string.Join("\n\n", rawResponseParts)
                };
            }

            return new TestResult
            {
                TestCase = seq,
                Verdict = verdict,
                Response = resultResponse,
                ConnectionState = connectionState,
                BehavioralNote = behavioralNote,
                RawRequest = string.Join("\n\n", rawRequestParts),
                DrainCaughtData = drainCaughtData,
                ServerDown = crashed,
                Duration = sw.Elapsed
            };
        }
        catch (Exception ex)
        {
            return new TestResult
            {
                TestCase = seq,
                Verdict = TestVerdict.Error,
                ConnectionState = ConnectionState.Error,
                ErrorMessage = ex.Message,
                ServerDown = !await IsServerAliveAsync(),
                Duration = sw.Elapsed
            };
        }
        finally
        {
            await client.DisposeAsync();
        }
    }

    // A server that responded but kept the socket open may still be about to close it — some proxies
    // (e.g. Envoy) tear the connection down shortly after responding. Give it a longer window to close
    // ONLY when it advertised Connection: close, or when nothing more can come from us; keep-alive responses
    // stay open by design, so they get a brief check (keeps the common path fast, and servers that ignore
    // Connection: close still read Open).
    private static async Task<ConnectionState> ResolveCloseAsync(
        RawTcpClient client, HttpResponse? response, bool sendingSideClosed = false)
    {
        var advertisedClose = response is not null
            && response.Headers.TryGetValue("Connection", out var conn)
            && conn.Contains("close", StringComparison.OrdinalIgnoreCase);
        if (advertisedClose || sendingSideClosed)
            return await client.WaitForCloseAsync(20, 100);   // up to ~2s (Envoy delays close ~1s); returns early once closed
        await Task.Delay(50);
        return client.CheckConnectionState();
    }

    // Not every server announces a close, and a late one can come after the brief check. Where the close would change
    // the verdict, wait for it as long as for an announced one.
    private static async Task<ConnectionState> WaitForLateCloseAsync(RawTcpClient client, Func<ConnectionState, TestVerdict> verdict) =>
        verdict(ConnectionState.Open) == verdict(ConnectionState.ClosedByServer)
            ? ConnectionState.Open
            : await client.WaitForCloseAsync(20, 100);
}
