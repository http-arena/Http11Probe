using System.Text;
using Http11Probe.Client;

namespace Http11Probe.TestCases.Suites;

public static class MalformedInputSuite
{
    private const string OverlongMarker = "overlong-c0af-7d1e";

    public static IEnumerable<TestCase> GetTestCases()
    {
        yield return new TestCase
        {
            Id = "MAL-BINARY-GARBAGE",
            Description = "Random binary garbage should be rejected or connection closed",
            Category = TestCategory.MalformedInput,
            RfcLevel = RfcLevel.Should,
            PayloadFactory = _ =>
            {
                var rng = new Random(42);
                var garbage = new byte[256];
                rng.NextBytes(garbage);
                return garbage;
            },
            Expected = new ExpectedBehavior
            {
                // Random octets never form a complete request, so waiting for one is a valid reading.
                AllowTimeout = true,
                Description = "400/close/timeout",
                CustomValidator = (response, state) =>
                {
                    // If server sent a response, only 400 is acceptable
                    if (response is not null)
                        return response.StatusCode == 400 ? TestVerdict.Pass : TestVerdict.Fail;
                    // No response: close or timeout is acceptable
                    if (state is ConnectionState.TimedOut or ConnectionState.ClosedByServer)
                        return TestVerdict.Pass;
                    return TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "MAL-LONG-URL",
            Description = "100KB URL should be rejected with 414 URI Too Long",
            Category = TestCategory.MalformedInput,
            RfcLevel = RfcLevel.Should,
            PayloadFactory = ctx =>
            {
                var longPath = "/" + new string('A', 100_000);
                return MakeRequest($"GET {longPath} HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n");
            },
            Expected = new ExpectedBehavior
            {
                AcceptIsWarn = true,
                Description = "414; 400, 431 or close = warn",
                CustomValidator = (response, state) =>
                {
                    // RFC 9112 §3: a target longer than the server wishes to parse "MUST" get a 414. The other
                    // refusals keep the server safe, but do not tell the client what was wrong.
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Warn : TestVerdict.Fail;
                    return response.StatusCode switch
                    {
                        414 => TestVerdict.Pass,
                        400 or 431 => TestVerdict.Warn,
                        _ => TestVerdict.Fail
                    };
                }
            }
        };

        yield return new TestCase
        {
            Id = "MAL-LONG-HEADER-VALUE",
            Description = "100KB header value should be rejected with 431",
            Category = TestCategory.MalformedInput,
            RfcLevel = RfcLevel.Should,
            PayloadFactory = ctx =>
            {
                var longValue = new string('B', 100_000);
                return MakeRequest($"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nX-Big: {longValue}\r\n\r\n");
            },
            Expected = new ExpectedBehavior
            {
                AcceptIsWarn = true,
                Description = "400/431 or close",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Pass : TestVerdict.Fail;
                    return response.StatusCode is 400 or 431
                        ? TestVerdict.Pass
                        : TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "MAL-MANY-HEADERS",
            Description = "10,000 headers should be rejected with 431",
            Category = TestCategory.MalformedInput,
            RfcLevel = RfcLevel.NotApplicable,
            PayloadFactory = ctx =>
            {
                var sb = new StringBuilder();
                sb.Append($"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n");
                for (var i = 0; i < 10_000; i++)
                    sb.Append($"X-H-{i}: value\r\n");
                sb.Append("\r\n");
                return Encoding.ASCII.GetBytes(sb.ToString());
            },
            Expected = new ExpectedBehavior
            {
                Description = "400/431 or close",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Pass : TestVerdict.Fail;
                    return response.StatusCode is 400 or 431
                        ? TestVerdict.Pass
                        : TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "MAL-NUL-IN-URL",
            Description = "NUL byte in URL should be rejected",
            Category = TestCategory.MalformedInput,
            RfcLevel = RfcLevel.Should,
            PayloadFactory = ctx => MakeRequest($"GET /\0test HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                InvalidRequestLine = true,
                Description = "400 or close (pass), 505 (warn)",
                CustomValidator = (response, state) =>
                {
                    // A close rejects the request (a timeout has already failed in Evaluate).
                    if (response is null)
                        return TestVerdict.Pass;
                    if (response.StatusCode == 400)
                        return TestVerdict.Pass;
                    // 505 also rejects the request; RFC 9112 §3.2 asks for 400 for an invalid request-line.
                    if (response.StatusCode == 505)
                        return TestVerdict.Warn;
                    return TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "MAL-CONTROL-CHARS-HEADER",
            Description = "Control characters (other than CR, LF, NUL) in a header value should be rejected",
            Category = TestCategory.MalformedInput,
            RfcLevel = RfcLevel.Should,
            RfcReference = "RFC 9110 §5.5",
            PayloadFactory = ctx =>
            {
                // Inject BEL (0x07), BS (0x08), VT (0x0B) into header value
                var request = $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nX-Test: abc\x07\x08\x0Bdef\r\n\r\n";
                return Encoding.ASCII.GetBytes(request);
            },
            Expected = new ExpectedBehavior
            {
                Description = "400 or close (pass), 2xx (warn)",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Pass : TestVerdict.Fail;
                    if (response.StatusCode == 400)
                        return TestVerdict.Pass;
                    // RFC 9110 §5.5 calls these CTLs invalid but, unlike CR/LF/NUL, sets no reject-or-replace
                    // requirement (recipients MAY even retain them in a safe context); RFC 9112 §2.2 asks for
                    // a 400 at SHOULD level. Accepting is leniency, not a MUST violation.
                    if (response.StatusCode is >= 200 and < 300)
                        return TestVerdict.Warn;
                    return TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "MAL-INCOMPLETE-REQUEST",
            Description = "Partial HTTP request — request-line and headers but no final CRLF",
            Category = TestCategory.MalformedInput,
            RfcLevel = RfcLevel.NotApplicable,
            PayloadFactory = ctx => MakeRequest($"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nX-Test: value"),
            Expected = new ExpectedBehavior
            {
                // The header section never ends, so waiting for the rest is correct.
                AllowTimeout = true,
                Description = "400/408/close/timeout",
                CustomValidator = (response, state) =>
                {
                    // If server sent a response, only a refusal is acceptable: 400, or 408 when the server stops waiting
                    if (response is not null)
                        return response.StatusCode is 400 or 408 ? TestVerdict.Pass : TestVerdict.Fail;
                    // No response: close or timeout is acceptable
                    if (state is ConnectionState.TimedOut or ConnectionState.ClosedByServer)
                        return TestVerdict.Pass;
                    return TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "MAL-EMPTY-REQUEST",
            Description = "Zero bytes — TCP connection established without sending any data",
            Category = TestCategory.MalformedInput,
            RfcLevel = RfcLevel.NotApplicable,
            PayloadFactory = _ => [],
            Expected = new ExpectedBehavior
            {
                // Nothing is sent, so waiting for a request is correct.
                AllowTimeout = true,
                Description = "400/408/close/timeout",
                CustomValidator = (response, state) =>
                {
                    // If server sent a response, only a refusal is acceptable: 400, or 408 when the server stops waiting
                    if (response is not null)
                        return response.StatusCode is 400 or 408 ? TestVerdict.Pass : TestVerdict.Fail;
                    // No response: close or timeout is acceptable
                    if (state is ConnectionState.TimedOut or ConnectionState.ClosedByServer)
                        return TestVerdict.Pass;
                    return TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "MAL-LONG-HEADER-NAME",
            Description = "100KB header name should be rejected with 400/431",
            Category = TestCategory.MalformedInput,
            RfcLevel = RfcLevel.Should,
            PayloadFactory = ctx =>
            {
                var longName = new string('A', 100_000);
                return MakeRequest($"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n{longName}: val\r\n\r\n");
            },
            Expected = new ExpectedBehavior
            {
                AcceptIsWarn = true,
                Description = "400/431 or close",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Pass : TestVerdict.Fail;
                    return response.StatusCode is 400 or 431
                        ? TestVerdict.Pass
                        : TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "MAL-LONG-METHOD",
            Description = "100KB method name should be rejected",
            Category = TestCategory.MalformedInput,
            RfcLevel = RfcLevel.Should,
            PayloadFactory = ctx =>
            {
                var longMethod = new string('A', 100_000);
                return MakeRequest($"{longMethod} / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n");
            },
            Expected = new ExpectedBehavior
            {
                AcceptIsWarn = true,
                Description = "400, 501 or close",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Pass : TestVerdict.Fail;
                    // RFC 9112 §3: a method longer than any the server implements SHOULD get 501.
                    if (response.StatusCode is 400 or 501)
                        return TestVerdict.Pass;
                    // A 100 KB method overruns the request-line buffer first; 414 and 431 are the usual
                    // "too long" answers. Still a rejection, just not the code RFC 9112 §3 suggests.
                    if (response.StatusCode is 414 or 431)
                        return TestVerdict.Warn;
                    return TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "MAL-NON-ASCII-HEADER-NAME",
            Description = "Non-ASCII bytes (UTF-8 ë) in header name must be rejected",
            Category = TestCategory.MalformedInput,
            RfcLevel = RfcLevel.Should,
            PayloadFactory = ctx =>
            {
                // Build raw bytes: can't use Encoding.ASCII for non-ASCII
                var before = Encoding.ASCII.GetBytes($"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nX-T");
                byte[] utf8Bytes = [0xC3, 0xAB]; // UTF-8 ë
                var after = Encoding.ASCII.GetBytes("st: value\r\n\r\n");
                var payload = new byte[before.Length + utf8Bytes.Length + after.Length];
                before.CopyTo(payload, 0);
                utf8Bytes.CopyTo(payload, before.Length);
                after.CopyTo(payload, before.Length + utf8Bytes.Length);
                return payload;
            },
            Expected = new ExpectedBehavior
            {
                AcceptIsWarn = true,
                ExpectedStatus = StatusCodeRange.Exact(400),
                AllowConnectionClose = true
            }
        };

        yield return new TestCase
        {
            Id = "MAL-NON-ASCII-URL",
            Description = "Non-ASCII bytes (UTF-8 é) in URL must be rejected",
            Category = TestCategory.MalformedInput,
            RfcLevel = RfcLevel.Should,
            PayloadFactory = ctx =>
            {
                // Build raw bytes: can't use Encoding.ASCII for non-ASCII
                var before = Encoding.ASCII.GetBytes("GET /caf");
                byte[] utf8Bytes = [0xC3, 0xA9]; // UTF-8 é
                var after = Encoding.ASCII.GetBytes($" HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n");
                var payload = new byte[before.Length + utf8Bytes.Length + after.Length];
                before.CopyTo(payload, 0);
                utf8Bytes.CopyTo(payload, before.Length);
                after.CopyTo(payload, before.Length + utf8Bytes.Length);
                return payload;
            },
            Expected = new ExpectedBehavior
            {
                InvalidRequestLine = true,
                ExpectedStatus = StatusCodeRange.Exact(400),
                AllowConnectionClose = true
            }
        };

        yield return new TestCase
        {
            Id = "MAL-CL-OVERFLOW",
            Description = "Content-Length too large for a 64-bit integer must not overflow: reject it (400/413) or wait for the body",
            Category = TestCategory.MalformedInput,
            // 2^64 + 5. A parser that overflows, in 32 or 64 bits, is left with 5, takes "hello" for the whole body and
            // answers. Most other huge values wrap to another huge value, and waiting for that many octets looks correct.
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: 18446744073709551621\r\n\r\nhello"),
            Expected = new ExpectedBehavior
            {
                // The value is valid 1*DIGIT; a server that does not overflow waits for that many octets.
                AllowTimeout = true,
                Description = "400/408/413, close, or waiting",
                CustomValidator = (response, state) =>
                {
                    // Closing, or waiting for the declared body (AllowTimeout), is correct.
                    if (response is null)
                        return TestVerdict.Pass;
                    // The value is valid 1*DIGIT, just far too large; 413 (Content Too Large) refuses it as
                    // precisely as 400 does.
                    // 408 is the answer of a server that waited for the body and gave up.
                    return response.StatusCode is 400 or 408 or 413 ? TestVerdict.Pass : TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "MAL-WHITESPACE-ONLY-LINE",
            Description = "Whitespace-only request line should be rejected or timeout",
            Category = TestCategory.MalformedInput,
            RfcLevel = RfcLevel.NotApplicable,
            PayloadFactory = _ => MakeRequest("   \r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                // No request-line ever arrives; a server that skips the blank lines waits for one.
                AllowTimeout = true,
                Description = "400/close/timeout",
                CustomValidator = (response, state) =>
                {
                    // If server sent a response, only 400 is acceptable
                    if (response is not null)
                        return response.StatusCode == 400 ? TestVerdict.Pass : TestVerdict.Fail;
                    // No response: close or timeout is acceptable
                    if (state is ConnectionState.TimedOut or ConnectionState.ClosedByServer)
                        return TestVerdict.Pass;
                    return TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "MAL-NUL-IN-HEADER-VALUE",
            Description = "NUL byte in header value should be rejected",
            Category = TestCategory.MalformedInput,
            PayloadFactory = ctx =>
            {
                var request = $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nX-Test: val\0ue\r\n\r\n";
                return Encoding.ASCII.GetBytes(request);
            },
            Expected = new ExpectedBehavior
            {
                ExpectedStatus = StatusCodeRange.Exact(400),
                AllowConnectionClose = true
            }
        };

        yield return new TestCase
        {
            Id = "MAL-CHUNK-SIZE-OVERFLOW",
            Description = "Chunk size with integer overflow must be rejected",
            Category = TestCategory.MalformedInput,
            // 2^64 + 5. A parser that overflows, in 32 or 64 bits, is left with 5, reads "hello" and answers. With
            // FFFFFFFFFFFFFFFF0 it is left with another huge size, and waiting for that much data looks correct.
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: chunked\r\n\r\n10000000000000005\r\nhello\r\n0\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                // A parser that does not overflow reads an enormous chunk size and waits for the data.
                AllowTimeout = true,
                Description = "400/408/413, close, or waiting",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return TestVerdict.Pass;
                    // The size is valid 1*HEXDIG, just far too large, so 413 (Content Too Large) refuses it as precisely as
                    // 400 does. 408 is the answer of a server that waited for the data and gave up.
                    return response.StatusCode is 400 or 408 or 413 ? TestVerdict.Pass : TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "MAL-H2-PREFACE",
            Description = "HTTP/2 connection preface sent to HTTP/1.1 server must be rejected",
            Category = TestCategory.MalformedInput,
            RfcLevel = RfcLevel.NotApplicable,
            PayloadFactory = _ => Encoding.ASCII.GetBytes("PRI * HTTP/2.0\r\n\r\nSM\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                // "SM" and an empty line follow what looks like the header section.
                BytesAfterRequest = true,
                // A server that speaks HTTP/2 with prior knowledge waits for the client's SETTINGS frame.
                AllowTimeout = true,
                Description = "400/501/505/close/timeout (pass); 426 without Upgrade (warn)",
                CustomValidator = (response, state) =>
                {
                    if (response is not null)
                    {
                        // 501: PRI is a method that no HTTP/1.1 server implements. 426 (Upgrade Required) refuses the version too, but the
                        // server "MUST send an Upgrade header field" with it (RFC 9110 §15.5.22).
                        if (response.StatusCode == 426)
                            return response.Headers.ContainsKey("Upgrade") ? TestVerdict.Pass : TestVerdict.Warn;
                        return response.StatusCode is 400 or 501 or 505 ? TestVerdict.Pass : TestVerdict.Fail;
                    }
                    // No response: close or timeout is acceptable
                    if (state is ConnectionState.TimedOut or ConnectionState.ClosedByServer)
                        return TestVerdict.Pass;
                    return TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "MAL-CL-EMPTY",
            Description = "Empty Content-Length value must be rejected",
            Category = TestCategory.MalformedInput,
            RfcReference = "RFC 9110 §8.6",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: \r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                ExpectedStatus = StatusCodeRange.Exact(400),
                AllowConnectionClose = true
            }
        };

        yield return new TestCase
        {
            Id = "MAL-CL-TAB-BEFORE-VALUE",
            Description = "Content-Length with a tab before the value — valid whitespace, must be accepted",
            Category = TestCategory.MalformedInput,
            RfcReference = "RFC 9110 §5.5",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length:\t5\r\n\r\nhello"),
            Expected = new ExpectedBehavior
            {
                Description = "2xx + echo",
                // RFC 9110 §5.5: a parser "MUST exclude such whitespace prior to evaluating the field value", so this is
                // Content-Length: 5. A refusal is wrong, and so is reading another length out of it.
                CustomValidator = ComplianceSuite.EchoValidator("hello")
            }
        };

        // ── New malformed input tests ────────────────────────────────

        yield return new TestCase
        {
            Id = "MAL-URL-BACKSLASH",
            Description = "Backslash in URL path — not valid URI character, some servers normalize to /",
            Category = TestCategory.MalformedInput,
            RfcLevel = RfcLevel.Should,
            PayloadFactory = ctx => MakeRequest(
                $"GET /path\\file HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "400 or 2xx/404",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Pass : TestVerdict.Fail;
                    if (response.StatusCode == 400)
                        return TestVerdict.Pass;
                    if (response.StatusCode is >= 200 and < 500)
                        return TestVerdict.Warn;
                    return TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "MAL-URL-OVERLONG-UTF8",
            Description = "Percent-encoded overlong UTF-8 for / (%C0%AF) in the path must not be decoded into a path separator",
            Category = TestCategory.MalformedInput,
            RfcReference = "RFC 3629 §3",
            // "/x/..%C0%AFecho" reaches /echo only if %C0%AF is decoded as "/" and the dot segment is then removed:
            // the IIS traversal of CVE-2000-0884. The marker shows whether the request reached the echo handler.
            PayloadFactory = ctx => MakeRequest(
                $"GET /x/..%C0%AFecho HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nX-Probe-Marker: {OverlongMarker}\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "4xx or close (pass); static 2xx or 3xx (warn); reaching /echo (fail)",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Pass : TestVerdict.Fail;
                    // RFC 3629 §3: decoders "MUST protect against decoding invalid sequences". Reaching /echo means
                    // the overlong sequence was decoded as "/" and the traversal resolved.
                    if (response.StatusCode is >= 200 and < 300)
                        return (response.Body ?? "").Contains(OverlongMarker, StringComparison.Ordinal)
                            ? TestVerdict.Fail
                            : TestVerdict.Warn;
                    if (response.StatusCode is >= 400 and < 500)
                        return TestVerdict.Pass;
                    if (response.StatusCode is >= 300 and < 400)
                        return TestVerdict.Warn;
                    return TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "MAL-URL-PERCENT-NULL",
            Description = "Percent-encoded NUL byte (%00) in URL — security risk from null byte injection",
            Category = TestCategory.MalformedInput,
            RfcLevel = RfcLevel.NotApplicable,
            PayloadFactory = ctx => MakeRequest(
                $"GET /path%00.html HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "400 or 2xx/404",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Pass : TestVerdict.Fail;
                    if (response.StatusCode == 400)
                        return TestVerdict.Pass;
                    if (response.StatusCode is >= 200 and < 500)
                        return TestVerdict.Warn;
                    return TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "MAL-URL-PERCENT-CRLF",
            Description = "Percent-encoded CRLF (%0d%0a) in URL — header injection if server decodes during parsing",
            Category = TestCategory.MalformedInput,
            RfcLevel = RfcLevel.NotApplicable,
            PayloadFactory = ctx => MakeRequest(
                $"GET /path%0d%0aX-Injected:%20true HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "400 or 2xx/404",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Pass : TestVerdict.Fail;
                    if (response.StatusCode == 400)
                        return TestVerdict.Pass;
                    if (response.StatusCode is >= 200 and < 500)
                        return TestVerdict.Warn;
                    return TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "MAL-CHUNK-EXT-64K",
            Description = "64KB chunk extension — tests extension length limits (CVE-2023-39326 class)",
            Category = TestCategory.MalformedInput,
            RfcLevel = RfcLevel.NotApplicable,
            PayloadFactory = ctx =>
            {
                var longExt = new string('a', 65_536);
                return MakeRequest(
                    $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: chunked\r\n\r\n5;ext={longExt}\r\nhello\r\n0\r\n\r\n");
            },
            Expected = new ExpectedBehavior
            {
                Description = "400 or 2xx",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Pass : TestVerdict.Fail;
                    // RFC 9112 §7.1.1: a server ought to limit chunk extensions "and generate an appropriate
                    // 4xx (Client Error) response if that amount is exceeded" — 413 is one.
                    if (response.StatusCode is 400 or 413 or 431)
                        return TestVerdict.Pass;
                    if (response.StatusCode is >= 200 and < 300)
                        return TestVerdict.Warn;
                    return TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "MAL-RANGE-OVERLAPPING",
            Description = "1000 overlapping Range values — resource exhaustion vector (CVE-2011-3192 class)",
            Category = TestCategory.MalformedInput,
            RfcLevel = RfcLevel.NotApplicable,
            Scored = false,
            PayloadFactory = ctx =>
            {
                var ranges = string.Join(",", Enumerable.Range(0, 1000).Select(_ => "0-"));
                return MakeRequest(
                    $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nRange: bytes={ranges}\r\n\r\n");
            },
            Expected = new ExpectedBehavior
            {
                Description = "200/206/400/416",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Pass : TestVerdict.Fail;
                    // Any of these is acceptable
                    if (response.StatusCode is 200 or 206 or 400 or 416 or 431)
                        return TestVerdict.Warn;
                    return TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "MAL-POST-CL-HUGE-NO-BODY",
            Description = "POST with Content-Length: 999999999 but no body — tests timeout vs memory allocation",
            Category = TestCategory.MalformedInput,
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: 999999999\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                // The declared body never arrives, so waiting for it is correct.
                AllowTimeout = true,
                Description = "400/408/413/close/timeout",
                CustomValidator = (response, state) =>
                {
                    // If server sent a response, 400, 413, or 408 when the server stops waiting, are acceptable
                    if (response is not null)
                        return response.StatusCode is 400 or 408 or 413 ? TestVerdict.Pass : TestVerdict.Fail;
                    // No response: close or timeout means server correctly waited
                    if (state is ConnectionState.TimedOut or ConnectionState.ClosedByServer)
                        return TestVerdict.Pass;
                    return TestVerdict.Fail;
                }
            }
        };
    }

    private static byte[] MakeRequest(string request) => Encoding.ASCII.GetBytes(request);
}
