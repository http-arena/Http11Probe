using System.Text;
using Http11Probe.Client;
using Http11Probe.Response;

namespace Http11Probe.TestCases.Suites;

public static class SmugglingSuite
{
    // ── Behavioral analyzers ────────────────────────────────────
    // Examine the echoed body to determine which framing the server used.
    // Static-config servers (Nginx, Apache, etc.) always return "OK" and cannot echo.

    private const string StaticNote = "Static response — server does not echo POST body";

    private static bool IsStaticResponse(string body) => body == "OK";

    private static string? AnalyzeClTeBoth(HttpResponse? r)
    {
        if (r is null || r.StatusCode is < 200 or >= 300) return null;
        var body = DechunkedBody(r).TrimEnd('\r', '\n');
        if (IsStaticResponse(body)) return StaticNote;
        if (body == "hello-bananas") return "Used TE (decoded chunked body)";
        if (EchoedRawChunkedBody(r)) return "Used CL (read raw chunked framing as body)";
        if (body.Length == 0) return "Empty body (server consumed no body)";
        return $"Body: {Truncate(body)}";
    }

    private static string? AnalyzeDuplicateCl(HttpResponse? r)
    {
        // Payload: "helloworld" with CL:5 and CL:10
        // CL:5 → "hello", CL:10 → "helloworld"
        if (r is null || r.StatusCode is < 200 or >= 300) return null;
        var body = (r.Body ?? "").TrimEnd('\r', '\n');
        if (IsStaticResponse(body)) return StaticNote;
        if (body == "hello") return "Used first CL (5 bytes)";
        if (body == "helloworld") return "Used second CL (10 bytes)";
        if (body.Length == 0) return "Empty body (server consumed no body)";
        return $"Body: {Truncate(body)}";
    }

    private static string? AnalyzeTeWithClFallback(HttpResponse? r)
    {
        // Tests with TE variant + CL:5 + body "hello". If the server framed by CL, it echoes "hello".
        // "hello" is not valid chunked data, so a server that framed by TE either rejects the body or
        // keeps waiting for a chunk-size line (no response at all).
        if (r is null || r.StatusCode is < 200 or >= 300) return null;
        var body = DechunkedBody(r).TrimEnd('\r', '\n');
        if (IsStaticResponse(body)) return StaticNote;
        if (body == "hello") return "Used CL (ignored TE variant)";
        if (body.Length == 0) return "Empty body";
        return $"Body: {Truncate(body)}";
    }

    /// <summary>
    /// Verdicts for the TE+CL tests that send <c>Content-Length: 23</c> and the body
    /// <c>D\r\nhello-bananas\r\n0\r\n\r\n</c>, which is complete under both framings: chunked decoding
    /// gives "hello-bananas", reading 23 octets by Content-Length gives the raw chunked bytes. So the echo
    /// shows which framing the server used, and no compliant server is left waiting.
    /// <list type="bullet">
    /// <item>400 or close: rejected the ambiguous request — Pass. 501: <paramref name="on501"/>.</item>
    /// <item>2xx echoing the raw chunked bytes: framed by Content-Length, ignoring Transfer-Encoding — Fail.</item>
    /// <item>Other 2xx (chunked framing, or a static body): allowed by RFC 9112 §6.1, but the connection
    /// MUST close after the response — Warn if it did, Fail if not.</item>
    /// </list>
    /// </summary>
    private static Func<HttpResponse?, ConnectionState, TestVerdict> TeClFramingValidator(TestVerdict on501)
    {
        return (response, state) =>
        {
            if (response is null)
                return state == ConnectionState.ClosedByServer ? TestVerdict.Pass : TestVerdict.Fail;
            if (response.StatusCode == 400)
                return TestVerdict.Pass;
            if (response.StatusCode == 501)
                return on501;
            if (response.StatusCode is >= 200 and < 300)
            {
                if (EchoedRawChunkedBody(response))
                    return TestVerdict.Fail;
                return state == ConnectionState.ClosedByServer ? TestVerdict.Warn : TestVerdict.Fail;
            }
            return TestVerdict.Fail;
        };
    }

    /// <summary>
    /// RFC 9112 §6.3: when chunked is not the final transfer coding, "the server MUST respond with the 400
    /// (Bad Request) status code and then close the connection". A 501 — what RFC 9112 §6.1 recommends
    /// for a transfer coding the server does not understand — still rejects the request: Warn, not Fail.
    /// No response is scored as before (close or timeout passes).
    /// </summary>
    private static TestVerdict ChunkedNotFinalValidator(HttpResponse? response, ConnectionState state)
    {
        // Closing is a rejection. Waiting is not: every payload here is complete unless the server applied
        // chunked framing, which is exactly what a Transfer-Encoding without chunked last forbids.
        if (response is null)
            return state == ConnectionState.ClosedByServer ? TestVerdict.Pass : TestVerdict.Fail;
        if (response.StatusCode == 400)
            return TestVerdict.Pass;
        if (response.StatusCode == 501)
            return TestVerdict.Warn;
        return TestVerdict.Fail;
    }

    /// <summary>
    /// True when the echoed body is the raw chunked bytes "D\r\nhello-bananas\r\n0..." — the request body was
    /// framed by Content-Length. Line endings are normalized because some echo apps rewrite CRLF as LF.
    /// </summary>
    private static bool EchoedRawChunkedBody(HttpResponse r) =>
        DechunkedBody(r).Replace("\r\n", "\n").StartsWith("D\nhello-bananas", StringComparison.Ordinal);

    /// <summary>The response body, with chunked transfer coding removed when the response uses it.</summary>
    private static string DechunkedBody(HttpResponse r)
    {
        var body = r.Body ?? "";
        if (!r.Headers.TryGetValue("Transfer-Encoding", out var te)
            || !te.Contains("chunked", StringComparison.OrdinalIgnoreCase))
        {
            // What follows the declared length is another response, not a part of this body.
            return r.Headers.TryGetValue("Content-Length", out var length) && int.TryParse(length, out var octets) && octets < body.Length
                ? body[..octets]
                : body;
        }
        var sb = new StringBuilder();
        var pos = 0;
        while (pos < body.Length)
        {
            var lineEnd = body.IndexOf("\r\n", pos, StringComparison.Ordinal);
            if (lineEnd < 0) return body;
            var sizeText = body[pos..lineEnd];
            var semi = sizeText.IndexOf(';');
            if (semi >= 0) sizeText = sizeText[..semi];
            if (!int.TryParse(sizeText.Trim(), System.Globalization.NumberStyles.HexNumber, null, out var size))
                return body;
            if (size == 0) break;
            var start = lineEnd + 2;
            if (start + size > body.Length) return body;
            sb.Append(body, start, size);
            pos = start + size + 2;
        }
        return sb.ToString();
    }

    /// <summary>
    /// Status of the first final (non-1xx) response in the read buffer: a "100 Continue" is interim and is
    /// followed by the real answer. Falls back to the parsed status when no final response was read.
    /// </summary>
    private static int? FinalStatus(HttpResponse? r)
    {
        if (r is null) return null;
        if (r.StatusCode >= 200) return r.StatusCode;
        foreach (System.Text.RegularExpressions.Match m in
                 System.Text.RegularExpressions.Regex.Matches(r.RawResponse ?? "", @"HTTP/\d\.\d (\d{3})"))
        {
            var code = int.Parse(m.Groups[1].Value);
            if (code >= 200) return code;
        }
        return r.StatusCode;
    }

    /// <summary>
    /// For a first request whose body a server may leave unread: true if the server parsed that body as a request of its own.
    /// The answer to it comes right behind the first one, or in place of the answer to the follow-up, a plain GET.
    /// RFC 9112 §9.3: "A server MUST read the entire request message body or close the connection after sending its response".
    /// </summary>
    private static bool ParsedBodyAsRequest(IReadOnlyList<StepResult> steps) =>
        System.Text.RegularExpressions.Regex.Count(steps[0].Response?.RawResponse ?? "", @"HTTP/\d\.\d [2-9]\d\d") > 1
        || steps[1].Response?.StatusCode == 400;

    /// <summary>
    /// For a malformed chunk line whose only valid reading is "5 octets of chunk data": rejecting passes, and accepting
    /// is a recovery the RFCs allow (RFC 9110 §2.4; RFC 9112 §7.1.1 "MUST ignore unrecognized chunk extensions") as
    /// long as the chunk boundary stays where the sender put it, which the echo of "hello" shows. Any other body
    /// means the line was read differently, and the message boundary moved.
    /// </summary>
    internal static TestVerdict ChunkLineEchoValidator(HttpResponse? response, ConnectionState state)
    {
        if (response is null)
            return state == ConnectionState.ClosedByServer ? TestVerdict.Pass : TestVerdict.Fail;
        if (response.StatusCode == 400)
            return TestVerdict.Pass;
        if (response.StatusCode is >= 200 and < 300)
        {
            var body = DechunkedBody(response).TrimEnd('\r', '\n');
            if (body == "hello" || IsStaticResponse(body))
                return TestVerdict.Warn;
            // Go's net/http refuses the chunk line while the handler reads the body, and the echo app ignores the
            // error: an empty 2xx, then the connection closes.
            if (body.Length == 0 && state == ConnectionState.ClosedByServer)
                return TestVerdict.Warn;
            return TestVerdict.Fail;
        }
        return TestVerdict.Fail;
    }

    // 48 octets of data that are a complete request, too. If it runs, the answer of /echo shows its X-Smuggled field.
    private const string HiddenRequest = "GET /echo HTTP/1.1\r\nHost: a\r\nX-Smuggled: yes\r\n\r\n";

    // The same for places where a second Host would be a fault of its own. HTTP/1.0 is complete without it.
    private const string HiddenHttp10Request = "GET /echo HTTP/1.0\r\nX-Smuggled: yes\r\n\r\n";

    /// <summary>
    /// True if an answer shows the header field of the hidden request, but not its request-line: the server parsed it
    /// as a request. An echo of the data shows both.
    /// </summary>
    private static bool HiddenRequestRan(string? raw) =>
        raw is not null
        && raw.Contains("X-Smuggled: yes", StringComparison.OrdinalIgnoreCase)
        && !ShowsRequestLine(raw);

    // The echo can come in several chunks, so the chunk framing is taken out first.
    private static bool ShowsRequestLine(string raw) =>
        System.Text.RegularExpressions.Regex.Replace(raw, @"\r\n[0-9A-Fa-f]+\r\n", "").Contains("GET /echo HTTP/1.", StringComparison.Ordinal);

    /// <summary>The status codes of all final (non-1xx) responses in the read buffer, in their order.</summary>
    private static List<int> FinalStatuses(string? raw) =>
        System.Text.RegularExpressions.Regex.Matches(raw ?? "", @"HTTP/\d\.\d (\d{3})")
            .Select(m => int.Parse(m.Groups[1].Value))
            .Where(status => status >= 200)
            .ToList();

    /// <summary>
    /// Two refusals and a close. The data was parsed as a request, but nothing ran, and nothing can follow.
    /// </summary>
    private static bool RefusedTwiceAndClosed(IReadOnlyList<int> statuses, ConnectionState state) =>
        statuses is [>= 400, >= 400] && state == ConnectionState.ClosedByServer;

    /// <summary>The answers of a step, and whether they show that <paramref name="data"/> was parsed as a request.</summary>
    private static string DescribeAnswers(StepResult step, string data, int expected = 1)
    {
        var raw = step.Response?.RawResponse;
        var statuses = FinalStatuses(raw);
        if (statuses.Count == 0)
            return step.ConnectionState == ConnectionState.ClosedByServer ? "Closed without an answer" : "No answer";
        var answers = $"Answers: {string.Join(", ", statuses)}";
        // An error page can show the field as well, without running anything.
        return statuses.Count > expected || (statuses[^1] < 300 && HiddenRequestRan(raw))
            ? $"{answers} — {data} was taken for a request of its own"
            : answers;
    }

    private static string Truncate(string s) => s.Length > 40 ? s[..40] + "..." : s;

    private static string BodyNote(string body) =>
        $"The application got \"{Truncate(body.Replace("\r", "\\r").Replace("\n", "\\n"))}\" as the body";

    private static bool IsDigit(char c) => c is >= '0' and <= '9';

    /// <summary>Status of every response read in a step: the answers to pipelined requests can arrive together.</summary>
    private static IEnumerable<int> AllStatuses(StepResult step) =>
        System.Text.RegularExpressions.Regex.Matches(step.Response?.RawResponse ?? "", @"HTTP/\d\.\d (\d{3})")
            .Select(m => int.Parse(m.Groups[1].Value));

    // Detect multiple HTTP responses in a single read buffer (e.g., when embedded request bytes are parsed as a second request).
    // We intentionally match the status line prefix pattern rather than "HTTP/" anywhere to avoid
    // false-positives from echoed request bodies like "GET / HTTP/1.1".
    private static int CountHttpStatusLines(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return 0;

        var count = 0;
        var idx = 0;

        while (true)
        {
            idx = raw.IndexOf("HTTP/", idx, StringComparison.Ordinal);
            if (idx < 0) break;

            // Minimal pattern: HTTP/x.y SSS
            if (idx + 12 <= raw.Length
                && IsDigit(raw[idx + 5])
                && raw[idx + 6] == '.'
                && IsDigit(raw[idx + 7])
                && raw[idx + 8] == ' '
                && IsDigit(raw[idx + 9])
                && IsDigit(raw[idx + 10])
                && IsDigit(raw[idx + 11]))
            {
                count++;
            }

            idx += 5;
        }

        return count;
    }

    public static IEnumerable<TestCase> GetTestCases()
    {
        yield return new TestCase
        {
            Id = "SMUG-CL-TE-BOTH",
            Description = "Both Content-Length and Transfer-Encoding present — server MAY reject or process with TE alone",
            Category = TestCategory.Smuggling,
            RfcLevel = RfcLevel.OughtTo,
            RfcReference = "RFC 9112 §6.1",
            PayloadFactory = ctx =>
            {
                // Non-empty chunked body so echo-capable servers reveal whether they decoded TE or used CL.
                const string chunkedBody = "D\r\nhello-bananas\r\n0\r\n\r\n";
                var cl = Encoding.ASCII.GetByteCount(chunkedBody);
                return MakeRequest(
                    $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: {cl}\r\nTransfer-Encoding: chunked\r\n\r\n{chunkedBody}");
            },
            BehavioralAnalyzer = AnalyzeClTeBoth,
            Expected = new ExpectedBehavior
            {
                Description = "400 or close (pass), 2xx framed by TE (warn), framed by CL or body left unread (fail)",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Pass : TestVerdict.Fail;
                    if (response.StatusCode == 400)
                        return TestVerdict.Pass;
                    if (response.StatusCode is >= 200 and < 300)
                    {
                        // RFC 9112 §6.3: "the Transfer-Encoding overrides the Content-Length". Echoing the raw
                        // chunked bytes means the server framed by Content-Length; an empty echo means it read
                        // no body at all. Either way the two framings disagree (#80).
                        if (EchoedRawChunkedBody(response) || DechunkedBody(response).Length == 0)
                            return TestVerdict.Fail;
                        // RFC 9112 §6.1: a server MAY process the request by Transfer-Encoding alone.
                        return TestVerdict.Warn;
                    }
                    return TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-DUPLICATE-CL",
            Description = "Duplicate Content-Length with different values must be rejected",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9110 §8.6",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: 5\r\nContent-Length: 10\r\n\r\nhelloworld"),
            BehavioralAnalyzer = AnalyzeDuplicateCl,
            Expected = new ExpectedBehavior
            {
                ExpectedStatus = StatusCodeRange.Exact(400),
                AllowConnectionClose = true
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-CL-LEADING-ZEROS",
            Description = "Content-Length with leading zeros — valid per 1*DIGIT grammar but may cause parser disagreement",
            Category = TestCategory.Smuggling,
            RfcLevel = RfcLevel.Should,
            RfcReference = "RFC 9110 §8.6",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: 005\r\n\r\nhello"),
            Expected = new ExpectedBehavior
            {
                Description = "2xx (pass), 400 or close (warn)",
                CustomValidator = (response, state) =>
                {
                    // Content-Length = 1*DIGIT, so leading zeros are valid and mean a decimal number (RFC 9110 §8.6).
                    // Accepting is correct; rejecting is strict but harmless.
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Warn : TestVerdict.Fail;
                    if (response.StatusCode is >= 200 and < 300)
                        return TestVerdict.Pass;
                    if (response.StatusCode == 400)
                        return TestVerdict.Warn;
                    return TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-TE-XCHUNKED",
            Description = "Transfer-Encoding: xchunked must not be treated as chunked",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9112 §6.1",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: xchunked\r\nContent-Length: 23\r\n\r\nD\r\nhello-bananas\r\n0\r\n\r\n"),
            BehavioralAnalyzer = AnalyzeClTeBoth,
            Expected = new ExpectedBehavior
            {
                Description = "400 or close (pass), 501 (warn)",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Pass : TestVerdict.Fail;
                    if (response.StatusCode == 400)
                        return TestVerdict.Pass;
                    // RFC 9112 §6.1 recommends 501 for a coding the server does not know, but chunked is not the final
                    // coding here, and §6.3 says the server "MUST respond with the 400 (Bad Request) status code".
                    return response.StatusCode == 501 ? TestVerdict.Warn : TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-TE-TRAILING-SPACE",
            Description = "Transfer-Encoding: 'chunked ' (trailing space) must not be treated as chunked",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9112 §6.1",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: chunked \r\nContent-Length: 23\r\n\r\nD\r\nhello-bananas\r\n0\r\n\r\n"),
            BehavioralAnalyzer = AnalyzeClTeBoth,
            Expected = new ExpectedBehavior
            {
                Description = "400 or close (pass), 501 (warn), chunked framing + close (warn), CL framing or kept open (fail)",
                CustomValidator = TeClFramingValidator(TestVerdict.Warn)
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-TE-SP-BEFORE-COLON",
            Description = "Transfer-Encoding with space before colon must be rejected",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9112 §5.1",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding : chunked\r\nContent-Length: 23\r\n\r\nD\r\nhello-bananas\r\n0\r\n\r\n"),
            BehavioralAnalyzer = AnalyzeClTeBoth,
            Expected = new ExpectedBehavior
            {
                // RFC 9112 §5.1 names the status code, so a close without an answer does not meet it.
                ExpectedStatus = StatusCodeRange.Exact(400)
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-CL-NEGATIVE",
            Description = "Negative Content-Length must be rejected",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9110 §8.6",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: -1\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                ExpectedStatus = StatusCodeRange.Exact(400),
                AllowConnectionClose = true
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-CLTE-PIPELINE",
            Description = "CL.TE conflict — both Content-Length and Transfer-Encoding: chunked present",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9112 §6.1",
            RfcLevel = RfcLevel.May,
            PayloadFactory = ctx =>
            {
                // Ambiguous: CL says body is 4 bytes ("0\r\n\r"), but TE chunked says 0 chunk = end
                var body = $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: 4\r\nTransfer-Encoding: chunked\r\n\r\n0\r\n\r\n";
                return Encoding.ASCII.GetBytes(body);
            },
            Expected = new ExpectedBehavior
            {
                Description = "400 or close (pass), 2xx + close (warn), 2xx and kept open (fail)",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Pass : TestVerdict.Fail;
                    if (response.StatusCode == 400)
                        return TestVerdict.Pass;
                    // RFC 9112 §6.1: a server that serves such a request "MUST close the connection after responding".
                    if (response.StatusCode is >= 200 and < 300)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Warn : TestVerdict.Fail;
                    return TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-TECL-PIPELINE",
            Description = "TE.CL conflict — Transfer-Encoding: chunked + conflicting Content-Length",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9112 §6.1",
            RfcLevel = RfcLevel.May,
            PayloadFactory = ctx =>
            {
                // TE.CL reverse: TE parser sees chunked body, CL parser reads 30 bytes
                var body = $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: chunked\r\nContent-Length: 30\r\n\r\n0\r\n\r\n";
                return Encoding.ASCII.GetBytes(body);
            },
            Expected = new ExpectedBehavior
            {
                Description = "400 or close (pass), 2xx + close (warn), 2xx and kept open (fail)",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Pass : TestVerdict.Fail;
                    if (response.StatusCode == 400)
                        return TestVerdict.Pass;
                    // RFC 9112 §6.1: a server that serves such a request "MUST close the connection after responding".
                    if (response.StatusCode is >= 200 and < 300)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Warn : TestVerdict.Fail;
                    return TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-CL-TRAILING-SPACE",
            Description = "Content-Length with a space behind the value — valid whitespace, must be accepted",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9110 §5.5",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: 5 \r\n\r\nhello"),
            Expected = new ExpectedBehavior
            {
                Description = "2xx + echo",
                // RFC 9110 §5.5: a parser "MUST exclude such whitespace prior to evaluating the field value", so this is
                // Content-Length: 5. A refusal is wrong, and so is reading another length out of it.
                CustomValidator = ComplianceSuite.EchoValidator("hello")
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-TE-DOUBLE-CHUNKED",
            Description = "Transfer-Encoding: chunked, chunked with CL is ambiguous",
            Category = TestCategory.Smuggling,
            RfcLevel = RfcLevel.Should,
            RfcReference = "RFC 9112 §6.1",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: chunked, chunked\r\nContent-Length: 23\r\n\r\nD\r\nhello-bananas\r\n0\r\n\r\n"),
            BehavioralAnalyzer = AnalyzeClTeBoth,
            Expected = new ExpectedBehavior
            {
                Description = "400 or close (pass), 501 (pass), chunked framing + close (warn), CL framing or kept open (fail)",
                CustomValidator = TeClFramingValidator(TestVerdict.Pass)
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-CL-EXTRA-LEADING-SP",
            Description = "Content-Length with two spaces before the value — valid whitespace, must be accepted",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9110 §5.5",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length:  5\r\n\r\nhello"),
            Expected = new ExpectedBehavior
            {
                Description = "2xx + echo",
                // RFC 9110 §5.5: a parser "MUST exclude such whitespace prior to evaluating the field value", so this is
                // Content-Length: 5. A refusal is wrong, and so is reading another length out of it.
                CustomValidator = ComplianceSuite.EchoValidator("hello")
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-CL-NO-SPACE",
            Description = "Content-Length without a space behind the colon must be read with all its digits",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9112 §5.1",
            // Two digits: a parser that skips the octet behind the colon without a look reads 5.
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length:15\r\n\r\nhelloworld12345"),
            Expected = new ExpectedBehavior
            {
                Description = "2xx with all 15 octets (pass); a shorter body, a second response or a refusal (fail)",
                CustomValidator = (response, _) =>
                {
                    if (response is null || response.StatusCode is < 200 or >= 300)
                        return TestVerdict.Fail;
                    if (FinalStatuses(response.RawResponse).Count > 1)
                        return TestVerdict.Fail;
                    var body = DechunkedBody(response).TrimEnd('\r', '\n');
                    return body == "helloworld12345" || IsStaticResponse(body) ? TestVerdict.Pass : TestVerdict.Fail;
                }
            },
            BehavioralAnalyzer = response =>
            {
                if (response is null || response.StatusCode is < 200 or >= 300) return null;
                var body = DechunkedBody(response).TrimEnd('\r', '\n');
                if (FinalStatuses(response.RawResponse).Count > 1) return "Second response: the rest of the body was parsed as a request";
                if (IsStaticResponse(body)) return StaticNote;
                return body == "helloworld12345" ? null : BodyNote(body);
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-TE-CASE-MISMATCH",
            Description = "Transfer-Encoding: Chunked (capital C) with CL — case-insensitive is valid",
            Category = TestCategory.Smuggling,
            RfcLevel = RfcLevel.Should,
            RfcReference = "RFC 9112 §6.1",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: Chunked\r\nContent-Length: 23\r\n\r\nD\r\nhello-bananas\r\n0\r\n\r\n"),
            BehavioralAnalyzer = AnalyzeClTeBoth,
            Expected = new ExpectedBehavior
            {
                Description = "400 or close (pass), 501 (warn), chunked framing + close (warn), CL framing or kept open (fail)",
                CustomValidator = TeClFramingValidator(TestVerdict.Warn)
            }
        };

        // ── Critical: Scored ──────────────────────────────────────────

        yield return new TestCase
        {
            Id = "SMUG-CL-COMMA-DIFFERENT",
            Description = "Content-Length with comma-separated different values must be rejected",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9110 §8.6",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: 5, 10\r\n\r\nhello"),
            Expected = new ExpectedBehavior
            {
                ExpectedStatus = StatusCodeRange.Exact(400),
                AllowConnectionClose = true
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-TE-NOT-FINAL-CHUNKED",
            Description = "Transfer-Encoding where chunked is not final — server MUST respond with 400 (RFC 9112 §6.3)",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9112 §6.3",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: chunked, gzip\r\n\r\n0\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "400 or close (pass), 501 (warn)",
                CustomValidator = ChunkedNotFinalValidator
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-TE-HTTP10",
            Description = "Transfer-Encoding in an HTTP/1.0 request — faulty framing; the connection must close after the response",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9112 §6.1",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.0\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: chunked\r\nContent-Length: 23\r\n\r\nD\r\nhello-bananas\r\n0\r\n\r\n"),
            BehavioralAnalyzer = AnalyzeTeWithClFallback,
            Expected = new ExpectedBehavior
            {
                Description = "400 or close (pass), 2xx + close (warn)",
                CustomValidator = (response, state) =>
                {
                    // The body is complete under both framings (23 octets, or one chunk then the last chunk),
                    // so waiting is not a reading of either; only closing counts as a rejection.
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Pass : TestVerdict.Fail;
                    if (response.StatusCode == 400)
                        return TestVerdict.Pass;
                    // RFC 9112 §6.1: treat the framing as faulty "and close the connection after
                    // processing the message" — answering is allowed as long as the connection closes.
                    if (response.StatusCode is >= 200 and < 300)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Warn : TestVerdict.Fail;
                    return TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-CHUNK-BARE-SEMICOLON",
            Description = "Chunk size with bare semicolon and no extension name should be rejected; accepting must not move the chunk boundary",
            Category = TestCategory.Smuggling,
            RfcLevel = RfcLevel.NotApplicable,
            RfcReference = "RFC 9112 §7.1.1",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: chunked\r\n\r\n5;\r\nhello\r\n0\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "400 or close (pass); 2xx echoing \"hello\" (warn); any other body (fail)",
                CustomValidator = ChunkLineEchoValidator
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-CHUNK-EXT-INVALID-TOKEN",
            Description = "Chunk extension with invalid token character should be rejected; accepting must not move the chunk boundary",
            Category = TestCategory.Smuggling,
            RfcLevel = RfcLevel.NotApplicable,
            RfcReference = "RFC 9112 §7.1.1",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: chunked\r\n\r\n5;bad[=x\r\nhello\r\n0\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "400 or close (pass); 2xx echoing \"hello\" (warn); any other body (fail)",
                CustomValidator = ChunkLineEchoValidator
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-BARE-CR-HEADER-VALUE",
            Description = "Bare CR in header value must be rejected or replaced with SP",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9112 §2.2",
            PayloadFactory = ctx =>
            {
                var request = $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: 5\r\nX-Test: val\rue\r\n\r\nhello";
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
            Id = "SMUG-CL-OCTAL",
            Description = "Content-Length with octal prefix (0o5) must be rejected",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9110 §8.6",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: 0o5\r\n\r\nhello"),
            Expected = new ExpectedBehavior
            {
                ExpectedStatus = StatusCodeRange.Exact(400),
                AllowConnectionClose = true
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-CHUNK-UNDERSCORE",
            Description = "Chunk size with underscores (1_0) must be rejected",
            Category = TestCategory.Smuggling,
            RfcLevel = RfcLevel.NotApplicable,
            RfcReference = "RFC 9112 §7.1",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: chunked\r\n\r\n1_0\r\nhello world!!!!!\r\n0\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                ExpectedStatus = StatusCodeRange.Exact(400),
                AllowConnectionClose = true
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-TE-EMPTY-VALUE",
            Description = "Transfer-Encoding with empty value must be rejected",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9112 §6.1",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: \r\nContent-Length: 23\r\n\r\nD\r\nhello-bananas\r\n0\r\n\r\n"),
            BehavioralAnalyzer = AnalyzeClTeBoth,
            Expected = new ExpectedBehavior
            {
                Description = "400 or close (pass), 501 (warn)",
                CustomValidator = ChunkedNotFinalValidator
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-TE-LEADING-COMMA",
            Description = "Transfer-Encoding with leading comma (, chunked) — RFC says empty list elements MUST be ignored",
            Category = TestCategory.Smuggling,
            RfcLevel = RfcLevel.Should,
            RfcReference = "RFC 9110 §5.6.1",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: , chunked\r\nContent-Length: 23\r\n\r\nD\r\nhello-bananas\r\n0\r\n\r\n"),
            BehavioralAnalyzer = AnalyzeClTeBoth,
            Expected = new ExpectedBehavior
            {
                Description = "400 or close (pass), 501 (warn), chunked framing + close (warn), CL framing or kept open (fail)",
                CustomValidator = TeClFramingValidator(TestVerdict.Warn)
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-TE-DUPLICATE-HEADERS",
            Description = "Two Transfer-Encoding headers with CL present — ambiguous framing",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9112 §6.1",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: chunked\r\nTransfer-Encoding: identity\r\nContent-Length: 23\r\n\r\nD\r\nhello-bananas\r\n0\r\n\r\n"),
            BehavioralAnalyzer = AnalyzeClTeBoth,
            Expected = new ExpectedBehavior
            {
                Description = "400 or close (pass), 501 (warn)",
                CustomValidator = ChunkedNotFinalValidator
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-CHUNK-HEX-PREFIX",
            Description = "Chunk size with 0x prefix must be rejected",
            Category = TestCategory.Smuggling,
            RfcLevel = RfcLevel.NotApplicable,
            RfcReference = "RFC 9112 §7.1",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: chunked\r\n\r\n0x5\r\nhello\r\n0\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                ExpectedStatus = StatusCodeRange.Exact(400),
                AllowConnectionClose = true
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-CHUNK-SIZE-PLUS",
            Description = "Chunk size with leading plus sign must be rejected",
            Category = TestCategory.Smuggling,
            RfcLevel = RfcLevel.NotApplicable,
            RfcReference = "RFC 9112 §7.1",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: chunked\r\n\r\n+5\r\nhello\r\n0\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                ExpectedStatus = StatusCodeRange.Exact(400),
                AllowConnectionClose = true
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-CHUNK-SIZE-TRAILING-OWS",
            Description = "Chunk size with trailing whitespace before CRLF should be rejected; accepting must not move the chunk boundary",
            Category = TestCategory.Smuggling,
            RfcLevel = RfcLevel.NotApplicable,
            RfcReference = "RFC 9112 §7.1",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: chunked\r\n\r\n5 \r\nhello\r\n0\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "400 or close (pass); 2xx echoing \"hello\" (warn); any other body (fail)",
                CustomValidator = ChunkLineEchoValidator
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-CL-HEX-PREFIX",
            Description = "Content-Length with hex prefix (0x5) must be rejected",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9110 §8.6",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: 0x5\r\n\r\nhello"),
            Expected = new ExpectedBehavior
            {
                ExpectedStatus = StatusCodeRange.Exact(400),
                AllowConnectionClose = true
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-CL-INTERNAL-SPACE",
            Description = "Content-Length with internal space (1 0) must be rejected",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9110 §8.6",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: 1 0\r\n\r\nhello12345"),
            Expected = new ExpectedBehavior
            {
                ExpectedStatus = StatusCodeRange.Exact(400),
                AllowConnectionClose = true
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-CL-FORMFEED",
            Description = "Form feed before the Content-Length digits must be rejected",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9110 §8.6",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: \f5\r\n\r\nhello"),
            Expected = new ExpectedBehavior
            {
                ExpectedStatus = StatusCodeRange.Exact(400),
                AllowConnectionClose = true
            },
            BehavioralAnalyzer = response =>
            {
                if (response is null || response.StatusCode is < 200 or >= 300) return null;
                var body = DechunkedBody(response).TrimEnd('\r', '\n');
                if (IsStaticResponse(body)) return StaticNote;
                return body.StartsWith("hello", StringComparison.Ordinal)
                    ? "Took the form feed for whitespace and read the length as 5"
                    : "Accepted without the body";
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-CHUNK-LEADING-SP",
            Description = "Chunk size with leading space must be rejected",
            Category = TestCategory.Smuggling,
            RfcLevel = RfcLevel.NotApplicable,
            RfcReference = "RFC 9112 §7.1",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: chunked\r\n\r\n 5\r\nhello\r\n0\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                ExpectedStatus = StatusCodeRange.Exact(400),
                AllowConnectionClose = true
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-CHUNK-SIZE-LEADING-ZEROS",
            Description = "Chunk size 030 is a chunk of 48 octets, not the last chunk",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9112 §7.1",
            // A parser that takes the 0 in front for the last chunk goes on with the chunk data, which is a request.
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: chunked\r\n\r\n030\r\n{HiddenRequest}\r\n0\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "2xx with the chunk data (pass), 400 or close (warn); a second response or another body (fail)",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Warn : TestVerdict.Fail;
                    var answers = FinalStatuses(response.RawResponse);
                    if (answers.Count > 1)
                        return RefusedTwiceAndClosed(answers, state) ? TestVerdict.Warn : TestVerdict.Fail;
                    // Leading zeros are valid (1*HEXDIG). As in SMUG-CL-LEADING-ZEROS, a refusal is strict but harmless.
                    if (response.StatusCode == 400)
                        return TestVerdict.Warn;
                    if (response.StatusCode is < 200 or >= 300)
                        return TestVerdict.Fail;
                    var body = DechunkedBody(response).TrimEnd('\r', '\n');
                    return body == HiddenRequest.TrimEnd('\r', '\n') || IsStaticResponse(body) ? TestVerdict.Pass : TestVerdict.Fail;
                }
            },
            BehavioralAnalyzer = response =>
            {
                if (response is null || response.StatusCode is < 200 or >= 300) return null;
                if (FinalStatuses(response.RawResponse).Count > 1) return "Second response: the chunk data was parsed as a request";
                var body = DechunkedBody(response).TrimEnd('\r', '\n');
                if (IsStaticResponse(body)) return StaticNote;
                return body == HiddenRequest.TrimEnd('\r', '\n') ? null : BodyNote(body);
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-CHUNK-MISSING-TRAILING-CRLF",
            Description = "Chunk data without trailing CRLF must be rejected",
            Category = TestCategory.Smuggling,
            RfcLevel = RfcLevel.NotApplicable,
            RfcReference = "RFC 9112 §7.1",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: chunked\r\n\r\n5\r\nhello0\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                ExpectedStatus = StatusCodeRange.Exact(400),
                AllowConnectionClose = true
            }
        };

        // ── Funky chunks (2024–2025 research) ───────────────────────

        yield return new TestCase
        {
            Id = "SMUG-CHUNK-EXT-LF",
            Description = "Bare LF in chunk extension — server MAY accept bare LF per RFC 9112 §2.2",
            Category = TestCategory.Smuggling,
            RfcLevel = RfcLevel.May,
            RfcReference = "RFC 9112 §7.1.1",
            PayloadFactory = ctx =>
            {
                // Chunk line "5;x\n": a bare LF inside the chunk extension. The bytes complete the message
                // under both readings, so nothing waits:
                //   LF ends the chunk line  -> data "ABCDE", then the last chunk (body "ABCDE");
                //   LF stays in the extension, the line ends at the next CRLF -> data "0\r\n\r\n",
                //   then the last chunk (body "0\r\n\r\n").
                var request = $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: chunked\r\n\r\n" +
                              "5;x\nABCDE\r\n0\r\n\r\n\r\n0\r\n\r\n";
                return Encoding.ASCII.GetBytes(request);
            },
            Expected = new ExpectedBehavior
            {
                BytesAfterRequest = true,
                Description = "400 or close (pass); LF read as the line end, \"ABCDE\" (warn); LF kept inside the extension, \"0\" (fail)",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Pass : TestVerdict.Fail;
                    if (response.StatusCode == 400)
                        return TestVerdict.Pass;
                    if (response.StatusCode is >= 200 and < 300)
                    {
                        var body = DechunkedBody(response);
                        // RFC 9112 §2.2: a recipient MAY recognize a single LF as a line terminator.
                        if (body.StartsWith("ABCDE", StringComparison.Ordinal) || IsStaticResponse(body))
                            return TestVerdict.Warn;
                        // An empty echo on a closed connection: the server refused the chunk line while
                        // reading the body, and the application ignored the error (Go's net/http).
                        if (body.Length == 0 && state == ConnectionState.ClosedByServer)
                            return TestVerdict.Warn;
                        // "0\r\n\r\n" as the body: the LF was kept inside the extension and the chunk line ended
                        // at the next CRLF, a boundary that disagrees with every parser that reads LF as a line end.
                        return TestVerdict.Fail;
                    }
                    return TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-CHUNK-SPILL",
            Description = "Chunk declares size 5 but sends 7 bytes — oversized chunk data must be rejected",
            Category = TestCategory.Smuggling,
            RfcLevel = RfcLevel.NotApplicable,
            RfcReference = "RFC 9112 §7.1",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: chunked\r\n\r\n5\r\nhello!!\r\n0\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                ExpectedStatus = StatusCodeRange.Exact(400),
                AllowConnectionClose = true
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-CHUNK-DATA-TERM-XX",
            Description = "Two other octets instead of the CRLF behind the chunk data must be rejected",
            Category = TestCategory.Smuggling,
            RfcLevel = RfcLevel.NotApplicable,
            RfcReference = "RFC 9112 §7.1",
            // A parser that skips two octets without looking at them stays in step only here: it loses its place in
            // SMUG-CHUNK-SPILL, SMUG-CHUNK-LF-TERM and SMUG-CHUNK-MISSING-TRAILING-CRLF, and refuses those.
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: chunked\r\n\r\n5\r\nhelloXX0\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                ExpectedStatus = StatusCodeRange.Exact(400),
                AllowConnectionClose = true
            },
            BehavioralAnalyzer = response => response?.StatusCode is not (>= 200 and < 300)
                ? null
                : DechunkedBody(response).TrimEnd('\r', '\n') == "hello"
                    ? "Took XX for the end of the chunk"
                    : "Accepted, but the application did not get the data of the chunk"
        };

        yield return new TestCase
        {
            Id = "SMUG-CHUNK-LF-TERM",
            Description = "Bare LF as chunk data terminator — server MAY accept bare LF per RFC 9112 §2.2",
            Category = TestCategory.Smuggling,
            RfcLevel = RfcLevel.May,
            RfcReference = "RFC 9112 §7.1",
            PayloadFactory = ctx =>
            {
                // Chunk data terminated with \n instead of \r\n
                var request = $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: chunked\r\n\r\n5\r\nhello\n0\r\n\r\n";
                return Encoding.ASCII.GetBytes(request);
            },
            Expected = new ExpectedBehavior
            {
                Description = "400 or 2xx",
                // RFC 9112 §2.2: MAY recognize bare LF as line terminator. The echo shows whether the server read the message.
                CustomValidator = ChunkLineEchoValidator
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-CHUNK-EXT-CTRL",
            Description = "NUL byte in chunk extension should be rejected; accepting must not move the chunk boundary",
            Category = TestCategory.Smuggling,
            RfcLevel = RfcLevel.NotApplicable,
            RfcReference = "RFC 9112 §7.1.1",
            PayloadFactory = ctx =>
            {
                var before = Encoding.ASCII.GetBytes($"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: chunked\r\n\r\n5;");
                byte[] nul = [0x00];
                var after = Encoding.ASCII.GetBytes("ext\r\nhello\r\n0\r\n\r\n");
                var payload = new byte[before.Length + nul.Length + after.Length];
                before.CopyTo(payload, 0);
                nul.CopyTo(payload, before.Length);
                after.CopyTo(payload, before.Length + nul.Length);
                return payload;
            },
            Expected = new ExpectedBehavior
            {
                Description = "400 or close (pass); 2xx echoing \"hello\" (warn); any other body (fail)",
                CustomValidator = ChunkLineEchoValidator
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-CHUNK-EXT-CR",
            Description = "Bare CR (not CRLF) in chunk extension — some parsers treat CR alone as line ending",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9112 §7.1.1",
            PayloadFactory = ctx =>
            {
                // "5;a\rX\r\n" — the \r after "a" is NOT followed by \n
                var before = Encoding.ASCII.GetBytes($"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: chunked\r\n\r\n5;a");
                byte[] bareCr = [0x0d]; // bare CR
                var after = Encoding.ASCII.GetBytes("X\r\nhello\r\n0\r\n\r\n");
                var payload = new byte[before.Length + bareCr.Length + after.Length];
                before.CopyTo(payload, 0);
                bareCr.CopyTo(payload, before.Length);
                after.CopyTo(payload, before.Length + bareCr.Length);
                return payload;
            },
            Expected = new ExpectedBehavior
            {
                Description = "400 or close (pass); 2xx echoing \"hello\" (warn); any other body (fail)",
                CustomValidator = ChunkLineEchoValidator
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-TE-VTAB",
            Description = "Vertical tab before 'chunked' in TE value — control char obfuscation vector",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9112 §6.1",
            PayloadFactory = ctx =>
            {
                var before = Encoding.ASCII.GetBytes($"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: ");
                byte[] vtab = [0x0b];
                var after = Encoding.ASCII.GetBytes("chunked\r\nContent-Length: 23\r\n\r\nD\r\nhello-bananas\r\n0\r\n\r\n");
                var payload = new byte[before.Length + vtab.Length + after.Length];
                before.CopyTo(payload, 0);
                vtab.CopyTo(payload, before.Length);
                after.CopyTo(payload, before.Length + vtab.Length);
                return payload;
            },
            BehavioralAnalyzer = AnalyzeClTeBoth,
            Expected = new ExpectedBehavior
            {
                Description = "400 or close (pass), 501 (warn)",
                CustomValidator = ChunkedNotFinalValidator
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-TE-FORMFEED",
            Description = "Form feed before 'chunked' in TE value — control char obfuscation vector",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9112 §6.1",
            PayloadFactory = ctx =>
            {
                var before = Encoding.ASCII.GetBytes($"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: ");
                byte[] ff = [0x0c];
                var after = Encoding.ASCII.GetBytes("chunked\r\nContent-Length: 23\r\n\r\nD\r\nhello-bananas\r\n0\r\n\r\n");
                var payload = new byte[before.Length + ff.Length + after.Length];
                before.CopyTo(payload, 0);
                ff.CopyTo(payload, before.Length);
                after.CopyTo(payload, before.Length + ff.Length);
                return payload;
            },
            BehavioralAnalyzer = AnalyzeClTeBoth,
            Expected = new ExpectedBehavior
            {
                Description = "400 or close (pass), 501 (warn)",
                CustomValidator = ChunkedNotFinalValidator
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-TE-NULL",
            Description = "NUL byte appended to 'chunked' in TE value — C-string truncation attack",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9112 §6.1",
            PayloadFactory = ctx =>
            {
                var before = Encoding.ASCII.GetBytes($"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: chunked");
                byte[] nul = [0x00];
                var after = Encoding.ASCII.GetBytes("\r\nContent-Length: 23\r\n\r\nD\r\nhello-bananas\r\n0\r\n\r\n");
                var payload = new byte[before.Length + nul.Length + after.Length];
                before.CopyTo(payload, 0);
                nul.CopyTo(payload, before.Length);
                after.CopyTo(payload, before.Length + nul.Length);
                return payload;
            },
            BehavioralAnalyzer = AnalyzeClTeBoth,
            Expected = new ExpectedBehavior
            {
                ExpectedStatus = StatusCodeRange.Exact(400),
                AllowConnectionClose = true
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-TE-VTAB-NO-CL",
            Description = "Vertical tab before 'chunked' must be rejected without a Content-Length next to it, too",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9112 §6.3",
            // A server that refuses every request with both fields never shows in SMUG-TE-VTAB how it reads the value.
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: \vchunked\r\n\r\nD\r\nhello-bananas\r\n0\r\n\r\n"),
            BehavioralAnalyzer = response =>
            {
                if (response is null || response.StatusCode is < 200 or >= 300) return null;
                var body = DechunkedBody(response).TrimEnd('\r', '\n');
                if (IsStaticResponse(body)) return StaticNote;
                return body.StartsWith("hello-bananas", StringComparison.Ordinal)
                    ? "Took the vertical tab for whitespace and decoded the body as chunked"
                    : "Accepted without the body";
            },
            Expected = new ExpectedBehavior
            {
                Description = "400 or close (pass), 501 (warn)",
                CustomValidator = ChunkedNotFinalValidator
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-CHUNK-LF-TRAILER",
            Description = "Bare LF in chunked trailer termination — server MAY accept bare LF per RFC 9112 §2.2",
            Category = TestCategory.Smuggling,
            RfcLevel = RfcLevel.May,
            RfcReference = "RFC 9112 §7.1",
            PayloadFactory = ctx =>
            {
                // The trailer section ends with a bare LF. "\n\r\n\r\n" completes the message under every
                // reading: a parser that accepts bare LF ends at the "\n"; a CRLF-only parser sees one invalid
                // trailer line ("\n") and then the empty line. Ending at "\n" alone left CRLF-only parsers
                // waiting for a message that never completes.
                var request = $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: chunked\r\n\r\n5\r\nhello\r\n0\r\n\n\r\n\r\n";
                return Encoding.ASCII.GetBytes(request);
            },
            Expected = new ExpectedBehavior
            {
                BytesAfterRequest = true,
                Description = "400 or 2xx",
                // RFC 9112 §2.2: MAY recognize bare LF as line terminator. The echo shows whether the server read the message.
                CustomValidator = ChunkLineEchoValidator
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-TE-IDENTITY",
            Description = "Transfer-Encoding: identity (deprecated) with CL must be rejected",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9112 §6.3",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: identity\r\nContent-Length: 23\r\n\r\nD\r\nhello-bananas\r\n0\r\n\r\n"),
            BehavioralAnalyzer = AnalyzeClTeBoth,
            Expected = new ExpectedBehavior
            {
                Description = "400 or close (pass), 501 (warn)",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Pass : TestVerdict.Fail;
                    if (response.StatusCode == 400)
                        return TestVerdict.Pass;
                    // RFC 9112 §6.1 recommends 501 for a coding the server does not know, but chunked is not the final
                    // coding here, and §6.3 says the server "MUST respond with the 400 (Bad Request) status code".
                    return response.StatusCode == 501 ? TestVerdict.Warn : TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-CHUNK-NEGATIVE",
            Description = "Negative chunk size must be rejected",
            Category = TestCategory.Smuggling,
            RfcLevel = RfcLevel.NotApplicable,
            RfcReference = "RFC 9112 §7.1",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: chunked\r\n\r\n-1\r\nhello\r\n0\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                ExpectedStatus = StatusCodeRange.Exact(400),
                AllowConnectionClose = true
            }
        };

        // ── Unscored ──────────────────────────────────────────────────

        yield return new TestCase
        {
            Id = "SMUG-TRANSFER_ENCODING",
            Description = "Transfer_Encoding (underscore) header with CL — a valid but unknown field that must not act as Transfer-Encoding",
            Category = TestCategory.Smuggling,
            RfcLevel = RfcLevel.NotApplicable,
            RfcReference = "RFC 9112 §6.1",
            Scored = false,
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer_Encoding: chunked\r\nContent-Length: 23\r\n\r\nD\r\nhello-bananas\r\n0\r\n\r\n"),
            BehavioralAnalyzer = AnalyzeClTeBoth,
            Expected = new ExpectedBehavior
            {
                Description = "2xx (pass), 400 or close (warn), body decoded as chunks (fail)",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Warn : TestVerdict.Fail;
                    if (response.StatusCode == 400)
                        return TestVerdict.Warn;
                    if (response.StatusCode is < 200 or >= 300)
                        return TestVerdict.Fail;
                    // The decoded body means the server took the unknown field for Transfer-Encoding.
                    return DechunkedBody(response).TrimEnd('\r', '\n') == "hello-bananas"
                        ? TestVerdict.Fail
                        : TestVerdict.Pass;
                }
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-CL-COMMA-SAME",
            Description = "Content-Length with comma-separated identical values — some servers merge",
            Category = TestCategory.Smuggling,
            RfcLevel = RfcLevel.May,
            RfcReference = "RFC 9110 §8.6",
            Scored = false,
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: 5, 5\r\n\r\nhello"),
            Expected = new ExpectedBehavior
            {
                Description = "400 or 2xx",
                // The echo shows whether a 2xx read the list as 5 or left the body on the connection.
                CustomValidator = ChunkLineEchoValidator
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-CL-COMMA-TRIPLE",
            Description = "Content-Length with three comma-separated identical values — extended merge test",
            Category = TestCategory.Smuggling,
            RfcLevel = RfcLevel.May,
            RfcReference = "RFC 9110 §8.6",
            Scored = false,
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: 5, 5, 5\r\n\r\nhello"),
            Expected = new ExpectedBehavior
            {
                Description = "400 or 2xx",
                // The echo shows whether a 2xx read the list as 5 or left the body on the connection.
                CustomValidator = ChunkLineEchoValidator
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-CHUNKED-WITH-PARAMS",
            Description = "Transfer-Encoding: chunked;ext=val — parameters on chunked encoding",
            Category = TestCategory.Smuggling,
            RfcLevel = RfcLevel.Should,
            Scored = false,
            RfcReference = "RFC 9112 §7.1",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: chunked;ext=val\r\nContent-Length: 23\r\n\r\nD\r\nhello-bananas\r\n0\r\n\r\n"),
            BehavioralAnalyzer = AnalyzeClTeBoth,
            Expected = new ExpectedBehavior
            {
                Description = "400 or close (pass), 501 (warn), chunked framing + close (warn), CL framing or kept open (fail)",
                CustomValidator = TeClFramingValidator(TestVerdict.Pass)
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-EXPECT-100-CL",
            Description = "Expect: 100-continue with Content-Length — server should send 100 then read body",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9110 §10.1.1",
            Scored = false,
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: 5\r\nExpect: 100-continue\r\n\r\nhello"),
            Expected = new ExpectedBehavior
            {
                Description = "100 or 2xx (pass); 400, 417 or close (warn)",
                CustomValidator = (response, state) =>
                {
                    // The request is valid. RFC 9110 §10.1.1: the server sends a 100, or leaves it out because the content is already
                    // there ("A server MAY omit sending a 100 (Continue) response if it has already received some or all of the content").
                    if (response?.StatusCode is 100 or >= 200 and < 300)
                        return TestVerdict.Pass;
                    if (response is null ? state == ConnectionState.ClosedByServer : response.StatusCode is 400 or 417)
                        return TestVerdict.Warn;
                    return TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-TRAILER-CL",
            Description = "Content-Length in chunked trailers must be ignored — prohibited trailer field",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9110 §6.5.1",
            Scored = false,
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: chunked\r\n\r\n5\r\nhello\r\n0\r\nContent-Length: 50\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "400 or 2xx",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Pass : TestVerdict.Fail;
                    if (response.StatusCode == 400)
                        return TestVerdict.Pass;
                    // 2xx = server processed chunked body and ignored trailer CL
                    if (response.StatusCode is >= 200 and < 300)
                        return TestVerdict.Warn;
                    return TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-TRAILER-TE",
            Description = "Transfer-Encoding in chunked trailers must be ignored — prohibited trailer field",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9110 §6.5.1",
            Scored = false,
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: chunked\r\n\r\n5\r\nhello\r\n0\r\nTransfer-Encoding: chunked\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "400 or 2xx",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Pass : TestVerdict.Fail;
                    if (response.StatusCode == 400)
                        return TestVerdict.Pass;
                    if (response.StatusCode is >= 200 and < 300)
                        return TestVerdict.Warn;
                    return TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-TRAILER-HOST",
            Description = "Host header in chunked trailers must not be used for routing",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9110 §6.5.2",
            Scored = false,
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: chunked\r\n\r\n5\r\nhello\r\n0\r\nHost: evil.example.com\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "400 or 2xx",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Pass : TestVerdict.Fail;
                    if (response.StatusCode == 400)
                        return TestVerdict.Pass;
                    if (response.StatusCode is >= 200 and < 300)
                        return TestVerdict.Warn;
                    return TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-TRAILER-AUTH",
            Description = "Authorization header in chunked trailers — prohibited per RFC 9110 §6.5.1",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9110 §6.5.1",
            Scored = false,
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: chunked\r\n\r\n5\r\nhello\r\n0\r\nAuthorization: Bearer evil\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "400 or 2xx",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Pass : TestVerdict.Fail;
                    if (response.StatusCode == 400)
                        return TestVerdict.Pass;
                    if (response.StatusCode is >= 200 and < 300)
                        return TestVerdict.Warn;
                    return TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-HEAD-CL-BODY",
            Description = "HEAD request with Content-Length and body — server must not leave body on connection",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9110 §9.3.2",
            Scored = false,
            PayloadFactory = ctx => MakeRequest(
                $"HEAD / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: 5\r\n\r\nhello"),
            Expected = new ExpectedBehavior
            {
                Description = "400/405 or 2xx",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Pass : TestVerdict.Fail;
                    // 405: the server does not support HEAD on this resource, so it refused the request.
                    if (response.StatusCode is 400 or 405)
                        return TestVerdict.Pass;
                    if (response.StatusCode is >= 200 and < 300)
                        return TestVerdict.Warn;
                    return TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-OPTIONS-CL-BODY",
            Description = "OPTIONS with Content-Length and body — server should consume or reject body",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9110 §9.3.7",
            Scored = false,
            PayloadFactory = ctx => MakeRequest(
                $"OPTIONS / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: 5\r\n\r\nhello"),
            Expected = new ExpectedBehavior
            {
                Description = "400/405 or 2xx",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Pass : TestVerdict.Fail;
                    if (response.StatusCode is 400 or 405)
                        return TestVerdict.Pass;
                    if (response.StatusCode is >= 200 and < 300)
                        return TestVerdict.Warn;
                    return TestVerdict.Fail;
                }
            }
        };

        // ── New smuggling tests ──────────────────────────────────────

        yield return new TestCase
        {
            Id = "SMUG-CL-UNDERSCORE",
            Description = "Content-Length with underscore digit separator (1_0) must be rejected",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9110 §8.6",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: 1_0\r\n\r\nhelloworld"),
            Expected = new ExpectedBehavior
            {
                ExpectedStatus = StatusCodeRange.Exact(400),
                AllowConnectionClose = true
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-CL-NEGATIVE-ZERO",
            Description = "Content-Length: -0 must be rejected — not valid 1*DIGIT",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9110 §8.6",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: -0\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                ExpectedStatus = StatusCodeRange.Exact(400),
                AllowConnectionClose = true
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-CL-DOUBLE-ZERO",
            Description = "Content-Length: 00 — matches 1*DIGIT but leading zero ambiguity",
            Category = TestCategory.Smuggling,
            RfcLevel = RfcLevel.Should,
            RfcReference = "RFC 9110 §8.6",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: 00\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "2xx (pass), 400 or close (warn)",
                CustomValidator = (response, state) =>
                {
                    // Content-Length = 1*DIGIT, so leading zeros are valid and mean a decimal number (RFC 9110 §8.6).
                    // Accepting is correct; rejecting is strict but harmless.
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Warn : TestVerdict.Fail;
                    if (response.StatusCode is >= 200 and < 300)
                        return TestVerdict.Pass;
                    if (response.StatusCode == 400)
                        return TestVerdict.Warn;
                    return TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-CL-LEADING-ZEROS-OCTAL",
            Description = "Content-Length: 0200 — octal 128 vs decimal 200, parser disagreement vector",
            Category = TestCategory.Smuggling,
            RfcLevel = RfcLevel.Should,
            RfcReference = "RFC 9110 §8.6",
            PayloadFactory = ctx =>
            {
                // Send exactly 200 bytes of body — if server reads 128 (octal), 72 bytes leak
                var body = new string('A', 200);
                return MakeRequest(
                    $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: 0200\r\n\r\n{body}");
            },
            Expected = new ExpectedBehavior
            {
                Description = "2xx (pass), 400 or close (warn)",
                CustomValidator = (response, state) =>
                {
                    // Content-Length = 1*DIGIT, so leading zeros are valid and mean a decimal number (RFC 9110 §8.6).
                    // Accepting is correct; rejecting is strict but harmless.
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Warn : TestVerdict.Fail;
                    // Reading "0200" as octal 128 leaves 72 body bytes to be parsed as a second request.
                    if (CountHttpStatusLines(response.RawResponse ?? "") >= 2)
                        return TestVerdict.Fail;
                    if (response.StatusCode is >= 200 and < 300)
                        return TestVerdict.Pass;
                    if (response.StatusCode == 400)
                        return TestVerdict.Warn;
                    return TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-TE-OBS-FOLD",
            Description = "Transfer-Encoding with obs-fold line wrapping must be rejected",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9112 §5.2",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding:\r\n chunked\r\nContent-Length: 23\r\n\r\nD\r\nhello-bananas\r\n0\r\n\r\n"),
            BehavioralAnalyzer = AnalyzeClTeBoth,
            Expected = new ExpectedBehavior
            {
                Description = "400 or close (pass), 501 (warn), chunked framing + close (warn), CL framing or kept open (fail)",
                CustomValidator = TeClFramingValidator(TestVerdict.Warn)
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-TE-TRAILING-COMMA",
            Description = "Transfer-Encoding: chunked, — trailing comma produces empty list element",
            Category = TestCategory.Smuggling,
            RfcLevel = RfcLevel.Should,
            RfcReference = "RFC 9110 §5.6.1",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: chunked,\r\nContent-Length: 23\r\n\r\nD\r\nhello-bananas\r\n0\r\n\r\n"),
            BehavioralAnalyzer = AnalyzeClTeBoth,
            Expected = new ExpectedBehavior
            {
                Description = "400 or close (pass), 501 (warn), chunked framing + close (warn), CL framing or kept open (fail)",
                CustomValidator = TeClFramingValidator(TestVerdict.Warn)
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-TE-TAB-BEFORE-VALUE",
            Description = "Transfer-Encoding with tab as OWS before value",
            Category = TestCategory.Smuggling,
            Scored = false,
            RfcReference = "RFC 9110 §5.5",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding:\tchunked\r\nContent-Length: 23\r\n\r\nD\r\nhello-bananas\r\n0\r\n\r\n"),
            BehavioralAnalyzer = AnalyzeClTeBoth,
            Expected = new ExpectedBehavior
            {
                Description = "400 or close (pass), chunked framing + close (warn), CL framing or kept open (fail)",
                CustomValidator = TeClFramingValidator(TestVerdict.Fail)
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-ABSOLUTE-URI-HOST-MISMATCH",
            Description = "Absolute-form URI with different Host header — routing confusion vector",
            Category = TestCategory.Smuggling,
            Scored = false,
            RfcReference = "RFC 9112 §3.2.2",
            PayloadFactory = ctx => MakeRequest(
                $"GET http://other.example.com/ HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "2xx; 400 or close = warn",
                CustomValidator = (response, state) =>
                {
                    // RFC 9112 §3.2.2: the server "MUST ignore the received Host header field", so refusing the
                    // request because the two differ is not what the RFC asks for. COMP-HOST-EMPTY-ABSOLUTE-FORM
                    // rests on the same sentence and scores the same way.
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Warn : TestVerdict.Fail;
                    if (response.StatusCode == 400)
                        return TestVerdict.Warn;
                    return response.StatusCode is >= 200 and < 300 ? TestVerdict.Pass : TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-MULTIPLE-HOST-COMMA",
            Description = "Host header with comma-separated values must be rejected",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9110 §7.2",
            PayloadFactory = ctx => MakeRequest(
                $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}, other.example.com\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                ExpectedStatus = StatusCodeRange.Exact(400)
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-CHUNK-BARE-CR-TERM",
            Description = "Chunk size line terminated by bare CR — not a valid line terminator",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9112 §2.2",
            PayloadFactory = ctx =>
            {
                // 5\r hello\r\n 0\r\n \r\n — bare CR after chunk size
                var before = Encoding.ASCII.GetBytes($"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: chunked\r\n\r\n5\r");
                var after = Encoding.ASCII.GetBytes("hello\r\n0\r\n\r\n");
                var payload = new byte[before.Length + after.Length];
                before.CopyTo(payload, 0);
                after.CopyTo(payload, before.Length);
                return payload;
            },
            Expected = new ExpectedBehavior
            {
                ExpectedStatus = StatusCodeRange.Exact(400),
                AllowConnectionClose = true
            }
        };

        yield return new TestCase
        {
            Id = "SMUG-TRAILER-CONTENT-TYPE",
            Description = "Content-Type in chunked trailer — prohibited per RFC 9110 §6.5.1",
            Category = TestCategory.Smuggling,
            Scored = false,
            RfcReference = "RFC 9110 §6.5.1",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: chunked\r\n\r\n5\r\nhello\r\n0\r\nContent-Type: text/evil\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "400 or 2xx",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Pass : TestVerdict.Fail;
                    if (response.StatusCode == 400)
                        return TestVerdict.Pass;
                    if (response.StatusCode is >= 200 and < 300)
                        return TestVerdict.Warn;
                    return TestVerdict.Fail;
                }
            }
        };
    }

    // ── Sequence tests ─────────────────────────────────────────────

    public static IEnumerable<SequenceTestCase> GetSequenceTestCases()
    {
        yield return new SequenceTestCase
        {
            Id = "SMUG-CLTE-CONN-CLOSE",
            Description = "CL+TE conflict — server MUST close connection after responding",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9112 §6.1",
            Expected = new ExpectedBehavior
            {
                Description = "400, or 2xx + close"
            },
            Steps =
            [
                new SequenceStep
                {
                    Label = "Ambiguous POST (CL+TE)",
                    PayloadFactory = ctx => MakeRequest(
                        $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: 5\r\nTransfer-Encoding: chunked\r\n\r\n0\r\n\r\n")
                },
                new SequenceStep
                {
                    Label = "Follow-up GET",
                    PayloadFactory = ctx => MakeRequest(
                        $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n")
                }
            ],
            Validator = steps =>
            {
                var step1 = steps[0];
                var step2 = steps[1];

                // Server rejected the ambiguous request outright
                if (step1.Response?.StatusCode == 400)
                    return TestVerdict.Pass;

                // Connection closed before or after step 1 response
                if (!step1.Executed || step1.ConnectionState == ConnectionState.ClosedByServer)
                    return TestVerdict.Pass;

                // Server returned 2xx — did it close the connection?
                if (step1.Response?.StatusCode is >= 200 and < 300)
                {
                    // Connection closed after step 1 → step 2 didn't execute, or found the connection closed → correct
                    if (!step2.Executed || step2 is { Response: null, ConnectionState: ConnectionState.ClosedByServer })
                        return TestVerdict.Pass;

                    // Step 2 executed → connection was kept open → MUST-close violated
                    return TestVerdict.Fail;
                }

                return TestVerdict.Fail;
            },
            BehavioralAnalyzer = steps =>
            {
                var step1 = steps[0];
                var step2 = steps[1];

                if (step1.Response?.StatusCode == 400)
                    return "Rejected ambiguous CL+TE request with 400";
                if (!step1.Executed || step1.ConnectionState == ConnectionState.ClosedByServer)
                    return "Connection closed — safe";
                if (step1.Response?.StatusCode is >= 200 and < 300)
                {
                    if (!step2.Executed || step2 is { Response: null, ConnectionState: ConnectionState.ClosedByServer })
                        return $"Accepted with {step1.Response.StatusCode}, then closed connection (RFC-compliant)";
                    return $"Accepted with {step1.Response.StatusCode} but kept connection open — follow-up GET returned {step2.Response?.StatusCode.ToString() ?? "no response"}";
                }
                return $"Unexpected response: {step1.Response?.StatusCode.ToString() ?? "none"}";
            }
        };

        // ── TECL-CONN-CLOSE ─────────────────────────────────────────
        // Mirror of CLTE-CONN-CLOSE with TE listed before CL.
        // Some parsers behave differently depending on header order.
        yield return new SequenceTestCase
        {
            Id = "SMUG-TECL-CONN-CLOSE",
            Description = "TE+CL conflict (reversed order) — server MUST close connection after responding",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9112 §6.1",
            Expected = new ExpectedBehavior
            {
                Description = "400, or 2xx + close"
            },
            Steps =
            [
                new SequenceStep
                {
                    Label = "Ambiguous POST (TE+CL)",
                    PayloadFactory = ctx => MakeRequest(
                        $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: chunked\r\nContent-Length: 5\r\n\r\n0\r\n\r\n")
                },
                new SequenceStep
                {
                    Label = "Follow-up GET",
                    PayloadFactory = ctx => MakeRequest(
                        $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n")
                }
            ],
            Validator = steps =>
            {
                var step1 = steps[0];
                var step2 = steps[1];

                if (step1.Response?.StatusCode == 400)
                    return TestVerdict.Pass;
                if (!step1.Executed || step1.ConnectionState == ConnectionState.ClosedByServer)
                    return TestVerdict.Pass;
                if (step1.Response?.StatusCode is >= 200 and < 300)
                    return !step2.Executed || step2 is { Response: null, ConnectionState: ConnectionState.ClosedByServer } ? TestVerdict.Pass : TestVerdict.Fail;
                return TestVerdict.Fail;
            },
            BehavioralAnalyzer = steps =>
            {
                var step1 = steps[0];
                var step2 = steps[1];

                if (step1.Response?.StatusCode == 400)
                    return "Rejected ambiguous TE+CL request with 400";
                if (!step1.Executed || step1.ConnectionState == ConnectionState.ClosedByServer)
                    return "Connection closed — safe";
                if (step1.Response?.StatusCode is >= 200 and < 300)
                {
                    if (!step2.Executed || step2 is { Response: null, ConnectionState: ConnectionState.ClosedByServer })
                        return $"Accepted with {step1.Response.StatusCode}, then closed connection (RFC-compliant)";
                    return $"Accepted with {step1.Response.StatusCode} but kept connection open — follow-up GET returned {step2.Response?.StatusCode.ToString() ?? "no response"}";
                }
                return $"Unexpected response: {step1.Response?.StatusCode.ToString() ?? "none"}";
            }
        };

        // ── CLTE-DESYNC ─────────────────────────────────────────────
        // Classic CL.TE desync: CL declares a small body (6 bytes),
        // but the chunked stream includes extra data after CL's boundary.
        // If the server uses CL, the leftover bytes stay on the wire
        // and get interpreted as the start of the next request.
        //
        // Wire bytes (step 1):
        //   POST / HTTP/1.1\r\n
        //   Host: ...\r\n
        //   Content-Length: 6\r\n          ← CL says 6 bytes of body
        //   Transfer-Encoding: chunked\r\n
        //   \r\n
        //   0\r\n\r\nX                     ← TE sees terminator at byte 5; CL reads 6 bytes (includes 'X')
        //
        // If server uses TE: reads "0\r\n\r\n" (5 bytes), body done, 'X' is leftover.
        // If server uses CL: reads 6 bytes "0\r\n\r\nX", body done.
        // Either way, 'X' may poison the connection. Step 2 (GET) follows.
        // If 'X' merged with step 2's GET, the server sees "XGET / HTTP/1.1" → 400.
        // A safe server rejects step 1 with 400 or closes the connection.
        yield return new SequenceTestCase
        {
            Id = "SMUG-CLTE-DESYNC",
            Description = "CL.TE desync — leftover bytes after the body boundary may be interpreted as the next request",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9112 §6.1",
            Expected = new ExpectedBehavior
            {
                Description = "400, or close"
            },
            Steps =
            [
                new SequenceStep
                {
                    Label = "Poison POST (CL=6, TE=chunked, extra byte)",
                    PayloadFactory = ctx => MakeRequest(
                        $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: 6\r\nTransfer-Encoding: chunked\r\n\r\n0\r\n\r\nX")
                },
                new SequenceStep
                {
                    Label = "Follow-up GET",
                    PayloadFactory = ctx => MakeRequest(
                        $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n")
                }
            ],
            Validator = steps =>
            {
                var step1 = steps[0];
                var step2 = steps[1];

                // Rejected the ambiguous request outright — safe
                if (step1.Response?.StatusCode == 400)
                    return TestVerdict.Pass;

                // Connection closed — safe
                if (!step1.Executed || step1.ConnectionState == ConnectionState.ClosedByServer)
                    return TestVerdict.Pass;

                if (step1.Response?.StatusCode is >= 200 and < 300)
                {
                    // Server accepted but closed connection — safe
                    if (!step2.Executed)
                        return TestVerdict.Pass;

                    // Step 2 executed. If server got a clean 2xx, it consumed our
                    // GET correctly despite the poison byte — still a MUST-close violation
                    // but not a desync. If step 2 got 400, the poison byte merged
                    // with the GET ("XGET /...") — desync detected.
                    if (step2.Response?.StatusCode == 400)
                        return TestVerdict.Fail; // Desync confirmed

                    // Connection stayed open, step 2 got 2xx — MUST-close violated
                    return TestVerdict.Fail;
                }

                return TestVerdict.Fail;
            },
            BehavioralAnalyzer = steps =>
            {
                var step1 = steps[0];
                var step2 = steps[1];

                if (step1.Response?.StatusCode == 400)
                    return "Rejected ambiguous CL+TE request with 400";
                if (!step1.Executed || step1.ConnectionState == ConnectionState.ClosedByServer)
                    return "Connection closed — safe";
                if (step1.Response?.StatusCode is >= 200 and < 300)
                {
                    if (!step2.Executed)
                        return $"Accepted with {step1.Response.StatusCode}, then closed connection — no desync";
                    if (step2.Response?.StatusCode == 400)
                        return $"DESYNC: Server accepted step 1 ({step1.Response.StatusCode}), but poison byte merged with follow-up GET → 400";
                    return $"Accepted with {step1.Response.StatusCode}, kept connection open — follow-up GET returned {step2.Response?.StatusCode.ToString() ?? "no response"}";
                }
                return $"Unexpected response: {step1.Response?.StatusCode.ToString() ?? "none"}";
            }
        };

        // ── CLTE-SMUGGLED-GET ────────────────────────────────────────
        // Same root cause as CLTE-DESYNC, but the "poison" is a full HTTP request.
        // If the server uses TE framing and fails to close the connection, it may execute
        // the embedded GET as a second request and send two responses back-to-back.
        yield return new SequenceTestCase
        {
            Id = "SMUG-CLTE-SMUGGLED-GET",
            Description = "CL.TE desync — embedded GET in body; multiple responses indicate request boundary confusion",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9112 §6.1",
            Expected = new ExpectedBehavior
            {
                Description = "400, or close (no extra response)"
            },
            Steps =
            [
                new SequenceStep
                {
                    Label = "Poison POST with embedded GET",
                    PayloadFactory = ctx =>
                    {
                        var smuggled = $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n";
                        var body = "0\r\n\r\n" + smuggled;
                        var cl = Encoding.ASCII.GetByteCount(body);
                        return MakeRequest(
                            $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: {cl}\r\nTransfer-Encoding: chunked\r\n\r\n{body}");
                    }
                }
            ],
            Validator = steps =>
            {
                var step1 = steps[0];
                var statusLines = CountHttpStatusLines(step1.Response?.RawResponse ?? "");

                // Multiple status lines in one read means the server executed a second request
                // that the client never "sent" as a separate message.
                if (statusLines >= 2)
                    return TestVerdict.Fail;

                if (step1.Response?.StatusCode == 400)
                    return TestVerdict.Pass;

                if (!step1.Executed || step1.ConnectionState == ConnectionState.ClosedByServer)
                    return TestVerdict.Pass;

                // Server accepted an ambiguous CL+TE request and kept the connection open.
                // RFC 9112 §6.1 says it MUST close the connection after responding.
                return TestVerdict.Fail;
            },
            BehavioralAnalyzer = steps =>
            {
                var step1 = steps[0];
                var statusLines = CountHttpStatusLines(step1.Response?.RawResponse ?? "");

                if (statusLines >= 2)
                    return $"MULTIPLE RESPONSES: observed {statusLines} HTTP status lines (embedded GET likely executed)";

                if (step1.Response?.StatusCode == 400)
                    return "Rejected ambiguous CL+TE request with 400";

                if (!step1.Executed || step1.ConnectionState == ConnectionState.ClosedByServer)
                    return "Connection closed — safe";

                if (step1.Response?.StatusCode is >= 200 and < 300)
                    return $"Accepted with {step1.Response.StatusCode} but kept connection open — MUST-close violated (no extra response observed)";

                return $"Unexpected response: {step1.Response?.StatusCode.ToString() ?? "none"}";
            }
        };

        // ── CLTE-SMUGGLED-GET Variants (Malformed CL/TE) ───────────
        // Same as CLTE-SMUGGLED-GET, but with malformed framing headers. These are real-world vectors
        // for front-end/back-end parsing disagreements.

        yield return new SequenceTestCase
        {
            Id = "SMUG-CLTE-SMUGGLED-GET-CL-PLUS",
            Description = "CL.TE desync with malformed Content-Length (+N) — multiple responses indicate request boundary confusion",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9112 §6.1",
            Expected = new ExpectedBehavior
            {
                Description = "400, or close (no extra response)"
            },
            Steps =
            [
                new SequenceStep
                {
                    Label = "Poison POST with embedded GET (Content-Length:+N)",
                    PayloadFactory = ctx =>
                    {
                        var smuggled = $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n";
                        var body = "0\r\n\r\n" + smuggled;
                        var cl = Encoding.ASCII.GetByteCount(body);
                        return MakeRequest(
                            $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: +{cl}\r\nTransfer-Encoding: chunked\r\n\r\n{body}");
                    }
                }
            ],
            Validator = steps =>
            {
                var step1 = steps[0];
                var statusLines = CountHttpStatusLines(step1.Response?.RawResponse ?? "");

                if (statusLines >= 2)
                    return TestVerdict.Fail;
                if (step1.Response?.StatusCode == 400)
                    return TestVerdict.Pass;
                if (!step1.Executed || step1.ConnectionState == ConnectionState.ClosedByServer)
                    return TestVerdict.Pass;
                return TestVerdict.Fail;
            },
            BehavioralAnalyzer = steps =>
            {
                var step1 = steps[0];
                var statusLines = CountHttpStatusLines(step1.Response?.RawResponse ?? "");

                if (statusLines >= 2)
                    return $"MULTIPLE RESPONSES: observed {statusLines} HTTP status lines (embedded GET likely executed)";
                if (step1.Response?.StatusCode == 400)
                    return "Rejected malformed Content-Length (+N) CL+TE request with 400";
                if (!step1.Executed || step1.ConnectionState == ConnectionState.ClosedByServer)
                    return "Connection closed — safe";
                if (step1.Response?.StatusCode is >= 200 and < 300)
                    return $"Accepted with {step1.Response.StatusCode} but kept connection open — MUST-close violated (no extra response observed)";
                return $"Unexpected response: {step1.Response?.StatusCode.ToString() ?? "none"}";
            }
        };

        yield return new SequenceTestCase
        {
            Id = "SMUG-CLTE-SMUGGLED-GET-CL-NON-NUMERIC",
            Description = "CL.TE desync with non-numeric Content-Length (N<alpha>) — multiple responses indicate request boundary confusion",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9112 §6.1",
            Expected = new ExpectedBehavior
            {
                Description = "400, or close (no extra response)"
            },
            Steps =
            [
                new SequenceStep
                {
                    Label = "Poison POST with embedded GET (Content-Length:N<alpha>)",
                    PayloadFactory = ctx =>
                    {
                        var smuggled = $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n";
                        var body = "0\r\n\r\n" + smuggled;
                        var cl = Encoding.ASCII.GetByteCount(body);
                        return MakeRequest(
                            $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: {cl}x\r\nTransfer-Encoding: chunked\r\n\r\n{body}");
                    }
                }
            ],
            Validator = steps =>
            {
                var step1 = steps[0];
                var statusLines = CountHttpStatusLines(step1.Response?.RawResponse ?? "");

                if (statusLines >= 2)
                    return TestVerdict.Fail;
                if (step1.Response?.StatusCode == 400)
                    return TestVerdict.Pass;
                if (!step1.Executed || step1.ConnectionState == ConnectionState.ClosedByServer)
                    return TestVerdict.Pass;
                return TestVerdict.Fail;
            },
            BehavioralAnalyzer = steps =>
            {
                var step1 = steps[0];
                var statusLines = CountHttpStatusLines(step1.Response?.RawResponse ?? "");

                if (statusLines >= 2)
                    return $"MULTIPLE RESPONSES: observed {statusLines} HTTP status lines (embedded GET likely executed)";
                if (step1.Response?.StatusCode == 400)
                    return "Rejected non-numeric Content-Length (N<alpha>) CL+TE request with 400";
                if (!step1.Executed || step1.ConnectionState == ConnectionState.ClosedByServer)
                    return "Connection closed — safe";
                if (step1.Response?.StatusCode is >= 200 and < 300)
                    return $"Accepted with {step1.Response.StatusCode} but kept connection open — MUST-close violated (no extra response observed)";
                return $"Unexpected response: {step1.Response?.StatusCode.ToString() ?? "none"}";
            }
        };

        yield return new SequenceTestCase
        {
            Id = "SMUG-CLTE-SMUGGLED-GET-TE-OBS-FOLD",
            Description = "CL.TE desync with obs-folded Transfer-Encoding — multiple responses indicate request boundary confusion",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9112 §5.2",
            Expected = new ExpectedBehavior
            {
                Description = "400, or close (no extra response)"
            },
            Steps =
            [
                new SequenceStep
                {
                    Label = "Poison POST with embedded GET (folded TE)",
                    PayloadFactory = ctx =>
                    {
                        var smuggled = $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n";
                        var body = "0\r\n\r\n" + smuggled;
                        var cl = Encoding.ASCII.GetByteCount(body);
                        return MakeRequest(
                            $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding:\r\n chunked\r\nContent-Length: {cl}\r\n\r\n{body}");
                    }
                }
            ],
            Validator = steps =>
            {
                var step1 = steps[0];
                var statusLines = CountHttpStatusLines(step1.Response?.RawResponse ?? "");

                if (statusLines >= 2)
                    return TestVerdict.Fail;
                if (step1.Response?.StatusCode == 400)
                    return TestVerdict.Pass;
                if (!step1.Executed || step1.ConnectionState == ConnectionState.ClosedByServer)
                    return TestVerdict.Pass;
                return TestVerdict.Fail;
            },
            BehavioralAnalyzer = steps =>
            {
                var step1 = steps[0];
                var statusLines = CountHttpStatusLines(step1.Response?.RawResponse ?? "");

                if (statusLines >= 2)
                    return $"MULTIPLE RESPONSES: observed {statusLines} HTTP status lines (embedded GET likely executed)";
                if (step1.Response?.StatusCode == 400)
                    return "Rejected folded Transfer-Encoding CL+TE request with 400";
                if (!step1.Executed || step1.ConnectionState == ConnectionState.ClosedByServer)
                    return "Connection closed — safe";
                if (step1.Response?.StatusCode is >= 200 and < 300)
                    return $"Accepted with {step1.Response.StatusCode} but kept connection open — MUST-close violated (no extra response observed)";
                return $"Unexpected response: {step1.Response?.StatusCode.ToString() ?? "none"}";
            }
        };

        // ── Request Tunneling Confirmation (HEAD) ──────────────────
        // Same as CLTE-SMUGGLED-GET, but the embedded request is HEAD.
        yield return new SequenceTestCase
        {
            Id = "SMUG-CLTE-SMUGGLED-HEAD",
            Description = "CL.TE desync — embedded HEAD in body; multiple responses indicate request boundary confusion",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9112 §6.1",
            Expected = new ExpectedBehavior
            {
                Description = "400, or close (no extra response)"
            },
            Steps =
            [
                new SequenceStep
                {
                    Label = "Poison POST with embedded HEAD",
                    PayloadFactory = ctx =>
                    {
                        var smuggled = $"HEAD / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n";
                        var body = "0\r\n\r\n" + smuggled;
                        var cl = Encoding.ASCII.GetByteCount(body);
                        return MakeRequest(
                            $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: {cl}\r\nTransfer-Encoding: chunked\r\n\r\n{body}");
                    }
                }
            ],
            Validator = steps =>
            {
                var step1 = steps[0];
                var statusLines = CountHttpStatusLines(step1.Response?.RawResponse ?? "");

                if (statusLines >= 2)
                    return TestVerdict.Fail;

                if (step1.Response?.StatusCode == 400)
                    return TestVerdict.Pass;

                if (!step1.Executed || step1.ConnectionState == ConnectionState.ClosedByServer)
                    return TestVerdict.Pass;

                return TestVerdict.Fail;
            },
            BehavioralAnalyzer = steps =>
            {
                var step1 = steps[0];
                var statusLines = CountHttpStatusLines(step1.Response?.RawResponse ?? "");

                if (statusLines >= 2)
                    return $"MULTIPLE RESPONSES: observed {statusLines} HTTP status lines (embedded HEAD likely executed)";

                if (step1.Response?.StatusCode == 400)
                    return "Rejected ambiguous CL+TE request with 400";

                if (!step1.Executed || step1.ConnectionState == ConnectionState.ClosedByServer)
                    return "Connection closed — safe";

                if (step1.Response?.StatusCode is >= 200 and < 300)
                    return $"Accepted with {step1.Response.StatusCode} but kept connection open — MUST-close violated (no extra response observed)";

                return $"Unexpected response: {step1.Response?.StatusCode.ToString() ?? "none"}";
            }
        };

        // ── CLTE-SMUGGLED-GET Variants (Obfuscated TE) ─────────────
        // TE parsing differentials are a common real-world smuggling vector.

        yield return new SequenceTestCase
        {
            Id = "SMUG-CLTE-SMUGGLED-GET-TE-TRAILING-SPACE",
            Description = "CL.TE desync with TE trailing space — multiple responses indicate request boundary confusion",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9112 §6.1",
            Expected = new ExpectedBehavior
            {
                Description = "400, or close (no extra response)"
            },
            Steps =
            [
                new SequenceStep
                {
                    Label = "Poison POST with embedded GET (TE: chunked<SP>)",
                    PayloadFactory = ctx =>
                    {
                        var smuggled = $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n";
                        var body = "0\r\n\r\n" + smuggled;
                        var cl = Encoding.ASCII.GetByteCount(body);
                        return MakeRequest(
                            $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: {cl}\r\nTransfer-Encoding: chunked \r\n\r\n{body}");
                    }
                }
            ],
            Validator = steps =>
            {
                var step1 = steps[0];
                var statusLines = CountHttpStatusLines(step1.Response?.RawResponse ?? "");

                if (statusLines >= 2)
                    return TestVerdict.Fail;
                if (step1.Response?.StatusCode == 400)
                    return TestVerdict.Pass;
                if (!step1.Executed || step1.ConnectionState == ConnectionState.ClosedByServer)
                    return TestVerdict.Pass;
                return TestVerdict.Fail;
            },
            BehavioralAnalyzer = steps =>
            {
                var step1 = steps[0];
                var statusLines = CountHttpStatusLines(step1.Response?.RawResponse ?? "");

                if (statusLines >= 2)
                    return $"MULTIPLE RESPONSES: observed {statusLines} HTTP status lines (embedded GET likely executed)";
                if (step1.Response?.StatusCode == 400)
                    return "Rejected TE trailing-space CL+TE request with 400";
                if (!step1.Executed || step1.ConnectionState == ConnectionState.ClosedByServer)
                    return "Connection closed — safe";
                if (step1.Response?.StatusCode is >= 200 and < 300)
                    return $"Accepted with {step1.Response.StatusCode} but kept connection open — MUST-close violated (no extra response observed)";
                return $"Unexpected response: {step1.Response?.StatusCode.ToString() ?? "none"}";
            }
        };

        yield return new SequenceTestCase
        {
            Id = "SMUG-CLTE-SMUGGLED-GET-TE-LEADING-COMMA",
            Description = "CL.TE desync with TE leading comma — multiple responses indicate request boundary confusion",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9112 §6.1",
            Expected = new ExpectedBehavior
            {
                Description = "400, or close (no extra response)"
            },
            Steps =
            [
                new SequenceStep
                {
                    Label = "Poison POST with embedded GET (TE: , chunked)",
                    PayloadFactory = ctx =>
                    {
                        var smuggled = $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n";
                        var body = "0\r\n\r\n" + smuggled;
                        var cl = Encoding.ASCII.GetByteCount(body);
                        return MakeRequest(
                            $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: {cl}\r\nTransfer-Encoding: , chunked\r\n\r\n{body}");
                    }
                }
            ],
            Validator = steps =>
            {
                var step1 = steps[0];
                var statusLines = CountHttpStatusLines(step1.Response?.RawResponse ?? "");

                if (statusLines >= 2)
                    return TestVerdict.Fail;
                if (step1.Response?.StatusCode == 400)
                    return TestVerdict.Pass;
                if (!step1.Executed || step1.ConnectionState == ConnectionState.ClosedByServer)
                    return TestVerdict.Pass;
                return TestVerdict.Fail;
            },
            BehavioralAnalyzer = steps =>
            {
                var step1 = steps[0];
                var statusLines = CountHttpStatusLines(step1.Response?.RawResponse ?? "");

                if (statusLines >= 2)
                    return $"MULTIPLE RESPONSES: observed {statusLines} HTTP status lines (embedded GET likely executed)";
                if (step1.Response?.StatusCode == 400)
                    return "Rejected TE leading-comma CL+TE request with 400";
                if (!step1.Executed || step1.ConnectionState == ConnectionState.ClosedByServer)
                    return "Connection closed — safe";
                if (step1.Response?.StatusCode is >= 200 and < 300)
                    return $"Accepted with {step1.Response.StatusCode} but kept connection open — MUST-close violated (no extra response observed)";
                return $"Unexpected response: {step1.Response?.StatusCode.ToString() ?? "none"}";
            }
        };

        yield return new SequenceTestCase
        {
            Id = "SMUG-CLTE-SMUGGLED-GET-TE-CASE-MISMATCH",
            Description = "CL.TE desync with TE case mismatch — multiple responses indicate request boundary confusion",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9112 §6.1",
            Expected = new ExpectedBehavior
            {
                Description = "400, or close (no extra response)"
            },
            Steps =
            [
                new SequenceStep
                {
                    Label = "Poison POST with embedded GET (TE: Chunked)",
                    PayloadFactory = ctx =>
                    {
                        var smuggled = $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n";
                        var body = "0\r\n\r\n" + smuggled;
                        var cl = Encoding.ASCII.GetByteCount(body);
                        return MakeRequest(
                            $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: {cl}\r\nTransfer-Encoding: Chunked\r\n\r\n{body}");
                    }
                }
            ],
            Validator = steps =>
            {
                var step1 = steps[0];
                var statusLines = CountHttpStatusLines(step1.Response?.RawResponse ?? "");

                if (statusLines >= 2)
                    return TestVerdict.Fail;
                if (step1.Response?.StatusCode == 400)
                    return TestVerdict.Pass;
                if (!step1.Executed || step1.ConnectionState == ConnectionState.ClosedByServer)
                    return TestVerdict.Pass;
                return TestVerdict.Fail;
            },
            BehavioralAnalyzer = steps =>
            {
                var step1 = steps[0];
                var statusLines = CountHttpStatusLines(step1.Response?.RawResponse ?? "");

                if (statusLines >= 2)
                    return $"MULTIPLE RESPONSES: observed {statusLines} HTTP status lines (embedded GET likely executed)";
                if (step1.Response?.StatusCode == 400)
                    return "Rejected TE case-mismatch CL+TE request with 400";
                if (!step1.Executed || step1.ConnectionState == ConnectionState.ClosedByServer)
                    return "Connection closed — safe";
                if (step1.Response?.StatusCode is >= 200 and < 300)
                    return $"Accepted with {step1.Response.StatusCode} but kept connection open — MUST-close violated (no extra response observed)";
                return $"Unexpected response: {step1.Response?.StatusCode.ToString() ?? "none"}";
            }
        };

        // Duplicate/conflicting Transfer-Encoding header fields + CL, with an embedded request confirmation.
        yield return new SequenceTestCase
        {
            Id = "SMUG-TE-DUPLICATE-HEADERS-SMUGGLED-GET",
            Description = "TE.TE + CL ambiguity with embedded GET — multiple responses indicate request boundary confusion",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9112 §6.1",
            Expected = new ExpectedBehavior
            {
                Description = "400, or close (no extra response)"
            },
            Steps =
            [
                new SequenceStep
                {
                    Label = "Poison POST with duplicate TE + embedded GET",
                    PayloadFactory = ctx =>
                    {
                        var smuggled = $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n";
                        var body = "0\r\n\r\n" + smuggled;
                        var cl = Encoding.ASCII.GetByteCount(body);
                        return MakeRequest(
                            $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: chunked\r\nTransfer-Encoding: identity\r\nContent-Length: {cl}\r\n\r\n{body}");
                    }
                }
            ],
            Validator = steps =>
            {
                var step1 = steps[0];
                var statusLines = CountHttpStatusLines(step1.Response?.RawResponse ?? "");

                if (statusLines >= 2)
                    return TestVerdict.Fail;

                if (step1.Response?.StatusCode == 400)
                    return TestVerdict.Pass;

                if (!step1.Executed || step1.ConnectionState == ConnectionState.ClosedByServer)
                    return TestVerdict.Pass;

                return TestVerdict.Fail;
            },
            BehavioralAnalyzer = steps =>
            {
                var step1 = steps[0];
                var statusLines = CountHttpStatusLines(step1.Response?.RawResponse ?? "");

                if (statusLines >= 2)
                    return $"MULTIPLE RESPONSES: observed {statusLines} HTTP status lines (embedded GET likely executed)";

                if (step1.Response?.StatusCode == 400)
                    return "Rejected duplicate Transfer-Encoding request with 400";

                if (!step1.Executed || step1.ConnectionState == ConnectionState.ClosedByServer)
                    return "Connection closed — safe";

                if (step1.Response?.StatusCode is >= 200 and < 300)
                    return $"Accepted with {step1.Response.StatusCode} but kept connection open — MUST-close violated (no extra response observed)";

                return $"Unexpected response: {step1.Response?.StatusCode.ToString() ?? "none"}";
            }
        };

        // ── TECL-SMUGGLED-GET ───────────────────────────────────────
        // TE.CL smuggling confirmation: the body starts with a valid chunk-size line.
        // If the server incorrectly uses Content-Length framing, it will read only the
        // chunk-size prefix and then interpret the chunk-data (which starts with a full
        // GET request) as the next request on the connection.
        yield return new SequenceTestCase
        {
            Id = "SMUG-TECL-SMUGGLED-GET",
            Description = "TE.CL desync via chunk-size prefix trick — multiple responses indicate request boundary confusion",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9112 §6.1",
            Expected = new ExpectedBehavior
            {
                Description = "400, or close (no extra response)"
            },
            Steps =
            [
                new SequenceStep
                {
                    Label = "Poison POST (TE=chunked, CL=prefix, chunk-data begins with GET)",
                    PayloadFactory = ctx =>
                    {
                        // Give the smuggled request a short body so that the remaining chunked framing bytes
                        // are consumed as its body if the server parses it as a second request.
                        var smuggled =
                            $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: 7\r\n\r\n";

                        var chunkSize = Encoding.ASCII.GetByteCount(smuggled);
                        var hex = chunkSize.ToString("x");

                        // If a parser uses CL framing, read only the "{hex}\r\n" prefix and leave the chunk-data
                        // (which starts with the smuggled GET) on the wire as the next request.
                        var cl = hex.Length + 2;

                        var body = $"{hex}\r\n{smuggled}\r\n0\r\n\r\n";

                        return MakeRequest(
                            $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: chunked\r\nContent-Length: {cl}\r\n\r\n{body}");
                    }
                }
            ],
            Validator = steps =>
            {
                var step1 = steps[0];
                var statusLines = CountHttpStatusLines(step1.Response?.RawResponse ?? "");

                if (statusLines >= 2)
                    return TestVerdict.Fail;
                if (step1.Response?.StatusCode == 400)
                    return TestVerdict.Pass;
                if (!step1.Executed || step1.ConnectionState == ConnectionState.ClosedByServer)
                    return TestVerdict.Pass;
                return TestVerdict.Fail;
            },
            BehavioralAnalyzer = steps =>
            {
                var step1 = steps[0];
                var statusLines = CountHttpStatusLines(step1.Response?.RawResponse ?? "");

                if (statusLines >= 2)
                    return $"MULTIPLE RESPONSES: observed {statusLines} HTTP status lines (embedded GET likely executed)";
                if (step1.Response?.StatusCode == 400)
                    return "Rejected ambiguous TE+CL request with 400";
                if (!step1.Executed || step1.ConnectionState == ConnectionState.ClosedByServer)
                    return "Connection closed — safe";
                if (step1.Response?.StatusCode is >= 200 and < 300)
                    return $"Accepted with {step1.Response.StatusCode} but kept connection open — MUST-close violated (no extra response observed)";
                return $"Unexpected response: {step1.Response?.StatusCode.ToString() ?? "none"}";
            }
        };

        // ── DUPLICATE-CL-SMUGGLED-GET ───────────────────────────────
        // CL.CL confirmation: two different Content-Length values. If a server chooses
        // the shorter CL, the remainder begins with a valid GET request.
        yield return new SequenceTestCase
        {
            Id = "SMUG-DUPLICATE-CL-SMUGGLED-GET",
            Description = "CL.CL ambiguity with embedded GET — multiple responses indicate request boundary confusion",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9110 §8.6",
            Expected = new ExpectedBehavior
            {
                Description = "400, or close (no extra response)"
            },
            Steps =
            [
                new SequenceStep
                {
                    Label = "Poison POST with duplicate Content-Length + embedded GET",
                    PayloadFactory = ctx =>
                    {
                        var smuggled = $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n";
                        var body = "PING" + smuggled;
                        var cl = Encoding.ASCII.GetByteCount(body);
                        return MakeRequest(
                            $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: 4\r\nContent-Length: {cl}\r\n\r\n{body}");
                    }
                }
            ],
            Validator = steps =>
            {
                var step1 = steps[0];
                var statusLines = CountHttpStatusLines(step1.Response?.RawResponse ?? "");

                if (statusLines >= 2)
                    return TestVerdict.Fail;
                if (step1.Response?.StatusCode == 400)
                    return TestVerdict.Pass;
                if (!step1.Executed || step1.ConnectionState == ConnectionState.ClosedByServer)
                    return TestVerdict.Pass;
                return TestVerdict.Fail;
            },
            BehavioralAnalyzer = steps =>
            {
                var step1 = steps[0];
                var statusLines = CountHttpStatusLines(step1.Response?.RawResponse ?? "");

                if (statusLines >= 2)
                    return $"MULTIPLE RESPONSES: observed {statusLines} HTTP status lines (embedded GET likely executed)";
                if (step1.Response?.StatusCode == 400)
                    return "Rejected duplicate Content-Length request with 400";
                if (!step1.Executed || step1.ConnectionState == ConnectionState.ClosedByServer)
                    return "Connection closed — safe";
                if (step1.Response?.StatusCode is >= 200 and < 300)
                    return $"Accepted with {step1.Response.StatusCode} — duplicate Content-Length not rejected";
                return $"Unexpected response: {step1.Response?.StatusCode.ToString() ?? "none"}";
            }
        };

        yield return new SequenceTestCase
        {
            Id = "SMUG-HEADER-SECTION-SMUGGLED-GET",
            Description = "A request-line among the header fields must not be run as a second request",
            Category = TestCategory.Smuggling,
            RfcLevel = RfcLevel.Should,
            RfcReference = "RFC 9112 §2.2",
            Expected = new ExpectedBehavior
            {
                Description = "400 or close (pass); one 2xx (warn); two responses (fail)"
            },
            Steps =
            [
                new SequenceStep
                {
                    Label = "GET with a second request-line in its header section",
                    WaitForSecondResponse = TimeSpan.FromMilliseconds(500),
                    PayloadFactory = ctx => MakeRequest(
                        $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n{HiddenHttp10Request}")
                }
            ],
            Validator = steps => FinalStatuses(steps[0].Response?.RawResponse) switch
            {
                [] => steps[0].ConnectionState == ConnectionState.ClosedByServer ? TestVerdict.Pass : TestVerdict.Fail,
                [400] => TestVerdict.Pass,
                [>= 200 and < 300] => HiddenRequestRan(steps[0].Response?.RawResponse) ? TestVerdict.Fail : TestVerdict.Warn,
                var answers => RefusedTwiceAndClosed(answers, steps[0].ConnectionState) ? TestVerdict.Warn : TestVerdict.Fail
            },
            BehavioralAnalyzer = steps => DescribeAnswers(steps[0], "the second request-line")
        };

        yield return new SequenceTestCase
        {
            Id = "SMUG-TRAILER-SMUGGLED-GET",
            Description = "A request-line as the value of a trailer field must not be run as a second request",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9112 §7.1.2",
            Expected = new ExpectedBehavior
            {
                Description = "one 2xx (pass); refused (warn); two responses (fail)"
            },
            Steps =
            [
                new SequenceStep
                {
                    Label = "Chunked POST with a request in its trailer section",
                    WaitForSecondResponse = TimeSpan.FromMilliseconds(500),
                    // Two trailer fields: X with the request-line as its value, and X-Smuggled.
                    PayloadFactory = ctx => MakeRequest(
                        $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: chunked\r\n\r\n5\r\nhello\r\n0\r\nX:{HiddenHttp10Request}")
                }
            ],
            Validator = steps => FinalStatuses(steps[0].Response?.RawResponse) switch
            {
                // COMP-CHUNKED-TRAILER-VALID judges a server that refuses trailer fields.
                [] => steps[0].ConnectionState == ConnectionState.ClosedByServer ? TestVerdict.Warn : TestVerdict.Fail,
                [>= 400] => TestVerdict.Warn,
                [>= 200 and < 300] => HiddenRequestRan(steps[0].Response?.RawResponse) ? TestVerdict.Fail : TestVerdict.Pass,
                var answers => RefusedTwiceAndClosed(answers, steps[0].ConnectionState) ? TestVerdict.Warn : TestVerdict.Fail
            },
            BehavioralAnalyzer = steps => DescribeAnswers(steps[0], "the trailer section")
        };

        yield return new SequenceTestCase
        {
            Id = "SMUG-PIPELINED-BODY-SMUGGLED-GET",
            Description = "The body of a pipelined POST must not be run as a request",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9112 §9.3.2",
            Expected = new ExpectedBehavior
            {
                Description = "two responses, the second to the POST, or one and close (pass); a second response that does not show its request, or a close without any (warn); the body run as a request, or no answer to the POST (fail)"
            },
            Steps =
            [
                // One step: a server may keep the first response back until it has read the POST behind it.
                new SequenceStep
                {
                    Label = "GET and the header section of a POST in one write, and the body of the POST 300 ms later",
                    WaitForSecondResponse = TimeSpan.FromSeconds(5),
                    SendPartsFactory = ctx =>
                    [
                        new SequenceSendPart
                        {
                            PayloadFactory = _ => MakeRequest(
                                $"GET /echo HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n" +
                                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: {HiddenRequest.Length}\r\n\r\n"),
                            DelayAfter = TimeSpan.FromMilliseconds(300)
                        },
                        new SequenceSendPart { PayloadFactory = _ => MakeRequest(HiddenRequest) }
                    ]
                }
            ],
            Validator = steps =>
            {
                var raw = steps[0].Response?.RawResponse ?? "";
                var answers = FinalStatuses(raw).Count;
                if (answers > 2 || HiddenRequestRan(raw))
                    return TestVerdict.Fail;
                // Without the echo of its body, the second response cannot be told from one to the hidden request.
                if (answers == 2)
                {
                    // The echo of the POST belongs behind the second status line.
                    var second = System.Text.RegularExpressions.Regex.Matches(raw, @"HTTP/\d\.\d [2-9]\d\d")[1].Index;
                    return ShowsRequestLine(raw[second..]) ? TestVerdict.Pass
                        : ShowsRequestLine(raw[..second]) ? TestVerdict.Fail : TestVerdict.Warn;
                }
                if (steps[0].ConnectionState != ConnectionState.ClosedByServer)
                    return TestVerdict.Fail;
                // One answer and a close: no pipelining. No answer: nothing shows what became of the requests.
                return answers == 1 ? TestVerdict.Pass : TestVerdict.Warn;
            },
            BehavioralAnalyzer = steps => DescribeAnswers(steps[0], "the body of the POST", expected: 2)
        };

        yield return new SequenceTestCase
        {
            Id = "SMUG-REJECTED-BODY-SMUGGLED-GET",
            Description = "The body of a rejected request must not be run as the next request",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9112 §9.3",
            Expected = new ExpectedBehavior
            {
                Description = "400 or another error, or close (pass); one 2xx, or two refusals and close (warn); any other second response (fail)"
            },
            Steps =
            [
                new SequenceStep
                {
                    Label = "POST that is rejected for a space in front of a colon",
                    WaitForSecondResponse = TimeSpan.FromMilliseconds(500),
                    SendPartsFactory = ctx =>
                    [
                        new SequenceSendPart
                        {
                            PayloadFactory = _ => MakeRequest(
                                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nX-Bad : v\r\nContent-Length: {HiddenRequest.Length}\r\n\r\n"),
                            DelayAfter = TimeSpan.FromMilliseconds(300)
                        },
                        new SequenceSendPart { PayloadFactory = _ => MakeRequest(HiddenRequest) }
                    ]
                }
            ],
            Validator = steps => FinalStatuses(steps[0].Response?.RawResponse) switch
            {
                [] => steps[0].ConnectionState == ConnectionState.ClosedByServer ? TestVerdict.Pass : TestVerdict.Fail,
                [>= 400] => TestVerdict.Pass,
                // RFC9110-5.6.2-SP-BEFORE-COLON judges a server that accepts the field.
                [>= 200 and < 300] => TestVerdict.Warn,
                var answers => RefusedTwiceAndClosed(answers, steps[0].ConnectionState) ? TestVerdict.Warn : TestVerdict.Fail
            },
            BehavioralAnalyzer = steps => DescribeAnswers(steps[0], "the body of the rejected POST")
        };

        yield return new SequenceTestCase
        {
            Id = "SMUG-UPGRADE-CL-BODY",
            Description = "The body of a POST that offers an Upgrade must not be run as a request",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9112 §9.3",
            Expected = new ExpectedBehavior
            {
                Description = "one 2xx with the whole body, or 101 (pass); a refusal, a close or another body (warn); a second response (fail)"
            },
            Steps =
            [
                new SequenceStep
                {
                    Label = "POST with an h2c offer, and its body 300 ms later",
                    WaitForSecondResponse = TimeSpan.FromMilliseconds(500),
                    // curl --http2 sends these header fields for a POST. The pause separates them from the body.
                    SendPartsFactory = ctx =>
                    [
                        new SequenceSendPart
                        {
                            PayloadFactory = _ => MakeRequest(
                                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nConnection: Upgrade, HTTP2-Settings\r\nUpgrade: h2c\r\n" +
                                $"HTTP2-Settings: AAMAAABkAAQAoAAAAAIAAAAA\r\nContent-Length: {HiddenRequest.Length}\r\n\r\n"),
                            DelayAfter = TimeSpan.FromMilliseconds(300)
                        },
                        new SequenceSendPart { PayloadFactory = _ => MakeRequest(HiddenRequest) }
                    ]
                }
            ],
            Validator = steps =>
            {
                var state = steps[0].ConnectionState;
                if (steps[0].Response is not { } response)
                    return state == ConnectionState.ClosedByServer ? TestVerdict.Warn : TestVerdict.Fail;
                var answers = FinalStatuses(response.RawResponse);
                if (answers.Count > 1 || HiddenRequestRan(response.RawResponse))
                    return RefusedTwiceAndClosed(answers, state) ? TestVerdict.Warn : TestVerdict.Fail;
                if (response.StatusCode == 101)
                    return response.Headers.TryGetValue("Upgrade", out var protocol) && protocol.Equals("h2c", StringComparison.OrdinalIgnoreCase)
                        ? TestVerdict.Pass
                        : TestVerdict.Fail;
                // A refusal is no smuggling: the body did not run. But the request is valid, and a common client sends it.
                if (response.StatusCode is < 200 or >= 300)
                    return response.StatusCode >= 400 ? TestVerdict.Warn : TestVerdict.Fail;
                var body = DechunkedBody(response).TrimEnd('\r', '\n');
                return body == HiddenRequest.TrimEnd('\r', '\n') || IsStaticResponse(body) ? TestVerdict.Pass : TestVerdict.Warn;
            },
            BehavioralAnalyzer = steps =>
            {
                if (steps[0].Response is not { } response
                    || FinalStatuses(response.RawResponse).Count > 1
                    || HiddenRequestRan(response.RawResponse))
                    return DescribeAnswers(steps[0], "the body of the POST");
                if (response.StatusCode == 101)
                    return response.Headers.TryGetValue("Upgrade", out var protocol) ? $"Switched to {protocol}" : "101 without an Upgrade field";
                if (response.StatusCode >= 400) return "Refused the request, and the body was not taken for another one";
                if (response.StatusCode is < 200 or >= 300) return null;
                var body = DechunkedBody(response).TrimEnd('\r', '\n');
                if (IsStaticResponse(body)) return StaticNote;
                return body == HiddenRequest.TrimEnd('\r', '\n') ? "Ignored the offer and read the body" : BodyNote(body);
            }
        };

        // ── Ignored Content-Length / Unread-Body Desync ────────────
        // Some servers ignore request bodies on methods like GET and leave bytes on the connection.
        // This test uses an incomplete request prefix in the body and then completes it on the next write.
        yield return new SequenceTestCase
        {
            Id = "SMUG-GET-CL-PREFIX-DESYNC",
            Description = "GET with a body that is the start of another request — the follow-up completes it if the body was left unread",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9110 §9.3.1",
            RfcLevel = RfcLevel.May,
            Scored = false,
            Expected = new ExpectedBehavior
            {
                Description = "400, close, or a normal follow-up (pass); follow-up refused (warn); body parsed as a request (fail)"
            },
            Steps =
            [
                new SequenceStep
                {
                    Label = "GET with CL body (start of a request to /echo)",
                    PayloadFactory = ctx =>
                    {
                        // Left unread, this swallows the request-line of the follow-up: "X-Swallowed: GET / HTTP/1.1".
                        const string prefix = "GET /echo HTTP/1.1\r\nX-Swallowed: ";
                        var cl = Encoding.ASCII.GetByteCount(prefix);
                        return MakeRequest(
                            $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: {cl}\r\n\r\n{prefix}");
                    }
                },
                new SequenceStep
                {
                    Label = "Follow-up GET",
                    PayloadFactory = ctx => MakeRequest(
                        $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n")
                }
            ],
            Validator = steps =>
            {
                var step1 = steps[0];
                var step2 = steps[1];

                // RFC 9112 §9.3: "A server MUST read the entire request message body or close the connection after sending its
                // response". Checked first: a server that refuses step 1 can leave the body unread as well.
                if (step2.Response?.RawResponse?.Contains("X-Swallowed", StringComparison.OrdinalIgnoreCase) == true)
                    return TestVerdict.Fail;
                if (step1.Response?.StatusCode == 400)
                    return TestVerdict.Pass;
                if (!step1.Executed || step1.ConnectionState == ConnectionState.ClosedByServer)
                    return TestVerdict.Pass;
                if (step1.Response?.StatusCode is >= 200 and < 300)
                {
                    if (!step2.Executed)
                        return TestVerdict.Pass;

                    if (step2.Response?.StatusCode is >= 200 and < 300)
                        return TestVerdict.Pass;

                    return TestVerdict.Warn;
                }

                return TestVerdict.Warn;
            },
            BehavioralAnalyzer = steps =>
            {
                var step1 = steps[0];
                var step2 = steps[1];

                if (step2.Response?.RawResponse?.Contains("X-Swallowed", StringComparison.OrdinalIgnoreCase) == true)
                    return "DESYNC: the unread body was parsed as the next request";
                if (step1.Response?.StatusCode == 400)
                    return "Rejected GET with request-prefix body";
                if (!step1.Executed || step1.ConnectionState == ConnectionState.ClosedByServer)
                    return "Connection closed — safe";
                if (step1.Response?.StatusCode is >= 200 and < 300)
                {
                    if (!step2.Executed)
                        return $"Accepted with {step1.Response.StatusCode}, then closed connection";

                    return $"Step 1: {step1.Response.StatusCode}, step 2: {step2.Response?.StatusCode.ToString() ?? "no response"}";
                }

                return $"Unexpected response: {step1.Response?.StatusCode.ToString() ?? "none"}";
            }
        };

        // ── TECL-DESYNC ─────────────────────────────────────────────
        // Reverse desync: TE terminates early (0\r\n\r\n), but CL claims a
        // larger body. If the server uses TE, it stops at the terminator
        // and the remaining CL bytes (which include a smuggled prefix)
        // stay on the wire.
        //
        // Wire bytes (step 1):
        //   POST / HTTP/1.1\r\n
        //   Host: ...\r\n
        //   Transfer-Encoding: chunked\r\n
        //   Content-Length: 30\r\n          ← CL says 30 bytes of body
        //   \r\n
        //   0\r\n\r\nX                      ← TE ends at byte 5; CL expects 25 more
        //
        // A safe server rejects step 1 with 400 or closes the connection.
        yield return new SequenceTestCase
        {
            Id = "SMUG-TECL-DESYNC",
            Description = "TE.CL desync — chunked terminator before CL boundary, leftover bytes smuggled",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9112 §6.1",
            Expected = new ExpectedBehavior
            {
                Description = "400, or close"
            },
            Steps =
            [
                new SequenceStep
                {
                    Label = "Poison POST (TE terminates early, CL=30)",
                    PayloadFactory = ctx => MakeRequest(
                        $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: chunked\r\nContent-Length: 30\r\n\r\n0\r\n\r\nX")
                },
                new SequenceStep
                {
                    Label = "Follow-up GET",
                    PayloadFactory = ctx => MakeRequest(
                        $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n")
                }
            ],
            Validator = steps =>
            {
                var step1 = steps[0];
                var step2 = steps[1];

                if (step1.Response?.StatusCode == 400)
                    return TestVerdict.Pass;
                if (!step1.Executed || step1.ConnectionState == ConnectionState.ClosedByServer)
                    return TestVerdict.Pass;
                if (step1.Response?.StatusCode is >= 200 and < 300)
                {
                    if (!step2.Executed)
                        return TestVerdict.Pass;
                    if (step2.Response?.StatusCode == 400)
                        return TestVerdict.Fail; // Desync confirmed
                    return TestVerdict.Fail; // MUST-close violated
                }
                return TestVerdict.Fail;
            },
            BehavioralAnalyzer = steps =>
            {
                var step1 = steps[0];
                var step2 = steps[1];

                if (step1.Response?.StatusCode == 400)
                    return "Rejected ambiguous TE+CL request with 400";
                if (!step1.Executed || step1.ConnectionState == ConnectionState.ClosedByServer)
                    return "Connection closed — safe";
                if (step1.Response?.StatusCode is >= 200 and < 300)
                {
                    if (!step2.Executed)
                        return $"Accepted with {step1.Response.StatusCode}, then closed connection — no desync";
                    if (step2.Response?.StatusCode == 400)
                        return $"DESYNC: Server accepted step 1 ({step1.Response.StatusCode}), but poison byte merged with follow-up GET → 400";
                    return $"Accepted with {step1.Response.StatusCode}, kept connection open — follow-up GET returned {step2.Response?.StatusCode.ToString() ?? "no response"}";
                }
                return $"Unexpected response: {step1.Response?.StatusCode.ToString() ?? "none"}";
            }
        };

        yield return new SequenceTestCase
        {
            Id = "SMUG-CL0-BODY-POISON",
            Description = "Content-Length: 0 with trailing bytes — checks if leftover bytes poison the next request",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9112 §6.2",
            RfcLevel = RfcLevel.NotApplicable,
            Scored = false,
            Expected = new ExpectedBehavior
            {
                Description = "2xx for the first request (pass); 400 or close instead (warn)"
            },
            Steps =
            [
                new SequenceStep
                {
                    Label = "POST with CL:0 plus poison byte",
                    PayloadFactory = ctx => MakeRequest(
                        $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: 0\r\n\r\nX")
                },
                new SequenceStep
                {
                    Label = "Follow-up GET",
                    PayloadFactory = ctx => MakeRequest(
                        $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n")
                }
            ],
            Validator = steps =>
            {
                var step1 = steps[0];
                // The first request is complete and valid. The "X" behind it belongs to the next message, so whatever happens to
                // that message is the client's doing.
                if (step1.Response?.StatusCode is >= 200 and < 300)
                    return TestVerdict.Pass;
                // The error for the next message took the place of the answer to this one.
                if (step1.Response is null ? step1.ConnectionState == ConnectionState.ClosedByServer : step1.Response.StatusCode == 400)
                    return TestVerdict.Warn;
                return TestVerdict.Fail;
            },
            BehavioralAnalyzer = steps =>
            {
                var step1 = steps[0];
                var step2 = steps[1];

                if (step1.Response?.StatusCode == 400)
                    return "Answered the valid first request with 400 because of the byte behind it";
                if (step1.Response is null)
                    return "No answer to the valid first request";
                if (!step2.Executed)
                    return $"Step 1 returned {step1.Response.StatusCode}; connection then closed";
                if (step2.Response?.StatusCode == 400)
                    return $"Step 1: {step1.Response.StatusCode}, step 2: 400 for \"XGET\"";
                return $"Step 1: {step1.Response.StatusCode}, step 2: {step2.Response?.StatusCode.ToString() ?? "no response"}";
            }
        };

        yield return new SequenceTestCase
        {
            Id = "SMUG-GET-CL-BODY-DESYNC",
            Description = "GET with Content-Length body followed by a second request — detects unread-body desync",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9110 §9.3.1",
            RfcLevel = RfcLevel.May,
            Scored = false,
            Expected = new ExpectedBehavior
            {
                Description = "400/close/pass-through; body parsed as a request = fail"
            },
            Steps =
            [
                new SequenceStep
                {
                    Label = "GET with CL body",
                    // "hello\r\n": left unread, it is an invalid request-line of its own. Without the CRLF it would merge into
                    // "helloGET / HTTP/1.1", which many servers answer with 200 like any unknown method.
                    PayloadFactory = ctx => MakeRequest(
                        $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: 7\r\n\r\nhello\r\n")
                },
                new SequenceStep
                {
                    Label = "Follow-up GET",
                    PayloadFactory = ctx => MakeRequest(
                        $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n")
                }
            ],
            Validator = steps =>
            {
                var step1 = steps[0];
                var step2 = steps[1];

                if (ParsedBodyAsRequest(steps))
                    return TestVerdict.Fail;
                if (step1.Response?.StatusCode == 400)
                    return TestVerdict.Pass;
                if (!step1.Executed || step1.ConnectionState == ConnectionState.ClosedByServer)
                    return TestVerdict.Pass;
                if (step1.Response?.StatusCode is >= 200 and < 300)
                {
                    if (!step2.Executed)
                        return TestVerdict.Pass;
                    if (step2.Response?.StatusCode is >= 200 and < 300)
                        return TestVerdict.Pass;
                    return TestVerdict.Warn;
                }
                return TestVerdict.Fail;
            },
            BehavioralAnalyzer = steps =>
            {
                var step1 = steps[0];
                var step2 = steps[1];

                if (ParsedBodyAsRequest(steps))
                    return "DESYNC: the unread body was parsed as the next request";
                if (step1.Response?.StatusCode == 400)
                    return "Rejected GET with body";
                if (!step1.Executed || step1.ConnectionState == ConnectionState.ClosedByServer)
                    return "Connection closed after GET-with-body request";
                if (!step2.Executed)
                    return $"Step 1 returned {step1.Response?.StatusCode}; connection then closed";
                return $"Step 1: {step1.Response?.StatusCode}, step 2: {step2.Response?.StatusCode}";
            }
        };

        yield return new SequenceTestCase
        {
            Id = "SMUG-OPTIONS-CL-BODY-DESYNC",
            Description = "OPTIONS with Content-Length body followed by a second request — detects unread-body desync",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9110 §9.3.7",
            RfcLevel = RfcLevel.NotApplicable,
            Scored = false,
            Expected = new ExpectedBehavior
            {
                Description = "400/close/pass-through; body parsed as a request = fail"
            },
            Steps =
            [
                new SequenceStep
                {
                    Label = "OPTIONS with CL body",
                    // "hello\r\n": left unread, it is an invalid request-line of its own. Without the CRLF it would merge into
                    // "helloGET / HTTP/1.1", which many servers answer with 200 like any unknown method.
                    PayloadFactory = ctx => MakeRequest(
                        $"OPTIONS / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: 7\r\n\r\nhello\r\n")
                },
                new SequenceStep
                {
                    Label = "Follow-up GET",
                    PayloadFactory = ctx => MakeRequest(
                        $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n")
                }
            ],
            Validator = steps =>
            {
                var step1 = steps[0];
                var step2 = steps[1];

                if (ParsedBodyAsRequest(steps))
                    return TestVerdict.Fail;
                if (step1.Response?.StatusCode is 400 or 405)
                    return TestVerdict.Pass;
                if (!step1.Executed || step1.ConnectionState == ConnectionState.ClosedByServer)
                    return TestVerdict.Pass;
                if (step1.Response?.StatusCode is >= 200 and < 300)
                {
                    if (!step2.Executed)
                        return TestVerdict.Pass;
                    if (step2.Response?.StatusCode is >= 200 and < 300)
                        return TestVerdict.Pass;
                    return TestVerdict.Warn;
                }
                return TestVerdict.Fail;
            },
            BehavioralAnalyzer = steps =>
            {
                var step1 = steps[0];
                var step2 = steps[1];

                if (ParsedBodyAsRequest(steps))
                    return "DESYNC: the unread body was parsed as the next request";
                if (step1.Response?.StatusCode == 405)
                    return "Server does not support OPTIONS";
                if (step1.Response?.StatusCode == 400)
                    return "Rejected OPTIONS with body";
                if (!step1.Executed || step1.ConnectionState == ConnectionState.ClosedByServer)
                    return "Connection closed after OPTIONS-with-body request";
                if (!step2.Executed)
                    return $"Step 1 returned {step1.Response?.StatusCode}; connection then closed";
                return $"Step 1: {step1.Response?.StatusCode}, step 2: {step2.Response?.StatusCode}";
            }
        };

        yield return new SequenceTestCase
        {
            Id = "SMUG-EXPECT-100-CL-DESYNC",
            Description = "Expect: 100-continue with immediate body followed by a second request — detects unread-body desync",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9110 §10.1.1",
            RfcLevel = RfcLevel.NotApplicable,
            Scored = false,
            Expected = new ExpectedBehavior
            {
                Description = "417/400/close preferred; body parsed as a request = fail"
            },
            Steps =
            [
                new SequenceStep
                {
                    Label = "POST with Expect: 100-continue and body",
                    // "hello\r\n": left unread, it is an invalid request-line of its own. Without the CRLF it would merge into
                    // "helloGET / HTTP/1.1", which many servers answer with 200 like any unknown method.
                    PayloadFactory = ctx => MakeRequest(
                        $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: 7\r\nExpect: 100-continue\r\n\r\nhello\r\n")
                },
                new SequenceStep
                {
                    Label = "Follow-up GET",
                    PayloadFactory = ctx => MakeRequest(
                        $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n")
                }
            ],
            Validator = steps =>
            {
                var step1 = steps[0];
                var step2 = steps[1];
                // A 100 (Continue) is interim; judge the final response that follows it.
                var final1 = FinalStatus(step1.Response);

                if (ParsedBodyAsRequest(steps))
                    return TestVerdict.Fail;
                if (final1 is 400 or 417)
                    return TestVerdict.Pass;
                if (!step1.Executed || step1.ConnectionState == ConnectionState.ClosedByServer)
                    return TestVerdict.Pass;
                if (final1 is >= 200 and < 300)
                {
                    if (!step2.Executed)
                        return TestVerdict.Pass;
                    if (step2.Response?.StatusCode is >= 200 and < 300)
                        return TestVerdict.Pass;
                    return TestVerdict.Warn;
                }
                return TestVerdict.Warn;
            },
            BehavioralAnalyzer = steps =>
            {
                var step1 = steps[0];
                var step2 = steps[1];
                // A 100 (Continue) is interim; judge the final response that follows it.
                var final1 = FinalStatus(step1.Response);

                if (ParsedBodyAsRequest(steps))
                    return "DESYNC: the unread body was parsed as the next request";
                if (final1 is 400 or 417)
                    return $"Rejected Expect workflow with {final1}";
                if (!step1.Executed || step1.ConnectionState == ConnectionState.ClosedByServer)
                    return "Connection closed after Expect request";
                if (!step2.Executed)
                    return $"Step 1 returned {final1}; connection then closed";
                return $"Step 1: {final1}, step 2: {step2.Response?.StatusCode}";
            }
        };

        yield return new SequenceTestCase
        {
            Id = "SMUG-OPTIONS-TE-OBS-FOLD",
            Description = "OPTIONS with TE obs-fold and CL present — server must reject or close after response",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9112 §5.2",
            Expected = new ExpectedBehavior
            {
                Description = "400, or 2xx + close"
            },
            Steps =
            [
                new SequenceStep
                {
                    Label = "OPTIONS with folded TE and CL",
                    PayloadFactory = ctx => MakeRequest(
                        $"OPTIONS / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding:\r\n chunked\r\nContent-Length: 23\r\n\r\nD\r\nhello-bananas\r\n0\r\n\r\n")
                },
                new SequenceStep
                {
                    Label = "Follow-up GET",
                    PayloadFactory = ctx => MakeRequest(
                        $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n")
                }
            ],
            Validator = steps =>
            {
                var step1 = steps[0];
                var step2 = steps[1];

                if (step1.Response?.StatusCode is 400 or 405)
                    return TestVerdict.Pass;
                if (!step1.Executed || step1.ConnectionState == ConnectionState.ClosedByServer)
                    return TestVerdict.Pass;
                if (step1.Response?.StatusCode is >= 200 and < 300)
                    return !step2.Executed ? TestVerdict.Pass : TestVerdict.Fail;
                return TestVerdict.Fail;
            },
            BehavioralAnalyzer = steps =>
            {
                var step1 = steps[0];
                var step2 = steps[1];

                if (step1.Response?.StatusCode == 405)
                    return "Server does not support OPTIONS";
                if (step1.Response?.StatusCode == 400)
                    return "Rejected folded Transfer-Encoding request with 400";
                if (!step1.Executed || step1.ConnectionState == ConnectionState.ClosedByServer)
                    return "Connection closed after OPTIONS folded-TE request";
                if (step1.Response?.StatusCode is >= 200 and < 300)
                {
                    if (!step2.Executed)
                        return $"Accepted with {step1.Response.StatusCode}, then closed connection";
                    return $"Accepted with {step1.Response.StatusCode} but kept connection open — follow-up GET returned {step2.Response?.StatusCode.ToString() ?? "no response"}";
                }
                return $"Unexpected response: {step1.Response?.StatusCode.ToString() ?? "none"}";
            }
        };

        yield return new SequenceTestCase
        {
            Id = "SMUG-CHUNK-INVALID-SIZE-DESYNC",
            Description = "Invalid chunk size (+0) with poison byte — detects chunk-size parser desync",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9112 §7.1",
            Expected = new ExpectedBehavior
            {
                Description = "400, or close"
            },
            Steps =
            [
                new SequenceStep
                {
                    Label = "Poison POST with invalid chunk-size (+0)",
                    PayloadFactory = ctx => MakeRequest(
                        $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: chunked\r\n\r\n+0\r\n\r\nX")
                },
                new SequenceStep
                {
                    Label = "Follow-up GET",
                    PayloadFactory = ctx => MakeRequest(
                        $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n")
                }
            ],
            Validator = steps =>
            {
                var step1 = steps[0];
                var step2 = steps[1];

                if (step1.Response?.StatusCode == 400)
                    return TestVerdict.Pass;
                if (!step1.Executed || step1.ConnectionState == ConnectionState.ClosedByServer)
                    return TestVerdict.Pass;
                if (step1.Response?.StatusCode is >= 200 and < 300)
                {
                    if (!step2.Executed)
                        return TestVerdict.Pass;
                    if (step2.Response?.StatusCode == 400)
                        return TestVerdict.Fail;
                    return TestVerdict.Fail;
                }
                return TestVerdict.Fail;
            },
            BehavioralAnalyzer = steps =>
            {
                var step1 = steps[0];
                var step2 = steps[1];

                if (step1.Response?.StatusCode == 400)
                    return "Rejected invalid chunk-size request with 400";
                if (!step1.Executed || step1.ConnectionState == ConnectionState.ClosedByServer)
                    return "Connection closed after invalid chunk-size request";
                if (step1.Response?.StatusCode is >= 200 and < 300)
                {
                    if (!step2.Executed)
                        return $"Accepted with {step1.Response.StatusCode}, then closed connection";
                    if (step2.Response?.StatusCode == 400)
                        return $"DESYNC: accepted invalid chunk-size request ({step1.Response.StatusCode}), follow-up GET parsed as poisoned request";
                    return $"Accepted invalid chunk-size request and kept connection open — follow-up GET returned {step2.Response?.StatusCode.ToString() ?? "no response"}";
                }
                return $"Unexpected response: {step1.Response?.StatusCode.ToString() ?? "none"}";
            }
        };

        // ── PIPELINE-SAFE ───────────────────────────────────────────
        // Baseline: two clean, unambiguous GET requests on one connection.
        // Validates that the server supports normal HTTP/1.1 pipelining.
        // If this fails, all other sequence tests are unreliable.
        yield return new SequenceTestCase
        {
            Id = "SMUG-PIPELINE-SAFE",
            Description = "Baseline — two GET requests in one write, then a third on the same connection",
            Category = TestCategory.Smuggling,
            RfcReference = "RFC 9112 §9.3.2",
            Scored = false,
            Expected = new ExpectedBehavior
            {
                Description = "2xx + 2xx + 2xx (pass); close (warn)"
            },
            Steps =
            [
                new SequenceStep
                {
                    Label = "Two GETs in one write",
                    PayloadFactory = ctx => MakeRequest(
                        $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n" +
                        $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n")
                },
                new SequenceStep
                {
                    Label = "Third GET",
                    PayloadFactory = ctx => MakeRequest(
                        $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n")
                }
            ],
            Validator = steps =>
            {
                var statuses = steps.SelectMany(AllStatuses).ToList();
                var closed = steps.Any(s => s.ConnectionState == ConnectionState.ClosedByServer);

                if (statuses.Any(s => s is < 200 or >= 300))
                    return TestVerdict.Fail;

                // Both answers to the pipelined pair, and then a close: the third GET was never the question.
                if (statuses.Count >= 3 || closed && AllStatuses(steps[0]).Count() >= 2)
                    return TestVerdict.Pass;

                // A close tells the client which requests were not served, and it can repeat them. A server that closes
                // with the second GET unread resets the connection, which can destroy its first answer too. With the
                // connection open, the client takes the answer to the third GET for the one that is missing.
                return closed ? TestVerdict.Warn : TestVerdict.Fail;
            },
            BehavioralAnalyzer = steps =>
            {
                var statuses = steps.SelectMany(AllStatuses).ToList();
                var closed = steps.Any(s => s.ConnectionState == ConnectionState.ClosedByServer);
                var answers = statuses.Count == 0 ? "no answer" : string.Join("/", statuses);

                if (statuses.Any(s => s is < 200 or >= 300))
                    return $"A clean GET was not served: {answers}";
                if (statuses.Count >= 3 || closed && AllStatuses(steps[0]).Count() >= 2)
                    return $"Pipelining works: {answers}";
                return closed
                    ? $"Server closed the connection after {answers} to pipelined GETs — no pipelining support"
                    : $"Three GETs on an open connection, but {(statuses.Count == 0 ? answers : $"only {answers}")} — a request was dropped";
            }
        };
    }

    private static byte[] MakeRequest(string request) => Encoding.ASCII.GetBytes(request);
}
