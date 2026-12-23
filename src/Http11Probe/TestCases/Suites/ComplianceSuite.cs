using System.Text;
using Http11Probe.Client;
using Http11Probe.Response;

namespace Http11Probe.TestCases.Suites;

public static class ComplianceSuite
{
    private const string AbsoluteFormMarker = "absform-6b2c";

    // printf hello | gzip -9n
    private static readonly byte[] GzippedHello =
    [
        0x1f, 0x8b, 0x08, 0x00, 0x00, 0x00, 0x00, 0x00, 0x02, 0x03, 0xcb, 0x48, 0xcd, 0xc9, 0xc9, 0x07, 0x00,
        0x86, 0xa6, 0x10, 0x36, 0x05, 0x00, 0x00, 0x00
    ];

    // Octets above 0x7f do not survive the way through the echo as text, but the first one of a gzip file does.
    private static bool IsGzipped(string body) => body.StartsWith((char)GzippedHello[0]);

    public static IEnumerable<TestCase> GetTestCases()
    {
        yield return new TestCase
        {
            Id = "COMP-BASELINE",
            Description = "Valid GET request — confirms server is reachable",
            Category = TestCategory.Compliance,
            RfcLevel = RfcLevel.NotApplicable,
            PayloadFactory = ctx => MakeRequest($"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                ExpectedStatus = StatusCodeRange.Range2xx
            }
        };

        yield return new TestCase
        {
            Id = "RFC9112-2.2-BARE-LF-REQUEST-LINE",
            Description = "Bare LF in request line should be rejected, but MAY be accepted",
            Category = TestCategory.Compliance,
            RfcLevel = RfcLevel.May,
            RfcReference = "RFC 9112 §2.2",
            PayloadFactory = ctx => MakeRequest($"GET / HTTP/1.1\nHost: {ctx.HostHeader}\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "400 or close (pass), 2xx (warn)",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Pass : TestVerdict.Fail;
                    if (response.StatusCode == 400) return TestVerdict.Pass;
                    // 505 also rejects the request; RFC 9112 §3.2 asks for 400 for an invalid request-line.
                    if (response.StatusCode == 505)
                        return TestVerdict.Warn;
                    if (response.StatusCode is >= 200 and < 300) return TestVerdict.Warn;
                    return TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "RFC9112-2.2-BARE-LF-HEADER",
            Description = "Bare LF in header should be rejected, but MAY be accepted",
            Category = TestCategory.Compliance,
            RfcLevel = RfcLevel.May,
            RfcReference = "RFC 9112 §2.2",
            PayloadFactory = ctx => MakeRequest($"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\nX-Test: value\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "400 or close (pass), 2xx (warn)",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Pass : TestVerdict.Fail;
                    if (response.StatusCode == 400) return TestVerdict.Pass;
                    if (response.StatusCode is >= 200 and < 300) return TestVerdict.Warn;
                    return TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "RFC9112-5.1-OBS-FOLD",
            Description = "Obs-fold (line folding) must be rejected with 400 or replaced with SP",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9112 §5.2",
            PayloadFactory = ctx => MakeRequest($"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nX-Test: value\r\n continued\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "400 (pass), 2xx (warn)",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return TestVerdict.Fail;
                    if (response.StatusCode == 400)
                        return TestVerdict.Pass;
                    // RFC 9112 §5.2 also allows replacing each obs-fold with SP. A status code cannot show
                    // whether that is what happened; COMP-OBS-FOLD-ECHO checks it through /echo.
                    if (response.StatusCode is >= 200 and < 300)
                        return TestVerdict.Warn;
                    return TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "RFC9110-5.6.2-SP-BEFORE-COLON",
            Description = "Whitespace between header name and colon must be rejected",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9112 §5.1",
            PayloadFactory = ctx => MakeRequest($"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nX-Test : value\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                ExpectedStatus = StatusCodeRange.Exact(400)
            }
        };

        yield return new TestCase
        {
            Id = "RFC9112-3-MULTI-SP-REQUEST-LINE",
            Description = "Multiple spaces between request-line components — SHOULD reject but MAY parse leniently",
            Category = TestCategory.Compliance,
            RfcLevel = RfcLevel.Should,
            RfcReference = "RFC 9112 §3",
            PayloadFactory = ctx => MakeRequest($"GET  / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "400 (pass); 2xx, 505 or close (warn)",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Warn : TestVerdict.Fail;
                    if (response.StatusCode == 400)
                        return TestVerdict.Pass;
                    // 505 also rejects the request; RFC 9112 §3.2 asks for 400 for an invalid request-line.
                    if (response.StatusCode == 505)
                        return TestVerdict.Warn;
                    // RFC 9112 §3: recipients MAY parse on whitespace-delimited boundaries
                    if (response.StatusCode is >= 200 and < 300)
                        return TestVerdict.Warn;
                    return TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "RFC9112-7.1-MISSING-HOST",
            Description = "Request without Host header must be rejected with 400",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9112 §3.2",
            PayloadFactory = _ => MakeRequest("GET / HTTP/1.1\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                ExpectedStatus = StatusCodeRange.Exact(400)
            }
        };

        yield return new TestCase
        {
            Id = "RFC9112-2.3-INVALID-VERSION",
            Description = "Invalid HTTP version must be rejected",
            Category = TestCategory.Compliance,
            RfcLevel = RfcLevel.Should,
            RfcReference = "RFC 9112 §2.3",
            PayloadFactory = ctx => MakeRequest($"GET / HTTP/9.9\r\nHost: {ctx.HostHeader}\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                InvalidRequestLine = true,
                Description = "400/505 (pass); 426 without Upgrade or close (warn); a reply that claims HTTP/9.9 (fail)",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Warn : TestVerdict.Fail;
                    if (response.StatusCode is 400 or 505)
                        return TestVerdict.Pass;
                        // 426 (Upgrade Required) refuses the version too, but the server "MUST send an Upgrade header field" with it
                        // (RFC 9110 §15.5.22).
                        if (response.StatusCode == 426)
                            return response.Headers.ContainsKey("Upgrade") ? TestVerdict.Pass : TestVerdict.Warn;
                        return TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "RFC9112-5-EMPTY-HEADER-NAME",
            Description = "Empty header name (leading colon) must be rejected",
            Category = TestCategory.Compliance,
            RfcLevel = RfcLevel.Should,
            RfcReference = "RFC 9112 §5",
            PayloadFactory = ctx => MakeRequest($"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n: empty-name\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                AcceptIsWarn = true,
                ExpectedStatus = StatusCodeRange.Exact(400),
                AllowConnectionClose = true
            }
        };

        yield return new TestCase
        {
            Id = "RFC9112-3-CR-ONLY-LINE-ENDING",
            Description = "CR without LF as line ending must be rejected",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9112 §2.2",
            PayloadFactory = ctx => MakeRequest($"GET / HTTP/1.1\rHost: {ctx.HostHeader}\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "400 (pass); 505 or close (warn)",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Warn : TestVerdict.Fail;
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
            Id = "RFC9112-3-MISSING-TARGET",
            Description = "Request line with no target (space but no path) must be rejected",
            Category = TestCategory.Compliance,
            RfcLevel = RfcLevel.Should,
            RfcReference = "RFC 9112 §3",
            PayloadFactory = ctx => MakeRequest($"GET HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                InvalidRequestLine = true,
                Description = "400 or 301 (pass); 2xx, 505 or close (warn)",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Warn : TestVerdict.Fail;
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
            Id = "RFC9112-3.2-FRAGMENT-IN-TARGET",
            Description = "Fragment (#) in request-target — not part of origin-form grammar",
            Category = TestCategory.Compliance,
            RfcLevel = RfcLevel.Should,
            RfcReference = "RFC 9112 §3.2",
            PayloadFactory = ctx => MakeRequest($"GET /path#frag HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "400 or 2xx; 404 = warn",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state is ConnectionState.ClosedByServer or ConnectionState.TimedOut
                            ? TestVerdict.Warn : TestVerdict.Fail;
                    if (response.StatusCode == 400)
                        return TestVerdict.Pass;
                    if (response.StatusCode == 404)
                        return TestVerdict.Warn;
                    // Fragment not in origin-form grammar, but RFC only says SHOULD reject invalid request-line
                    if (response.StatusCode is >= 200 and < 300)
                        return TestVerdict.Warn;
                    return TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "RFC9112-2.3-HTTP09-REQUEST",
            Description = "HTTP/0.9 request (no version) must be rejected",
            Category = TestCategory.Compliance,
            RfcLevel = RfcLevel.Should,
            RfcReference = "RFC 9112 §2.3",
            PayloadFactory = _ => MakeRequest("GET /\r\n"),
            Expected = new ExpectedBehavior
            {
                // With no version and no empty line this is not a complete HTTP/1.x message, so waiting is a valid reading.
                AllowTimeout = true,
                Http09AnswerIsWarn = true,
                Description = "400/close/timeout",
                CustomValidator = (response, state) =>
                {
                    // 426 (Upgrade Required) refuses the version too, but the server "MUST send an Upgrade header field" with it
                    // (RFC 9110 §15.5.22).
                    if (response?.StatusCode == 426)
                        return response.Headers.ContainsKey("Upgrade") ? TestVerdict.Pass : TestVerdict.Warn;
                    // 505 (HTTP Version Not Supported) is the code RFC 9110 §15.6.6 defines for refusing
                    // a major version, here HTTP/0.9; 400 is the invalid-request-line answer.
                    if (response is not null)
                        return response.StatusCode is 400 or 505 ? TestVerdict.Pass : TestVerdict.Fail;
                    // No response: close or timeout means server correctly rejected
                    if (state is ConnectionState.TimedOut or ConnectionState.ClosedByServer)
                        return TestVerdict.Pass;
                    return TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "RFC9112-5-INVALID-HEADER-NAME",
            Description = "Header name with invalid characters (brackets) must be rejected",
            Category = TestCategory.Compliance,
            RfcLevel = RfcLevel.Should,
            RfcReference = "RFC 9112 §5",
            PayloadFactory = ctx => MakeRequest($"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nBad[Name: value\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                AcceptIsWarn = true,
                ExpectedStatus = StatusCodeRange.Exact(400),
                AllowConnectionClose = true
            }
        };

        yield return new TestCase
        {
            Id = "RFC9112-5-HEADER-NO-COLON",
            Description = "Header line without colon must be rejected",
            Category = TestCategory.Compliance,
            RfcLevel = RfcLevel.Should,
            RfcReference = "RFC 9112 §5",
            PayloadFactory = ctx => MakeRequest($"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nNoColonHere\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                AcceptIsWarn = true,
                ExpectedStatus = StatusCodeRange.Exact(400),
                AllowConnectionClose = true
            }
        };

        yield return new TestCase
        {
            Id = "RFC9110-5.4-DUPLICATE-HOST",
            Description = "Duplicate Host headers with different values must be rejected",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9112 §3.2",
            PayloadFactory = ctx => MakeRequest($"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nHost: other.example.com\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                ExpectedStatus = StatusCodeRange.Exact(400)
            }
        };

        yield return new TestCase
        {
            Id = "RFC9112-6.1-CL-NON-NUMERIC",
            Description = "Non-numeric Content-Length must be rejected",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9112 §6.3",
            PayloadFactory = ctx => MakeRequest($"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: abc\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                ExpectedStatus = StatusCodeRange.Exact(400),
                AllowConnectionClose = true
            }
        };

        yield return new TestCase
        {
            Id = "RFC9112-6.1-CL-PLUS-SIGN",
            Description = "Content-Length with plus sign must be rejected",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9112 §6.3",
            PayloadFactory = ctx => MakeRequest($"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: +5\r\n\r\nhello"),
            Expected = new ExpectedBehavior
            {
                ExpectedStatus = StatusCodeRange.Exact(400),
                AllowConnectionClose = true
            }
        };

        yield return new TestCase
        {
            Id = "COMP-WHITESPACE-BEFORE-HEADERS",
            Description = "Whitespace-preceded line before the first header must be rejected or ignored",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9112 §2.2",
            PayloadFactory = ctx => MakeRequest($"GET / HTTP/1.1\r\n \r\nHost: {ctx.HostHeader}\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "400 or close (pass), 2xx (warn)",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Pass : TestVerdict.Fail;
                    if (response.StatusCode == 400)
                        return TestVerdict.Pass;
                    // RFC 9112 §2.2 also allows consuming the line without processing it. The line here
                    // carries no field, so a 2xx is that alternative; COMP-WHITESPACE-BEFORE-HEADERS-ECHO
                    // sends a line that does carry one.
                    if (response.StatusCode is >= 200 and < 300)
                        return TestVerdict.Warn;
                    return TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "COMP-DUPLICATE-HOST-SAME",
            Description = "Duplicate Host headers with identical values must be rejected",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9112 §3.2",
            PayloadFactory = ctx => MakeRequest($"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nHost: {ctx.HostHeader}\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                ExpectedStatus = StatusCodeRange.Exact(400)
            }
        };

        yield return new TestCase
        {
            Id = "COMP-HOST-WITH-USERINFO",
            Description = "Host header with userinfo (user@host) must be rejected",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9112 §3.2",
            PayloadFactory = ctx => MakeRequest($"GET / HTTP/1.1\r\nHost: user@{ctx.HostHeader}\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                ExpectedStatus = StatusCodeRange.Exact(400)
            }
        };

        yield return new TestCase
        {
            Id = "COMP-HOST-WITH-PATH",
            Description = "Host header with path component must be rejected",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9112 §3.2",
            PayloadFactory = ctx => MakeRequest($"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}/path\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                ExpectedStatus = StatusCodeRange.Exact(400)
            }
        };

        yield return new TestCase
        {
            Id = "COMP-HOST-INVALID-PORT",
            Description = "Host with a port that is not a number must be rejected",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9112 §3.2",
            PayloadFactory = ctx => MakeRequest($"GET / HTTP/1.1\r\nHost: {ctx.Host}:abc\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                ExpectedStatus = StatusCodeRange.Exact(400)
            }
        };

        yield return new TestCase
        {
            Id = "COMP-HOST-IPV6",
            Description = "Host with an IPv6 literal must be accepted",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9110 §7.2",
            PayloadFactory = ctx => MakeRequest($"GET / HTTP/1.1\r\nHost: [::1]:{ctx.Port}\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "2xx (pass); 3xx, 404 or 421 (warn); any other refusal (fail)",
                CustomValidator = (response, _) => response?.StatusCode switch
                {
                    >= 200 and < 300 => TestVerdict.Pass,
                    // What a server can say that understood the value, but is configured for another host.
                    (>= 300 and < 400) or 404 or 421 => TestVerdict.Warn,
                    _ => TestVerdict.Fail
                }
            }
        };

        yield return new TestCase
        {
            Id = "COMP-HOST-UNDERSCORE",
            Description = "Host name with an underscore, which URI syntax allows and DNS host names do not have",
            Category = TestCategory.Compliance,
            RfcLevel = RfcLevel.NotApplicable,
            RfcReference = "RFC 3986 §3.2.2",
            PayloadFactory = ctx => MakeRequest($"GET / HTTP/1.1\r\nHost: my_service:{ctx.Port}\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "2xx (pass); 400, 3xx, 404 or 421 (warn); any other refusal (fail)",
                CustomValidator = (response, _) => response?.StatusCode switch
                {
                    >= 200 and < 300 => TestVerdict.Pass,
                    // 400: a server that only expects names from the DNS can check for their stricter syntax.
                    // The others: it understood the name, but is configured for another one.
                    400 or (>= 300 and < 400) or 404 or 421 => TestVerdict.Warn,
                    _ => TestVerdict.Fail
                }
            }
        };

        yield return new TestCase
        {
            Id = "COMP-ASTERISK-WITH-GET",
            Description = "Asterisk-form (*) request-target with GET — asterisk-form is defined only for OPTIONS",
            Category = TestCategory.Compliance,
            RfcLevel = RfcLevel.NotApplicable,
            RfcReference = "RFC 9112 §3.2.4",
            PayloadFactory = ctx => MakeRequest($"GET * HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "400/404/405/501 (pass); close (warn); 2xx (fail)",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Warn : TestVerdict.Fail;
                    // No RFC rule names a status code for GET *; any refusal is fine. Serving it as a
                    // resource (2xx) is what the test guards against.
                    if (response.StatusCode is 400 or 404 or 405 or 501)
                        return TestVerdict.Pass;
                    return TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "COMP-OPTIONS-STAR",
            Description = "OPTIONS * is the only valid asterisk-form request; supporting OPTIONS is optional",
            Category = TestCategory.Compliance,
            RfcLevel = RfcLevel.May,
            RfcReference = "RFC 9112 §3.2.4",
            PayloadFactory = ctx => MakeRequest($"OPTIONS * HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "2xx, 405 or 501 (pass); 400/404 or close (warn)",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Warn : TestVerdict.Fail;
                    if (response.StatusCode is >= 200 and < 300) return TestVerdict.Pass;
                    // RFC 9110 §9.1: methods other than GET and HEAD are OPTIONAL. Not supporting OPTIONS
                    // is answered with 405 or 501; refusing the asterisk-form with 400 or 404 is a refusal
                    // with a less fitting code.
                    if (response.StatusCode is 405 or 501) return TestVerdict.Pass;
                    if (response.StatusCode is 400 or 404) return TestVerdict.Warn;
                    return TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "COMP-UNKNOWN-TE-501",
            Description = "Unknown Transfer-Encoding without CL should be rejected with 501",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9112 §6.1",
            PayloadFactory = ctx => MakeRequest($"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: gzip\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "400 or close (pass), 501 (warn)",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Pass : TestVerdict.Fail;
                    // "Transfer-Encoding: gzip" leaves chunked out of the final position, so RFC 9112 §6.3
                    // requires 400. 501 (the RFC 9112 §6.1 answer for an unknown coding) still rejects.
                    if (response.StatusCode == 400)
                        return TestVerdict.Pass;
                    if (response.StatusCode == 501)
                        return TestVerdict.Warn;
                    return TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "COMP-TE-GZIP-CHUNKED",
            Description = "A server that does not understand the gzip transfer coding should answer 501",
            Category = TestCategory.Compliance,
            RfcLevel = RfcLevel.Should,
            RfcReference = "RFC 9112 §6.1",
            PayloadFactory = ctx =>
            [
                .. MakeRequest($"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: gzip, chunked\r\n\r\n{GzippedHello.Length:x}\r\n"),
                .. GzippedHello,
                .. "\r\n0\r\n\r\n"u8
            ],
            Expected = new ExpectedBehavior
            {
                Description = "501 or the decoded body (pass); 4xx, close, compressed octets or static 2xx (warn); body lost or changed (fail)",
                CustomValidator = (response, state) =>
                {
                    // Another refusal than 501 is no fault, but not the answer that the RFC recommends.
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Warn : TestVerdict.Fail;
                    if (response.StatusCode == 501)
                        return TestVerdict.Pass;
                    if (response.StatusCode is >= 400 and < 500)
                        return TestVerdict.Warn;
                    if (response.StatusCode is < 200 or >= 300)
                        return TestVerdict.Fail;
                    var body = GetEffectiveBody(response);
                    if (body == "hello")
                        return TestVerdict.Pass;
                    return IsStaticResponse(body) || IsGzipped(body) ? TestVerdict.Warn : TestVerdict.Fail;
                }
            },
            BehavioralAnalyzer = response =>
            {
                if (response is null || response.StatusCode is < 200 or >= 300) return null;
                var body = GetEffectiveBody(response);
                if (body == "hello") return "Decoded gzip and chunked";
                if (IsStaticResponse(body)) return "Static response — server does not echo POST body";
                if (IsGzipped(body)) return "Gave the application the compressed octets as the content";
                return body.Length == 0 ? "Accepted without the body" : "Accepted, but the content is something else";
            }
        };

        yield return new TestCase
        {
            Id = "COMP-LEADING-CRLF",
            Description = "One empty line (CRLF) before the request-line — server SHOULD ignore it",
            Category = TestCategory.Compliance,
            RfcLevel = RfcLevel.Should,
            RfcReference = "RFC 9112 §2.2",
            PayloadFactory = ctx => MakeRequest($"\r\nGET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "2xx (pass); 400 or close (warn)",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Warn : TestVerdict.Fail;
                    // RFC 9112 §2.2: a server "SHOULD ignore at least one empty line (CRLF) received prior to the
                    // request-line". One CRLF is sent, so serving the request is the recommended behavior.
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
            Id = "COMP-ABSOLUTE-FORM",
            Description = "Absolute-form request-target must be accepted",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9112 §3.2.2",
            // Aimed at /echo with a marker: a server that routes the raw absolute URI as an opaque path, instead of
            // parsing it (RFC 9112 §3.3), would still answer "/" through a catch-all route.
            PayloadFactory = ctx => MakeRequest(
                $"GET http://{ctx.HostHeader}/echo HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nX-Probe-Marker: {AbsoluteFormMarker}\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "2xx from /echo (pass); static 2xx or 3xx (warn); 404 or any refusal (fail)",
                CustomValidator = ValidateAbsoluteForm
            }
        };

        yield return new TestCase
        {
            Id = "COMP-ABSOLUTE-FORM-SCHEME-CASE",
            Description = "Absolute-form request-target with an uppercase scheme must be accepted",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9112 §3.2.2",
            PayloadFactory = ctx => MakeRequest(
                $"GET HTTP://{ctx.HostHeader}/echo HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nX-Probe-Marker: {AbsoluteFormMarker}\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "2xx from /echo (pass); static 2xx or 3xx (warn); 404 or any refusal (fail)",
                CustomValidator = ValidateAbsoluteForm
            }
        };

        yield return new TestCase
        {
            Id = "COMP-ABSOLUTE-FORM-EMPTY-HOST",
            Description = "Absolute-form request-target with an empty host must be rejected, unless a configured default applies",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9110 §4.2.1",
            PayloadFactory = ctx => MakeRequest($"GET http:///echo HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "400/421 or close (pass); 2xx, 3xx or another 4xx (warn)",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Pass : TestVerdict.Fail;
                    if (response.StatusCode is 400 or 421)
                        return TestVerdict.Pass;
                    // 2xx, 3xx: as in COMP-HOST-EMPTY-VALUE, RFC 9112 §3.3 allows a configured default for an empty authority.
                    // 404: refused, but maybe for another reason. A server without support for absolute-form answers every
                    // such target like this (COMP-ABSOLUTE-FORM).
                    return response.StatusCode is >= 200 and < 500 ? TestVerdict.Warn : TestVerdict.Fail;
                }
            },
            BehavioralAnalyzer = response =>
                response?.StatusCode is >= 200 and < 300 ? "Served a target that names no host" : null
        };

        yield return new TestCase
        {
            Id = "COMP-METHOD-CASE",
            Description = "Lowercase method 'get' — methods are case-sensitive per RFC",
            Category = TestCategory.Compliance,
            RfcLevel = RfcLevel.Should,
            RfcReference = "RFC 9110 §9.1",
            PayloadFactory = ctx => MakeRequest($"get / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "400/405/501 (pass); 2xx or close (warn)",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Warn : TestVerdict.Fail;
                    if (response.StatusCode is 400 or 405 or 501)
                        return TestVerdict.Pass;
                    if (response.StatusCode is >= 200 and < 300)
                        return TestVerdict.Warn;
                    return TestVerdict.Fail;
                }
            }
        };

        // ── Body / Content-Length / Chunked ──────────────────────────

        yield return new TestCase
        {
            Id = "COMP-POST-CL-BODY",
            Description = "POST with Content-Length and matching body must be accepted",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9112 §6.2",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: 5\r\n\r\nhello"),
            BehavioralAnalyzer = EchoAnalyzer("hello"),
            Expected = new ExpectedBehavior
            {
                Description = "2xx + echo",
                CustomValidator = EchoValidator("hello")
            }
        };

        yield return new TestCase
        {
            Id = "COMP-POST-CL-ZERO",
            Description = "POST with Content-Length: 0 and no body must be accepted",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9112 §6.2",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: 0\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                ExpectedStatus = StatusCodeRange.Range2xx
            }
        };

        // Content-Length: 0 on GET and HEAD. RFC 9110 §8.6: "Any Content-Length field value greater than or equal to
        // zero is valid", and zero declares that there is no content. The room §9.3.1 and §9.3.2 leave to reject a GET
        // or HEAD is about requests that carry content, so it does not cover these.
        yield return new TestCase
        {
            Id = "COMP-GET-CL-ZERO",
            Description = "GET with Content-Length: 0 has no body and must be accepted",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9110 §8.6",
            PayloadFactory = ctx => MakeRequest(
                $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: 0\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                ExpectedStatus = StatusCodeRange.Range2xx
            }
        };

        yield return new TestCase
        {
            Id = "COMP-HEAD-CL-ZERO",
            Description = "HEAD with Content-Length: 0 has no body and must be accepted",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9110 §8.6",
            PayloadFactory = ctx => MakeRequest(
                $"HEAD / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: 0\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "2xx (pass), 405/501 (warn)",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return TestVerdict.Fail;
                    if (response.StatusCode is >= 200 and < 300)
                        return TestVerdict.Pass;
                    // The server does not support HEAD here with or without the header, so this says nothing about
                    // the header (HEAD support itself is scored by COMP-HEAD-NO-BODY).
                    if (response.StatusCode is 405 or 501)
                        return TestVerdict.Warn;
                    return TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "COMP-POST-NO-CL-NO-TE",
            Description = "POST with neither Content-Length nor Transfer-Encoding — implicit zero-length body",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9112 §6.3",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "2xx (pass), 411 (warn)",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return TestVerdict.Fail;
                    if (response.StatusCode is >= 200 and < 300)
                        return TestVerdict.Pass;
                    // RFC 9110 §15.5.12: 411 means the server "refuses to accept the request without a
                    // defined Content-Length". Strict, but a defined way to refuse.
                    if (response.StatusCode == 411)
                        return TestVerdict.Warn;
                    return TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "COMP-POST-CL-UNDERSEND",
            Description = "POST with Content-Length: 10 but only 5 bytes sent — incomplete body",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9112 §6.2",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: 10\r\n\r\nhello"),
            Expected = new ExpectedBehavior
            {
                // Five of the ten declared octets are sent, so waiting for the rest is correct.
                AllowTimeout = true,
                Description = "400/408/close/timeout",
                CustomValidator = (response, state) =>
                {
                    // If server sent a response, only a refusal is acceptable: 400, or 408 when the server stops waiting
                    // (a 2xx means it processed an incomplete body — always wrong)
                    if (response is not null)
                        return response.StatusCode is 400 or 408 ? TestVerdict.Pass : TestVerdict.Fail;
                    // No response: close or timeout means server correctly waited for remaining bytes
                    if (state is ConnectionState.TimedOut or ConnectionState.ClosedByServer)
                        return TestVerdict.Pass;
                    return TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "COMP-POST-CL-TRUNCATED-EOF",
            Description = "A body that the end of the stream cuts off must not be processed as if it were complete",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9112 §6.3",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: 10\r\n\r\nhello"),
            EndStreamAfterPayload = true,
            Expected = new ExpectedBehavior
            {
                Description = "close, with or without an error status (pass); 2xx and close (warn); error status without a close (warn); 2xx without a close, or with octets that were never sent (fail)",
                CustomValidator = (response, state) =>
                {
                    var closed = state == ConnectionState.ClosedByServer;
                    if (response is null)
                        return closed ? TestVerdict.Pass : TestVerdict.Fail;
                    if (response.StatusCode >= 300)
                        return closed ? TestVerdict.Pass : TestVerdict.Warn;
                    if (!closed || UnsentOctets(response) is not null)
                        return TestVerdict.Fail;
                    // A server that streams its answer has sent the status before the body ended. It can still cut the
                    // answer off, which tells the client the same. A complete 2xx does not show whose fault it is: the
                    // server can have reported the missing half to an application that ignores the error.
                    return IsCutOff(response) ? TestVerdict.Pass : TestVerdict.Warn;
                }
            },
            BehavioralAnalyzer = response =>
            {
                if (response is null || response.StatusCode is < 200 or >= 300) return null;
                if (UnsentOctets(response) is { } unsent)
                    return $"Filled up the missing half: the application got \"hello{unsent}\", but the client sent only \"hello\"";
                return IsCutOff(response)
                    ? "Cut its own answer off"
                    : $"Answered {response.StatusCode} to a body of which 5 of the 10 octets are missing";
            }
        };

        yield return new TestCase
        {
            Id = "COMP-CHUNKED-BODY",
            Description = "Valid single-chunk POST must be accepted",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9112 §7.1",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: chunked\r\n\r\n5\r\nhello\r\n0\r\n\r\n"),
            BehavioralAnalyzer = EchoAnalyzer("hello"),
            Expected = new ExpectedBehavior
            {
                Description = "2xx + echo",
                CustomValidator = EchoValidator("hello")
            }
        };

        yield return new TestCase
        {
            Id = "COMP-CHUNKED-MULTI",
            Description = "Valid multi-chunk POST must be accepted",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9112 §7.1",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: chunked\r\n\r\n5\r\nhello\r\n6\r\n world\r\n0\r\n\r\n"),
            BehavioralAnalyzer = EchoAnalyzer("hello world"),
            Expected = new ExpectedBehavior
            {
                Description = "2xx + echo",
                CustomValidator = EchoValidator("hello world")
            }
        };

        yield return new TestCase
        {
            Id = "COMP-CHUNKED-EMPTY",
            Description = "Zero-length chunked body (just terminator) must be accepted",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9112 §7.1",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: chunked\r\n\r\n0\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                ExpectedStatus = StatusCodeRange.Range2xx
            }
        };

        yield return new TestCase
        {
            Id = "COMP-CHUNKED-NO-FINAL",
            Description = "Chunked body without zero terminator — incomplete transfer",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9112 §7.1",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: chunked\r\n\r\n5\r\nhello\r\n"),
            Expected = new ExpectedBehavior
            {
                // The last chunk never arrives, so waiting for it is correct.
                AllowTimeout = true,
                Description = "400/408/close/timeout",
                CustomValidator = (response, state) =>
                {
                    // If server sent a response, only a refusal is acceptable: 400, or 408 when the server stops waiting
                    // (a 2xx means it processed an incomplete body — always wrong)
                    if (response is not null)
                        return response.StatusCode is 400 or 408 ? TestVerdict.Pass : TestVerdict.Fail;
                    // No response: close or timeout means server correctly waited
                    if (state is ConnectionState.TimedOut or ConnectionState.ClosedByServer)
                        return TestVerdict.Pass;
                    return TestVerdict.Fail;
                }
            }
        };

        // ── Methods ─────────────────────────────────────────────────

        yield return new TestCase
        {
            Id = "COMP-METHOD-CONNECT",
            Description = "CONNECT to an origin server must be rejected",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9110 §9.3.6",
            PayloadFactory = _ => MakeRequest(
                "CONNECT example.com:443 HTTP/1.1\r\nHost: example.com:443\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "refusal or close (pass), 2xx without CL/TE (warn), 2xx with CL/TE (fail)",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Pass : TestVerdict.Fail;
                    // Any refusal is fine; RFC 9110 §9.3.6 names no status code for an origin server
                    // that does not implement CONNECT.
                    if (response.StatusCode is 400 or 404 or 405 or 501)
                        return TestVerdict.Pass;
                    // "An origin server MAY accept a CONNECT request", but "A server MUST NOT send any
                    // Transfer-Encoding or Content-Length header fields in a 2xx (Successful) response to
                    // CONNECT" (RFC 9110 §9.3.6): a 2xx is a tunnel, not a framed response.
                    if (response.StatusCode is >= 200 and < 300)
                        return response.Headers.ContainsKey("Content-Length") || response.Headers.ContainsKey("Transfer-Encoding")
                            ? TestVerdict.Fail
                            : TestVerdict.Warn;
                    return TestVerdict.Fail;
                }
            }
        };

        // ── Expect ──────────────────────────────────────────────────

        yield return new TestCase
        {
            Id = "COMP-EXPECT-UNKNOWN",
            Description = "Unknown Expect value should be rejected with 417",
            Category = TestCategory.Compliance,
            RfcLevel = RfcLevel.May,
            RfcReference = "RFC 9110 §10.1.1",
            PayloadFactory = ctx => MakeRequest(
                $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nExpect: 200-ok\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "417 or 2xx",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Pass : TestVerdict.Fail;
                    if (response.StatusCode == 417)
                        return TestVerdict.Pass;
                    // Some servers ignore unknown Expect values
                    if (response.StatusCode is >= 200 and < 300)
                        return TestVerdict.Warn;
                    return TestVerdict.Fail;
                }
            }
        };

        // ── Unscored ────────────────────────────────────────────────

        yield return new TestCase
        {
            Id = "COMP-GET-WITH-CL-BODY",
            Description = "GET with Content-Length and body — semantically unusual",
            Category = TestCategory.Compliance,
            RfcLevel = RfcLevel.May,
            RfcReference = "RFC 9110 §9.3.1",
            Scored = false,
            PayloadFactory = ctx => MakeRequest(
                $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: 5\r\n\r\nhello"),
            Expected = new ExpectedBehavior
            {
                Description = "400 or 2xx",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Pass : TestVerdict.Fail;
                    if (response.StatusCode == 400)
                        return TestVerdict.Pass;
                    // 2xx is RFC-compliant — GET with body is unusual but allowed
                    return TestVerdict.Warn;
                }
            }
        };

        yield return new TestCase
        {
            Id = "COMP-CHUNKED-EXTENSION",
            Description = "Chunk extension (valid per RFC) — server should accept or may reject",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9112 §7.1.1",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: chunked\r\n\r\n5;ext=value\r\nhello\r\n0\r\n\r\n"),
            BehavioralAnalyzer = EchoAnalyzer("hello"),
            Expected = new ExpectedBehavior
            {
                Description = "2xx preferred; 400 warns",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Warn : TestVerdict.Fail;
                    if (response.StatusCode == 400)
                        return TestVerdict.Warn;
                    if (response.StatusCode is >= 200 and < 300)
                    {
                        var body = GetEffectiveBody(response);
                        if (body == "hello") return TestVerdict.Pass;
                        if (IsStaticResponse(body)) return TestVerdict.Pass;
                        return TestVerdict.Fail;
                    }
                    return TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "COMP-METHOD-TRACE",
            Description = "TRACE request — should be disabled in production",
            Category = TestCategory.Compliance,
            RfcLevel = RfcLevel.NotApplicable,
            RfcReference = "RFC 9110 §9.3.8",
            Scored = false,
            PayloadFactory = ctx => MakeRequest(
                $"TRACE / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "405/501 or 2xx",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Pass : TestVerdict.Fail;
                    if (response.StatusCode is 405 or 501)
                        return TestVerdict.Pass;
                    if (response.StatusCode is >= 200 and < 300)
                        return TestVerdict.Warn;
                    return TestVerdict.Fail;
                }
            }
        };

        // ── New compliance tests ─────────────────────────────────────

        // Empty Host is only legitimate when the target URI has no authority (RFC 9112 §3.2).
        // These two tests pin down both sides of that condition:
        //   COMP-HOST-EMPTY-VALUE          origin-form  → the authority can only come from Host, so it is
        //                                                 empty (RFC 9112 §3.3): reject, or apply a default
        //   COMP-HOST-EMPTY-ABSOLUTE-FORM  absolute-form → the target URI carries the authority, and an
        //                                                 origin server MUST ignore Host (RFC 9112 §3.2.2)
        yield return new TestCase
        {
            Id = "COMP-HOST-EMPTY-VALUE",
            Description = "Empty Host on an origin-form request — target URI has no authority; server should reject unless a configured default applies",
            Category = TestCategory.Compliance,
            RfcLevel = RfcLevel.Should,
            RfcReference = "RFC 9112 §3.3",
            // Exactly one Host line, empty value, origin-form, HTTP/1.1: the only source of the target
            // URI's authority is the Host field, so the reconstructed authority is empty.
            PayloadFactory = ctx => MakeRequest("GET / HTTP/1.1\r\nHost: \r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "400/421 or close (pass), 2xx (warn)",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Pass : TestVerdict.Fail;
                    // RFC 9112 §3.3: with an empty authority the server "can reject the request or
                    // determine whether a configured default applies".
                    if (response.StatusCode is 400 or 421)
                        return TestVerdict.Pass;
                    if (response.StatusCode is >= 200 and < 300)
                        return TestVerdict.Warn;
                    return TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "COMP-HOST-EMPTY-ABSOLUTE-FORM",
            Description = "Empty Host with an absolute-form target — the authority comes from the target, and Host must be ignored",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9112 §3.2.2",
            PayloadFactory = ctx => MakeRequest($"GET http://{ctx.HostHeader}/ HTTP/1.1\r\nHost: \r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "2xx (pass), 400 or close (warn)",
                CustomValidator = (response, state) =>
                {
                    // Rejecting is conservative — the client broke RFC 9112 §3.2 by sending an empty Host
                    // for a target URI that has an authority — but it is not what the RFC asks for.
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
            Id = "COMP-REQUEST-LINE-TAB",
            Description = "Tab as request-line delimiter — SHOULD reject but MAY parse on whitespace",
            Category = TestCategory.Compliance,
            RfcLevel = RfcLevel.Should,
            RfcReference = "RFC 9112 §3",
            PayloadFactory = ctx => MakeRequest($"GET\t/ HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "400 (pass); 2xx, 404, 501, 505 or close (warn)",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Warn : TestVerdict.Fail;
                    if (response.StatusCode == 400)
                        return TestVerdict.Pass;
                    // 505 or 501 (the tab made the method unrecognizable) also rejects the request;
                    // RFC 9112 §3.2 asks for 400 for an invalid request-line.
                    if (response.StatusCode is 505 or 501)
                        return TestVerdict.Warn;
                    // 404: the server split the line on the tab and looked the target up, just as with a 2xx.
                    if (response.StatusCode is (>= 200 and < 300) or 404)
                        return TestVerdict.Warn;
                    return TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "COMP-VERSION-MISSING-MINOR",
            Description = "HTTP/1 with no minor version digit is invalid",
            Category = TestCategory.Compliance,
            RfcLevel = RfcLevel.Should,
            RfcReference = "RFC 9112 §2.3",
            PayloadFactory = ctx => MakeRequest($"GET / HTTP/1\r\nHost: {ctx.HostHeader}\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                InvalidRequestLine = true,
                Description = "400 or 301 (pass); 2xx, 505 or close (warn)",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Warn : TestVerdict.Fail;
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
            Id = "COMP-VERSION-LEADING-ZEROS",
            Description = "HTTP/01.01 — leading zeros in version digits are invalid",
            Category = TestCategory.Compliance,
            RfcLevel = RfcLevel.Should,
            RfcReference = "RFC 9112 §2.3",
            PayloadFactory = ctx => MakeRequest($"GET / HTTP/01.01\r\nHost: {ctx.HostHeader}\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                InvalidRequestLine = true,
                Description = "400 or 301 (pass); 2xx, 505 or close (warn)",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Warn : TestVerdict.Fail;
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
            Id = "COMP-VERSION-WHITESPACE",
            Description = "HTTP/ 1.1 — whitespace inside version token is invalid",
            Category = TestCategory.Compliance,
            RfcLevel = RfcLevel.Should,
            RfcReference = "RFC 9112 §2.3",
            PayloadFactory = ctx => MakeRequest($"GET / HTTP/ 1.1\r\nHost: {ctx.HostHeader}\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                InvalidRequestLine = true,
                Description = "400 or 301 (pass); 2xx, 505 or close (warn)",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Warn : TestVerdict.Fail;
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
            Id = "COMP-CONNECTION-CLOSE",
            Description = "Server must close connection after responding to Connection: close",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9112 §9.6",
            PayloadFactory = ctx => MakeRequest(
                $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nConnection: close\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "2xx that says Connection: close, then close (pass); closed without saying so (warn)",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return TestVerdict.Fail;
                    if (response.StatusCode is < 200 or >= 300 || state != ConnectionState.ClosedByServer)
                        return TestVerdict.Fail;
                    // RFC 9112 §9.6: "The server SHOULD send a "close" connection option in its final response on that
                    // connection." Without it, a client that reuses the connection finds it closed.
                    return response.Headers.TryGetValue("Connection", out var options)
                        && options.Split(',', StringSplitOptions.TrimEntries).Contains("close", StringComparer.OrdinalIgnoreCase)
                            ? TestVerdict.Pass
                            : TestVerdict.Warn;
                }
            }
        };

        yield return new TestCase
        {
            Id = "COMP-CONNECTION-CLOSE-LIST",
            Description = "Server must close the connection when close is one of several connection options",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9112 §9.6",
            // The header section that Perl's LWP::UserAgent sends by default.
            PayloadFactory = ctx => MakeRequest(
                $"GET / HTTP/1.1\r\nTE: deflate,gzip;q=0.3\r\nConnection: TE, close\r\nHost: {ctx.HostHeader}\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "2xx + close",
                CustomValidator = (response, state) =>
                    response?.StatusCode is >= 200 and < 300 && state == ConnectionState.ClosedByServer
                        ? TestVerdict.Pass
                        : TestVerdict.Fail
            }
        };

        yield return new TestCase
        {
            Id = "COMP-HTTP10-DEFAULT-CLOSE",
            Description = "HTTP/1.0 without keep-alive — server should close connection after response",
            Category = TestCategory.Compliance,
            RfcLevel = RfcLevel.Should,
            RfcReference = "RFC 9112 §9.3",
            PayloadFactory = ctx => MakeRequest(
                $"GET / HTTP/1.0\r\nHost: {ctx.HostHeader}\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "2xx + close",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return TestVerdict.Fail;
                    if (response.StatusCode is >= 200 and < 300)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Pass : TestVerdict.Warn;
                    // The server refuses HTTP/1.0 altogether and closes: no rule requires serving
                    // HTTP/1.0, and there is no persistence left to check.
                    if (response.StatusCode is 400 or 426 or 505 && state == ConnectionState.ClosedByServer)
                        return TestVerdict.Warn;
                    return TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "COMP-HTTP10-NO-HOST",
            Description = "HTTP/1.0 without Host header — valid per HTTP/1.0",
            Category = TestCategory.Compliance,
            RfcLevel = RfcLevel.May,
            Scored = false,
            RfcReference = "RFC 9112 §3.2",
            PayloadFactory = _ => MakeRequest("GET / HTTP/1.0\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "2xx (pass); 400, 426, 505 or close (warn)",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Warn : TestVerdict.Fail;
                    // The Host requirement is for HTTP/1.1 (RFC 9112 §3.2: "A client MUST send a Host header field
                    // in all HTTP/1.1 request messages"). This HTTP/1.0 request is valid, so serving it is right.
                    if (response.StatusCode is >= 200 and < 300)
                        return TestVerdict.Pass;
                    // 426 and 505: the server refuses HTTP/1.0 altogether, as in COMP-HTTP10-DEFAULT-CLOSE.
                    if (response.StatusCode is 400 or 426 or 505)
                        return TestVerdict.Warn;
                    return TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "COMP-HTTP12-VERSION",
            Description = "HTTP/1.2 — a higher minor version should be processed as HTTP/1.1, and answered as HTTP/1.1",
            Category = TestCategory.Compliance,
            RfcLevel = RfcLevel.Should,
            RfcReference = "RFC 9110 §6.2",
            PayloadFactory = ctx => MakeRequest(
                $"GET / HTTP/1.2\r\nHost: {ctx.HostHeader}\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "2xx answered as HTTP/1.1 (pass); 400, 426, 505 or close (warn); a reply that claims HTTP/1.2 (fail)",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Warn : TestVerdict.Fail;
                    // A reply that claims HTTP/1.2 fails before this validator runs (ExpectedBehavior.Evaluate).
                    // RFC 9110 §6.2: a recipient that implements the major version "SHOULD process the message as
                    // if it were in the highest minor version within that major version to which the recipient
                    // is conformant".
                    if (response.StatusCode is >= 200 and < 300)
                        return TestVerdict.Pass;
                    // Refusing a supported major version: 505 is defined for the major version, and 400 calls a
                    // valid HTTP-version malformed. 426 (Upgrade Required) refuses the version as well.
                    if (response.StatusCode is 400 or 426 or 505)
                        return TestVerdict.Warn;
                    return TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "COMP-TRACE-WITH-BODY",
            Description = "TRACE with Content-Length body should be rejected",
            Category = TestCategory.Compliance,
            RfcLevel = RfcLevel.NotApplicable,
            Scored = false,
            RfcReference = "RFC 9110 §9.3.8",
            PayloadFactory = ctx => MakeRequest(
                $"TRACE / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: 5\r\n\r\nhello"),
            Expected = new ExpectedBehavior
            {
                Description = "400/405/413/501 or 200",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Pass : TestVerdict.Fail;
                    // A client MUST NOT send content in a TRACE request, so 413 (Content Too Large) fits too.
                    if (response.StatusCode is 400 or 405 or 413 or 501)
                        return TestVerdict.Pass;
                    if (response.StatusCode is >= 200 and < 300)
                        return TestVerdict.Warn;
                    return TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "COMP-CHUNKED-TRAILER-VALID",
            Description = "Valid chunked body with trailer field should be accepted",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9112 §7.1.2",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: chunked\r\n\r\n5\r\nhello\r\n0\r\nX-Checksum: abc\r\n\r\n"),
            BehavioralAnalyzer = EchoAnalyzer("hello"),
            Expected = new ExpectedBehavior
            {
                Description = "2xx + echo",
                CustomValidator = EchoValidator("hello")
            }
        };

        yield return new TestCase
        {
            Id = "COMP-TRAILER-NOT-MERGED",
            Description = "Trailer fields must not be merged into the header section (checked via /echo)",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9110 §6.5.1",
            // Two trailer fields, because a server can lose the last one and merge the others. One write, because many
            // servers answer /echo before they read the body: what has arrived until then is all that can be merged.
            PayloadFactory = ctx => MakeRequest(
                $"POST /echo HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nX-Front: header\r\nTransfer-Encoding: chunked\r\n\r\n" +
                "5\r\nhello\r\n0\r\nX-Trail: merged\r\nX-Last: merged\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "2xx, trailer fields not in the echo (pass); refused or no echo (warn); trailer field shown as a header, or a second response (fail)",
                CustomValidator = (response, state) =>
                {
                    // Refusing the request leaves nothing to merge: COMP-CHUNKED-TRAILER-VALID scores that.
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Warn : TestVerdict.Fail;
                    if (response.StatusCode is < 200 or >= 300)
                        return TestVerdict.Warn;
                    // A second answer: the server took the trailer section for a request of its own.
                    if (CountStatusLines(response.RawResponse) > 1)
                        return TestVerdict.Fail;
                    if (EchoValues(response, "X-Trail").Count + EchoValues(response, "X-Last").Count > 0)
                        return TestVerdict.Fail;
                    return EchoValues(response, "X-Front").Count > 0 ? TestVerdict.Pass : TestVerdict.Warn;
                }
            },
            BehavioralAnalyzer = response =>
            {
                if (response is null || response.StatusCode is < 200 or >= 300) return null;
                var merged = new[] { "X-Trail", "X-Last" }.Where(name => EchoValues(response, name).Count > 0).ToList();
                if (merged.Count > 0) return $"The application saw the trailer as a header field: {string.Join(", ", merged)}";
                if (CountStatusLines(response.RawResponse) > 1) return "Two responses to one request";
                return EchoValues(response, "X-Front").Count > 0 ? null : NoFieldNamesNote;
            }
        };

        yield return new TestCase
        {
            Id = "COMP-CHUNKED-HEX-UPPERCASE",
            Description = "Chunk size with uppercase hex (A = 10) should be accepted",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9112 §7.1",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: chunked\r\n\r\nA\r\nhelloworld\r\n0\r\n\r\n"),
            BehavioralAnalyzer = EchoAnalyzer("helloworld"),
            Expected = new ExpectedBehavior
            {
                Description = "2xx + echo",
                CustomValidator = EchoValidator("helloworld")
            }
        };

        yield return new TestCase
        {
            Id = "COMP-CHUNKED-TE-CASE",
            Description = "Chunked body must be accepted when the coding is written with a capital C",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9112 §7",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nTransfer-Encoding: Chunked\r\n\r\n5\r\nhello\r\n0\r\n\r\n"),
            BehavioralAnalyzer = EchoAnalyzer("hello"),
            Expected = new ExpectedBehavior
            {
                Description = "2xx + echo",
                CustomValidator = EchoValidator("hello")
            }
        };

        // ── Range / Conditional ─────────────────────────────────────

        yield return new TestCase
        {
            Id = "COMP-RANGE-POST",
            Description = "Range header on POST must be ignored — Range only applies to GET",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9110 §14.2",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: 5\r\nRange: bytes=0-10\r\n\r\nhello"),
            Expected = new ExpectedBehavior
            {
                Description = "2xx (Range ignored)",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Fail : TestVerdict.Fail;
                    if (response.StatusCode == 206)
                        return TestVerdict.Fail;
                    if (response.StatusCode is >= 200 and < 300)
                        return TestVerdict.Pass;
                    return TestVerdict.Fail;
                }
            }
        };

        // ── RFC 9110 response semantics ──────────────────────────────

        yield return new TestCase
        {
            Id = "COMP-HEAD-NO-BODY",
            Description = "HEAD response must not contain a message body",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9110 §9.3.2",
            PayloadFactory = ctx => MakeRequest(
                $"HEAD / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "2xx with no body",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Fail : TestVerdict.Fail;
                    if (response.StatusCode is >= 200 and < 300)
                        return string.IsNullOrEmpty(response.Body) ? TestVerdict.Pass : TestVerdict.Fail;
                    return TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "COMP-HEAD-ERROR-NO-BODY",
            Description = "Error response to HEAD must not contain a message body",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9110 §9.3.2",
            // The same fault as in COMP-DATE-ON-400: most servers answer it with an error.
            PayloadFactory = ctx => MakeRequest(
                $"HEAD / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: abc\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "400 (or another error) with no body (pass); no error to look at (warn)",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Warn : TestVerdict.Fail;
                    if (!string.IsNullOrEmpty(response.Body))
                        return TestVerdict.Fail;
                    // RFC9112-6.1-CL-NON-NUMERIC judges a server that accepts the length.
                    return response.StatusCode >= 400 ? TestVerdict.Pass : TestVerdict.Warn;
                }
            },
            BehavioralAnalyzer = response =>
                string.IsNullOrEmpty(response?.Body) ? null : $"{response.Body.Length} octets behind the header section"
        };

        yield return new TestCase
        {
            Id = "COMP-UNKNOWN-METHOD",
            Description = "Unrecognized method should be rejected with 501 or 405",
            Category = TestCategory.Compliance,
            RfcLevel = RfcLevel.Should,
            RfcReference = "RFC 9110 §9.1",
            PayloadFactory = ctx => MakeRequest(
                $"FOOBAR / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "501 (pass); 405, 400, close or 2xx (warn)",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Warn : TestVerdict.Fail;
                    // RFC 9110 §9.1: "An origin server that receives a request method that is unrecognized or not
                    // implemented SHOULD respond with the 501 (Not Implemented) status code."
                    if (response.StatusCode == 501)
                        return TestVerdict.Pass;
                    // 405 says the method "is known by the origin server" (RFC 9110 §15.5.6), and 400 calls a valid
                    // method token malformed: both refuse, but neither is the recommended answer.
                    if (response.StatusCode is 405 or 400)
                        return TestVerdict.Warn;
                    if (response.StatusCode is >= 200 and < 300)
                        return TestVerdict.Warn;
                    return TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "COMP-DATE-HEADER",
            Description = "Origin server must include Date header in responses",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9110 §6.6.1",
            PayloadFactory = ctx => MakeRequest(
                $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "2xx with Date header",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return TestVerdict.Fail;
                    if (response.StatusCode is >= 200 and < 300)
                        return response.Headers.ContainsKey("Date") ? TestVerdict.Pass : TestVerdict.Fail;
                    return TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "COMP-DATE-ON-400",
            Description = "Origin server must include Date header in 4xx responses as well",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9110 §6.6.1",
            // One of the faulty requests that most servers answer with 400.
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: abc\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "400 (or another 4xx) with Date header (pass); no 4xx to look at (warn)",
                CustomValidator = (response, state) =>
                {
                    // RFC9112-6.1-CL-NON-NUMERIC judges the refusal itself.
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Warn : TestVerdict.Fail;
                    if (response.StatusCode is < 400 or >= 500)
                        return TestVerdict.Warn;
                    return response.Headers.ContainsKey("Date") ? TestVerdict.Pass : TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "COMP-DATE-FORMAT",
            Description = "Date header should use IMF-fixdate format",
            Category = TestCategory.Compliance,
            Scored = false,
            RfcReference = "RFC 9110 §5.6.7",
            PayloadFactory = ctx => MakeRequest(
                $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "IMF-fixdate format",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return TestVerdict.Fail;
                    if (response.StatusCode is not (>= 200 and < 300))
                        return TestVerdict.Fail;
                    if (!response.Headers.TryGetValue("Date", out var date))
                        return TestVerdict.Warn;
                    // IMF-fixdate: "Sun, 06 Nov 1994 08:49:37 GMT"
                    return DateTime.TryParseExact(date.Trim(),
                        "ddd, dd MMM yyyy HH:mm:ss 'GMT'",
                        System.Globalization.CultureInfo.InvariantCulture,
                        System.Globalization.DateTimeStyles.None, out _)
                        ? TestVerdict.Pass
                        : TestVerdict.Warn;
                }
            },
            BehavioralAnalyzer = response =>
            {
                if (response is null) return null;
                if (!response.Headers.TryGetValue("Date", out var date))
                    return "No Date header present";
                return DateTime.TryParseExact(date.Trim(),
                    "ddd, dd MMM yyyy HH:mm:ss 'GMT'",
                    System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None, out _)
                    ? $"IMF-fixdate: {date.Trim()}"
                    : $"Non-standard format: {date.Trim()}";
            }
        };

        yield return new TestCase
        {
            Id = "COMP-NO-1XX-HTTP10",
            Description = "Server must not send 1xx responses to an HTTP/1.0 client",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9110 §15.2",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.0\r\nHost: {ctx.HostHeader}\r\nExpect: 100-continue\r\nContent-Length: 5\r\n\r\nhello"),
            Expected = new ExpectedBehavior
            {
                Description = "2xx (pass); 400, 426, 505 or close (warn); 1xx or 417 (fail)",
                CustomValidator = (response, state) =>
                {
                    // The field MUST be ignored, so the answer has to be the one to a plain HTTP/1.0 request.
                    if (response?.StatusCode is >= 200 and < 300)
                        return TestVerdict.Pass;
                    // No rule requires serving HTTP/1.0. A server that refuses it altogether answers like this whatever the
                    // fields say, and this one request cannot tell the two apart.
                    if (response is null ? state == ConnectionState.ClosedByServer : response.StatusCode is 400 or 426 or 505)
                        return TestVerdict.Warn;
                    // A 1xx to an HTTP/1.0 client, or a 417: the server acted on the expectation.
                    return TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "COMP-OPTIONS-ALLOW",
            Description = "OPTIONS response should include Allow header listing supported methods",
            Category = TestCategory.Compliance,
            RfcLevel = RfcLevel.Should,
            RfcReference = "RFC 9110 §9.3.7",
            PayloadFactory = ctx => MakeRequest(
                $"OPTIONS / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "2xx with Allow header, or 405",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return TestVerdict.Fail;
                    if (response.StatusCode == 405)
                        return TestVerdict.Pass;
                    if (response.StatusCode is >= 200 and < 300)
                        return response.Headers.ContainsKey("Allow") ? TestVerdict.Pass : TestVerdict.Warn;
                    return TestVerdict.Fail;
                }
            }
        };

        yield return new TestCase
        {
            Id = "COMP-405-ALLOW",
            Description = "405 response must include an Allow header",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9110 §15.5.6",
            // More servers answer TRACE with 405 than any other method.
            PayloadFactory = ctx => MakeRequest(
                $"TRACE / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "405 with Allow header (pass); no 405 to look at (warn)",
                CustomValidator = (response, state) =>
                {
                    // COMP-METHOD-TRACE judges the other answers.
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Warn : TestVerdict.Fail;
                    if (response.StatusCode != 405)
                        return TestVerdict.Warn;
                    return response.Headers.ContainsKey("Allow") ? TestVerdict.Pass : TestVerdict.Fail;
                }
            },
            BehavioralAnalyzer = response =>
                response is { StatusCode: 405 } && response.Headers.TryGetValue("Allow", out var allow) ? $"Allow: {allow}" : null
        };

        yield return new TestCase
        {
            Id = "COMP-NO-CL-IN-204",
            Description = "204 response must not include a Content-Length header",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9110 §8.6",
            // Few servers send a 204, so for most of them there is nothing to look at.
            Scored = false,
            PayloadFactory = ctx => MakeRequest(
                $"OPTIONS / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "204 without Content-Length (pass); no 204 to look at (warn)",
                CustomValidator = (response, state) =>
                {
                    // COMP-OPTIONS-ALLOW judges the other answers.
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Warn : TestVerdict.Fail;
                    if (response.StatusCode != 204)
                        return TestVerdict.Warn;
                    return response.Headers.ContainsKey("Content-Length") ? TestVerdict.Fail : TestVerdict.Pass;
                }
            }
        };

        yield return new TestCase
        {
            Id = "COMP-CONTENT-TYPE",
            Description = "Response with content should include Content-Type header",
            Category = TestCategory.Compliance,
            RfcLevel = RfcLevel.Should,
            RfcReference = "RFC 9110 §8.3",
            PayloadFactory = ctx => MakeRequest(
                $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "2xx with Content-Type",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return TestVerdict.Fail;
                    if (response.StatusCode is >= 200 and < 300)
                        return response.Headers.ContainsKey("Content-Type") ? TestVerdict.Pass : TestVerdict.Warn;
                    return TestVerdict.Fail;
                }
            }
        };

        // ── Version case-sensitivity ────────────────────────────────
        yield return new TestCase
        {
            Id = "COMP-VERSION-CASE",
            Description = "HTTP version is case-sensitive — lowercase 'http' must be rejected",
            Category = TestCategory.Compliance,
            RfcLevel = RfcLevel.Should,
            RfcReference = "RFC 9112 §2.3",
            PayloadFactory = ctx => MakeRequest(
                $"GET / http/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                InvalidRequestLine = true,
                Description = "400 or 301 (pass); 2xx, 505 or close (warn)",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Warn : TestVerdict.Fail;
                    if (response.StatusCode == 400)
                        return TestVerdict.Pass;
                    // 505 also rejects the request; RFC 9112 §3.2 asks for 400 for an invalid request-line.
                    if (response.StatusCode == 505)
                        return TestVerdict.Warn;
                    return TestVerdict.Fail;
                }
            }
        };

        // ── Long URL acceptance ─────────────────────────────────────
        yield return new TestCase
        {
            Id = "COMP-LONG-URL-OK",
            Description = "Server should accept request-lines of at least 8000 octets",
            Category = TestCategory.Compliance,
            RfcLevel = RfcLevel.Should,
            RfcReference = "RFC 9112 §3",
            PayloadFactory = ctx =>
            {
                var path = "/" + new string('a', 7900);
                return MakeRequest($"GET {path} HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n");
            },
            Expected = new ExpectedBehavior
            {
                Description = "any status but 414, 431 or 400; close = warn",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Warn : TestVerdict.Fail;
                    // The request is valid, so 431 and 400 refuse it for its length just as 414 does.
                    return response.StatusCode is 414 or 431 or 400 ? TestVerdict.Fail : TestVerdict.Pass;
                }
            }
        };

        // ── Space inside request-target ─────────────────────────────
        yield return new TestCase
        {
            Id = "COMP-SPACE-IN-TARGET",
            Description = "Whitespace inside request-target is invalid",
            Category = TestCategory.Compliance,
            RfcLevel = RfcLevel.Should,
            RfcReference = "RFC 9112 §3.2",
            PayloadFactory = ctx => MakeRequest(
                $"GET /pa th HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                InvalidRequestLine = true,
                Description = "400 or 301 (pass); 2xx, 505 or close (warn)",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Warn : TestVerdict.Fail;
                    if (response.StatusCode == 400)
                        return TestVerdict.Pass;
                    // 505 also rejects the request; RFC 9112 §3.2 asks for 400 for an invalid request-line.
                    if (response.StatusCode == 505)
                        return TestVerdict.Warn;
                    return TestVerdict.Fail;
                }
            }
        };

        // ── Duplicate Content-Type ──────────────────────────────────
        yield return new TestCase
        {
            Id = "COMP-DUPLICATE-CT",
            Description = "Duplicate Content-Type headers with different values",
            Category = TestCategory.Compliance,
            RfcLevel = RfcLevel.NotApplicable,
            RfcReference = "RFC 9110 §5.3",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: 5\r\nContent-Type: text/plain\r\nContent-Type: text/html\r\n\r\nhello"),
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

        // ── TRACE with sensitive headers ────────────────────────────
        yield return new TestCase
        {
            Id = "COMP-TRACE-SENSITIVE",
            Description = "TRACE should exclude sensitive headers from echoed response",
            Category = TestCategory.Compliance,
            Scored = false,
            RfcLevel = RfcLevel.Should,
            RfcReference = "RFC 9110 §9.3.8",
            PayloadFactory = ctx => MakeRequest(
                $"TRACE / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nAuthorization: Bearer secret-token-123\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "405/501, or 200 without Auth",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Pass : TestVerdict.Fail;
                    // TRACE disabled — good
                    if (response.StatusCode is 405 or 501)
                        return TestVerdict.Pass;
                    if (response.StatusCode is >= 200 and < 300)
                    {
                        // Check if the echoed body contains the Authorization value
                        var body = response.Body ?? "";
                        if (body.Contains("secret-token-123", StringComparison.OrdinalIgnoreCase))
                            return TestVerdict.Warn;
                        return TestVerdict.Pass;
                    }
                    return TestVerdict.Fail;
                }
            },
            BehavioralAnalyzer = response =>
            {
                if (response is null) return null;
                if (response.StatusCode is 405 or 501)
                    return "TRACE disabled — sensitive headers not exposed";
                if (response.StatusCode is >= 200 and < 300)
                {
                    var body = response.Body ?? "";
                    return body.Contains("secret-token-123", StringComparison.OrdinalIgnoreCase)
                        ? "TRACE echoed Authorization header — sensitive data exposed"
                        : "TRACE response excludes Authorization header — safe";
                }
                return null;
            }
        };

        // ── Invalid Range syntax ────────────────────────────────────
        yield return new TestCase
        {
            Id = "COMP-RANGE-INVALID",
            Description = "Invalid Range header syntax should be ignored",
            Category = TestCategory.Compliance,
            Scored = false,
            RfcLevel = RfcLevel.May,
            RfcReference = "RFC 9110 §14.2",
            PayloadFactory = ctx => MakeRequest(
                $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nRange: bytes=abc-xyz\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "200 or 416",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Warn : TestVerdict.Fail;
                    // Server ignored invalid Range — returned full content
                    if (response.StatusCode is >= 200 and < 300 && response.StatusCode != 206)
                        return TestVerdict.Pass;
                    // Server explicitly rejected invalid Range
                    if (response.StatusCode == 416)
                        return TestVerdict.Pass;
                    return TestVerdict.Warn;
                }
            }
        };

        yield return new TestCase
        {
            Id = "COMP-IUS-NO-DATE",
            Description = "If-Unmodified-Since must be ignored if the resource has no modification date",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9110 §13.1.4",
            // The date is far in the future, so 2xx is also right for a resource that has a modification date.
            PayloadFactory = ctx => MakeRequest(
                $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nIf-Unmodified-Since: Thu, 31 Dec 2099 23:59:59 GMT\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                ExpectedStatus = StatusCodeRange.Range2xx
            }
        };

        // ── Unrecognized Accept value ───────────────────────────────
        yield return new TestCase
        {
            Id = "COMP-ACCEPT-NONSENSE",
            Description = "Unrecognized Accept value — server may return 406 or default representation",
            Category = TestCategory.Compliance,
            Scored = false,
            RfcLevel = RfcLevel.May,
            RfcReference = "RFC 9110 §12.5.1",
            PayloadFactory = ctx => MakeRequest(
                $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nAccept: application/x-nonsense\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "406 or 2xx",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Warn : TestVerdict.Fail;
                    // RFC 9110 §12.4.1: the server "can either honor the header field by sending a 406 (Not Acceptable) response or
                    // disregard the header field". Neither is preferred.
                    if (response.StatusCode is 406 or >= 200 and < 300)
                        return TestVerdict.Pass;
                    return TestVerdict.Fail;
                }
            },
            BehavioralAnalyzer = response =>
            {
                if (response is null) return null;
                if (response.StatusCode == 406)
                    return "Server enforces Accept negotiation — returned 406";
                if (response.StatusCode is >= 200 and < 300)
                    return "Server ignored unrecognized Accept — returned default representation";
                return null;
            }
        };

        // ── Unsupported Content-Type on POST ────────────────────────
        yield return new TestCase
        {
            Id = "COMP-POST-UNSUPPORTED-CT",
            Description = "POST with unrecognized Content-Type — server may return 415",
            Category = TestCategory.Compliance,
            Scored = false,
            RfcLevel = RfcLevel.May,
            RfcReference = "RFC 9110 §15.5.16",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: 5\r\nContent-Type: application/x-nonsense\r\n\r\nhello"),
            Expected = new ExpectedBehavior
            {
                Description = "415 or 2xx",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Warn : TestVerdict.Fail;
                    if (response.StatusCode == 415)
                        return TestVerdict.Pass;
                    if (response.StatusCode is >= 200 and < 300)
                        return TestVerdict.Pass;
                    return TestVerdict.Warn;
                }
            },
            BehavioralAnalyzer = response =>
            {
                if (response is null) return null;
                if (response.StatusCode == 415)
                    return "Server enforces Content-Type validation — returned 415";
                if (response.StatusCode is >= 200 and < 300)
                    return "Server accepted unknown Content-Type";
                return null;
            }
        };

        // ── RFC 9110/9112 gap tests ─────────────────────────────────
        // The "-ECHO" tests send the request to /echo so that an accepting server's
        // handling of the field is visible: RFC 9112/9110 allow "reject OR sanitize"
        // for these constructs, and only the echo shows which one happened. They use GET: every server
        // whose /echo works for POST also echoes GET, and Caddy's static /echo answers POST with 405.

        yield return new TestCase
        {
            Id = "COMP-OBS-FOLD-ECHO",
            Description = "Obs-fold must be rejected with 400 or replaced with SP before the value is used (checked via /echo)",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9112 §5.2",
            PayloadFactory = ctx => MakeRequest(
                $"GET /echo HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nX-Probe-Marker: {EchoMarker}\r\nX-Folded: first\r\n second\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "400 (pass), unfolded to \"first second\" (warn)",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return TestVerdict.Fail;
                    if (response.StatusCode == 400)
                        return TestVerdict.Pass;
                    if (response.StatusCode is < 200 or >= 300)
                        return TestVerdict.Fail;
                    return ClassifyObsFoldEcho(response) == EchoOutcome.Violation
                        ? TestVerdict.Fail
                        : TestVerdict.Warn;
                }
            },
            BehavioralAnalyzer = response =>
            {
                if (response is null || response.StatusCode is < 200 or >= 300) return null;
                var values = EchoValues(response, "X-Folded");
                var body = GetEffectiveBody(response);
                return ClassifyObsFoldEcho(response) switch
                {
                    EchoOutcome.Sanitized => $"Unfolded with SP: X-Folded = \"{values[0]}\"",
                    EchoOutcome.Unverifiable => "Static response — cannot see how the folded line was handled",
                    EchoOutcome.Dropped => "Accepted, but X-Folded is missing from the echo",
                    _ when body.Contains("first\r\n second", StringComparison.Ordinal)
                        || body.Contains("first\n second", StringComparison.Ordinal)
                        => "Accepted; the raw obs-fold (line break included) reached the application",
                    _ => DescribeEchoMismatch(response, "X-Folded", "second")
                };
            }
        };

        yield return new TestCase
        {
            Id = "COMP-WHITESPACE-BEFORE-HEADERS-ECHO",
            Description = "A whitespace-preceded line after the request-line must be rejected or ignored, never processed as a field (checked via /echo)",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9112 §2.2",
            PayloadFactory = ctx => MakeRequest(
                $"GET /echo HTTP/1.1\r\n X-Injected: yes\r\nHost: {ctx.HostHeader}\r\nX-Probe-Marker: {EchoMarker}\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "400 or close (pass), line ignored (warn), line processed (fail)",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Pass : TestVerdict.Fail;
                    if (response.StatusCode == 400)
                        return TestVerdict.Pass;
                    if (response.StatusCode is < 200 or >= 300)
                        return TestVerdict.Fail;
                    // Any trace of the whitespace-preceded line in the echo means it was processed.
                    return GetEffectiveBody(response).Contains("X-Injected", StringComparison.OrdinalIgnoreCase)
                        ? TestVerdict.Fail
                        : TestVerdict.Warn;
                }
            },
            BehavioralAnalyzer = response =>
            {
                if (response is null || response.StatusCode is < 200 or >= 300) return null;
                var body = GetEffectiveBody(response);
                if (body.Contains("X-Injected", StringComparison.OrdinalIgnoreCase))
                    return "Whitespace-preceded line was processed as a header field (X-Injected reached the application)";
                return IsEchoBody(body)
                    ? "Whitespace-preceded line was ignored"
                    : "Static response — accepted; cannot see whether the line was processed";
            }
        };

        yield return new TestCase
        {
            Id = "COMP-NUL-IN-VALUE-ECHO",
            Description = "NUL in a field value must be rejected or replaced with SP before further processing (checked via /echo)",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9110 §5.5",
            PayloadFactory = ctx => MakeRequest(
                $"GET /echo HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nX-Probe-Marker: {EchoMarker}\r\nX-Nul: a\0b\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "400 or close (pass), replaced with SP (warn), NUL passed through (fail)",
                CustomValidator = (response, state) => ValidateControlCharEcho(response, state, "X-Nul", '\0'),
            },
            BehavioralAnalyzer = response => AnalyzeControlCharEcho(response, "X-Nul", '\0', "NUL")
        };

        yield return new TestCase
        {
            Id = "COMP-BARE-CR-IN-VALUE-ECHO",
            Description = "Bare CR in a field value must be treated as invalid or replaced with SP (checked via /echo)",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9112 §2.2",
            PayloadFactory = ctx => MakeRequest(
                $"GET /echo HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nX-Probe-Marker: {EchoMarker}\r\nX-Cr: a\rb\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "400 or close (pass), replaced with SP (warn), CR passed through (fail)",
                CustomValidator = (response, state) => ValidateControlCharEcho(response, state, "X-Cr", '\r'),
            },
            BehavioralAnalyzer = response => AnalyzeControlCharEcho(response, "X-Cr", '\r', "bare CR")
        };

        yield return new TestCase
        {
            Id = "COMP-EMPTY-VALUE-ECHO",
            Description = "A field with an empty value must not swallow the field line behind it (checked via /echo)",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9110 §5.5",
            PayloadFactory = ctx => MakeRequest(
                $"GET /echo HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nX-Probe-Marker: {EchoMarker}\r\nX-Empty:\r\nX-After: kept\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "2xx + both fields (pass); X-Empty not shown or no echo (warn); X-After lost (fail)",
                CustomValidator = (response, _) =>
                {
                    if (response is null || response.StatusCode is < 200 or >= 300)
                        return TestVerdict.Fail;
                    if (EchoValues(response, "X-Probe-Marker").Count == 0)
                        return TestVerdict.Warn;
                    if (EchoValues(response, "X-After") is not ["kept"])
                        return TestVerdict.Fail;
                    return EchoValues(response, "X-Empty") switch
                    {
                        [""] => TestVerdict.Pass,
                        [] => TestVerdict.Warn,
                        _ => TestVerdict.Fail
                    };
                }
            },
            BehavioralAnalyzer = response =>
            {
                if (response is null || response.StatusCode is < 200 or >= 300) return null;
                if (EchoValues(response, "X-Probe-Marker").Count == 0) return NoFieldNamesNote;
                if (EchoValues(response, "X-Empty") is not ([] or [""])) return DescribeEchoMismatch(response, "X-Empty", null);
                if (EchoValues(response, "X-After") is not ["kept"]) return "The application did not get X-After as it was sent";
                return EchoValues(response, "X-Empty").Count > 0 ? null : "The application did not see X-Empty";
            }
        };

        yield return new TestCase
        {
            Id = "COMP-REPEATED-FIELD-ECHO",
            Description = "Both lines of a repeated list field must reach the application (checked via /echo)",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9110 §5.2",
            PayloadFactory = ctx => MakeRequest(
                $"GET /echo HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nX-Probe-Marker: {EchoMarker}\r\nAccept: text/html\r\nAccept: text/plain\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "2xx + both values in order, as a list (pass); Accept not shown or no echo (warn); a value lost (fail)",
                CustomValidator = (response, _) =>
                {
                    if (response is null || response.StatusCode is < 200 or >= 300)
                        return TestVerdict.Fail;
                    // One line with both values or two lines: the combined field value is the same.
                    var accept = string.Join(", ", EchoValues(response, "Accept"));
                    if (accept.Length == 0)
                        return TestVerdict.Warn;
                    var html = accept.IndexOf("text/html", StringComparison.Ordinal);
                    var plain = accept.IndexOf("text/plain", StringComparison.Ordinal);
                    return html >= 0 && plain > html && accept[html..plain].Contains(',')
                        ? TestVerdict.Pass
                        : TestVerdict.Fail;
                }
            },
            BehavioralAnalyzer = response =>
            {
                if (response is null || response.StatusCode is < 200 or >= 300) return null;
                if (EchoValues(response, "X-Probe-Marker").Count == 0) return NoFieldNamesNote;
                var accept = string.Join(", ", EchoValues(response, "Accept"));
                return accept.Length > 0 ? $"The application saw Accept = \"{accept}\"" : "The application did not see Accept";
            }
        };

        yield return new TestCase
        {
            Id = "COMP-OWS-TRIM-ECHO",
            Description = "Whitespace around a field value must be left out of the value (checked via /echo)",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9110 §5.5",
            PayloadFactory = ctx => MakeRequest(
                $"GET /echo HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nX-Probe-Marker: {EchoMarker}\r\nX-Ows:  \t v1 \t \r\nX-After: kept\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "2xx + the bare value (pass); X-Ows not shown or no echo (warn); whitespace kept (fail)",
                CustomValidator = (response, _) =>
                {
                    if (response is null || response.StatusCode is < 200 or >= 300)
                        return TestVerdict.Fail;
                    return GetEchoedOwsValue(response) switch
                    {
                        null => TestVerdict.Warn,
                        "v1" => TestVerdict.Pass,
                        _ => TestVerdict.Fail
                    };
                }
            },
            BehavioralAnalyzer = response =>
            {
                if (response is null || response.StatusCode is < 200 or >= 300) return null;
                if (EchoValues(response, "X-Probe-Marker").Count == 0) return NoFieldNamesNote;
                return GetEchoedOwsValue(response) is { } value
                    ? $"The application saw X-Ows = \"{value.Replace("\t", "\\t")}\""
                    : "The application did not see X-Ows";
            }
        };

        yield return new TestCase
        {
            Id = "COMP-HTTP10-NO-CHUNKED-RESPONSE",
            Description = "Response to an HTTP/1.0 request must not use Transfer-Encoding",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9112 §6.1",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.0\r\nHost: {ctx.HostHeader}\r\nContent-Length: 5\r\n\r\nhello"),
            Expected = new ExpectedBehavior
            {
                Description = "no Transfer-Encoding in the response",
                CustomValidator = (response, state) =>
                {
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Warn : TestVerdict.Fail;
                    return response.Headers.ContainsKey("Transfer-Encoding")
                        ? TestVerdict.Fail
                        : TestVerdict.Pass;
                }
            },
            BehavioralAnalyzer = response =>
            {
                if (response is null) return null;
                if (response.Headers.TryGetValue("Transfer-Encoding", out var te))
                    return $"Sent Transfer-Encoding: {te} to an HTTP/1.0 client";
                if (response.Headers.ContainsKey("Content-Length"))
                    return "Length-delimited response (Content-Length)";
                return "Close-delimited response";
            }
        };

        yield return new TestCase
        {
            Id = "COMP-CONNECTION-CLOSE-PIPELINED",
            Description = "After a request with Connection: close, the server must not process a pipelined request on that connection",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9112 §9.6",
            PayloadFactory = ctx => MakeRequest(
                $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nConnection: close\r\n\r\n" +
                $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nX-After-Close: 1\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                BytesAfterRequest = true,
                Description = "one 2xx response, then close",
                CustomValidator = (response, state) =>
                {
                    // A server that closes with the second request unread can reset the connection
                    // and erase its own response (RFC 9112 §9.6) — not the violation tested here.
                    if (response is null)
                        return state == ConnectionState.ClosedByServer ? TestVerdict.Warn : TestVerdict.Fail;
                    if (CountStatusLines(response.RawResponse) >= 2)
                        return TestVerdict.Fail;
                    if (response.StatusCode is < 200 or >= 300)
                        return TestVerdict.Fail;
                    return state == ConnectionState.ClosedByServer ? TestVerdict.Pass : TestVerdict.Fail;
                }
            },
            BehavioralAnalyzer = response =>
            {
                if (response is null) return "No response read — connection closed (possibly reset before the response was read)";
                var lines = CountStatusLines(response.RawResponse);
                return lines >= 2
                    ? $"Processed the pipelined request after Connection: close ({lines} responses)"
                    : null;
            }
        };

        yield return new TestCase
        {
            Id = "COMP-EXPECT-100-NO-WAIT",
            Description = "With Expect: 100-continue, the server must answer (100 or a final status) without waiting for the body",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9110 §10.1.1",
            PayloadFactory = ctx => MakeRequest(
                $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: 5\r\nExpect: 100-continue\r\n\r\n"),
            Expected = new ExpectedBehavior
            {
                Description = "100 Continue or a final status before the body is sent; 408 (fail)",
                CustomValidator = (response, state) =>
                {
                    // The body is never sent: a server that waits for it says nothing, or 408 when its patience ends.
                    if (response is null or { StatusCode: 408 })
                        return TestVerdict.Fail;
                    return TestVerdict.Pass;
                }
            },
            BehavioralAnalyzer = response =>
            {
                return response?.StatusCode switch
                {
                    null => "No response while the body was withheld",
                    100 => "Sent 100 Continue before the body",
                    408 => "Waited for the body until its own timeout (408)",
                    var status => $"Sent final status {status} before the body"
                };
            }
        };

    }

    public static IEnumerable<SequenceTestCase> GetSequenceTestCases()
    {
        yield return new SequenceTestCase
        {
            Id = "COMP-HEAD-CL-MATCHES-GET",
            Description = "Content-Length in a HEAD response, if sent, must equal the length of the GET response content",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9110 §8.6",
            Expected = new ExpectedBehavior
            {
                Description = "HEAD Content-Length absent or equal to GET content length"
            },
            Steps =
            [
                new SequenceStep
                {
                    Label = "GET",
                    PayloadFactory = ctx => MakeRequest($"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n")
                },
                new SequenceStep
                {
                    Label = "HEAD",
                    PayloadFactory = ctx => MakeRequest($"HEAD / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n")
                }
            ],
            Validator = steps =>
            {
                var get = steps[0].Response;
                if (get is null || get.StatusCode is < 200 or >= 300)
                    return TestVerdict.Fail;
                var head = steps[1].Response;
                // Closed after the GET, or HEAD not answered with 2xx: nothing to compare
                // (HEAD support itself is scored by COMP-HEAD-NO-BODY).
                if (!steps[1].Executed || head is null || head.StatusCode is < 200 or >= 300)
                    return TestVerdict.Warn;
                if (!TryGetContentLength(head, out var headLength))
                    return TestVerdict.Pass;
                var getLength = GetContentOctets(get);
                if (getLength is null)
                    return TestVerdict.Warn;
                return headLength == getLength ? TestVerdict.Pass : TestVerdict.Fail;
            },
            BehavioralAnalyzer = steps =>
            {
                var get = steps[0].Response;
                var head = steps[1].Response;
                if (!steps[1].Executed) return "Connection closed after the GET — HEAD not sent";
                if (get is null || head is null) return null;
                if (head.StatusCode is < 200 or >= 300) return $"HEAD answered {head.StatusCode} — nothing to compare";
                var getLength = GetContentOctets(get);
                if (!TryGetContentLength(head, out var headLength))
                    return $"HEAD omitted Content-Length (GET content: {getLength?.ToString() ?? "unknown"} octets)";
                return headLength == getLength
                    ? $"HEAD Content-Length {headLength} matches GET"
                    : $"HEAD Content-Length {headLength}, but GET content is {getLength?.ToString() ?? "unknown"} octets";
            }
        };

        yield return new SequenceTestCase
        {
            Id = "COMP-304-CONTENT-LENGTH",
            Description = "Content-Length in a 304 response, if sent, must equal the length of the 200 response content",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9110 §8.6",
            Expected = new ExpectedBehavior
            {
                Description = "304 without Content-Length, or with that of the 200 (pass); no 304 to look at (warn)"
            },
            Steps =
            [
                new SequenceStep
                {
                    Label = "GET",
                    PayloadFactory = ctx => MakeRequest($"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n")
                },
                new SequenceStep
                {
                    Label = "Conditional GET (If-None-Match with the ETag, or * if there is none)",
                    DynamicPayloadFactory = (ctx, previousSteps) =>
                    {
                        var etag = previousSteps[0].Response?.Headers.TryGetValue("ETag", out var value) == true ? value : "*";
                        return MakeRequest($"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nIf-None-Match: {etag}\r\n\r\n");
                    }
                }
            ],
            Validator = steps =>
            {
                if (steps[0].Response is not { StatusCode: >= 200 and < 300 } full)
                    return TestVerdict.Fail;
                // Conditional requests are optional, and a server may close after the first response.
                if (steps[1].Response is not { StatusCode: 304 } notModified)
                    return steps[1].ConnectionState == ConnectionState.TimedOut ? TestVerdict.Fail : TestVerdict.Warn;
                if (!notModified.Headers.ContainsKey("Content-Length"))
                    return TestVerdict.Pass;
                if (!TryGetContentLength(notModified, out var length))
                    return TestVerdict.Fail;
                if (GetContentOctets(full) is not { } fullLength)
                    return TestVerdict.Warn;
                return length == fullLength ? TestVerdict.Pass : TestVerdict.Fail;
            },
            BehavioralAnalyzer = steps =>
            {
                if (steps[0].Response is not { StatusCode: >= 200 and < 300 })
                    return steps[0].Response is { } first ? $"The first GET was answered with {first.StatusCode}" : "No answer to the first GET";
                if (!steps[1].Executed) return "Connection closed after the first response — conditional GET not sent";
                if (steps[1].Response is not { } response) return "No answer to the conditional GET";
                if (response.StatusCode != 304) return $"Conditional GET answered {response.StatusCode} — no 304 to look at";
                return response.Headers.TryGetValue("Content-Length", out var length)
                    ? $"304 has Content-Length {length}; the 200 has {GetContentOctets(steps[0].Response!)?.ToString() ?? "an unknown number of"} octets of content"
                    : "304 without Content-Length";
            }
        };

        yield return new SequenceTestCase
        {
            Id = "COMP-SPLIT-HEADER-SECTION",
            Description = "A valid request must be accepted when its header section arrives in two TCP segments",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9110 §2.4",
            Expected = new ExpectedBehavior
            {
                Description = "2xx, as for the same request in one piece"
            },
            Steps =
            [
                new SequenceStep
                {
                    Label = "GET, split between CR and LF",
                    SendPartsFactory = ctx =>
                    [
                        new SequenceSendPart
                        {
                            Label = "ends with the CR of the Host line",
                            PayloadFactory = _ => MakeRequest($"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r"),
                            DelayAfter = TimeSpan.FromMilliseconds(100)
                        },
                        new SequenceSendPart
                        {
                            Label = "LF, then CR LF",
                            PayloadFactory = _ => MakeRequest("\n\r\n")
                        }
                    ]
                }
            ],
            Validator = steps =>
                steps[0].Response is { StatusCode: >= 200 and < 300 } response && CountStatusLines(response.RawResponse) == 1
                    ? TestVerdict.Pass
                    : TestVerdict.Fail
        };

        // A sequence, although it is one step: the answer to the garbage is a second final response and no fault here.
        yield return new SequenceTestCase
        {
            Id = "COMP-PIPELINE-BAD-SECOND",
            Description = "A valid POST must get its own answer first, even with garbage behind it in the same write",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9112 §9.3.2",
            Expected = new ExpectedBehavior
            {
                Description = "2xx + echo first, then anything (pass); close without an answer (warn)"
            },
            Steps =
            [
                new SequenceStep
                {
                    Label = "POST, and garbage behind its body",
                    PayloadFactory = ctx => MakeRequest(
                        $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: 5\r\n\r\nhello???\r\n\r\n")
                }
            ],
            Validator = steps =>
            {
                // Closing with the garbage unread resets the connection, which can destroy the answer (RFC 9112 §9.6).
                if (steps[0].Response is not { } response)
                    return steps[0].ConnectionState == ConnectionState.ClosedByServer ? TestVerdict.Warn : TestVerdict.Fail;
                if (response.StatusCode is < 200 or >= 300)
                    return TestVerdict.Fail;
                var body = GetFirstContent(response);
                return body == "hello" || IsStaticResponse(body) ? TestVerdict.Pass : TestVerdict.Fail;
            },
            BehavioralAnalyzer = steps =>
            {
                if (steps[0].Response is not { } response)
                    return steps[0].ConnectionState == ConnectionState.ClosedByServer
                        ? "Closed, and no answer was read (a reset can destroy it)"
                        : "No answer, and the connection stayed open";
                if (response.StatusCode is < 200 or >= 300) return $"The valid POST was answered with {response.StatusCode}";
                var body = GetFirstContent(response);
                if (body != "hello" && !IsStaticResponse(body)) return "Answered the POST, but not with its body";
                return CountStatusLines(response.RawResponse) > 1 ? "Answered the POST, then the garbage" : "Answered the POST";
            }
        };

        yield return new SequenceTestCase
        {
            Id = "COMP-UPGRADE-PIPELINE",
            Description = "A request pipelined behind an ignored Upgrade offer must still be answered",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9112 §9.3.2",
            Expected = new ExpectedBehavior
            {
                Description = "all requests answered in order (pass); close, no pipelining at all, or too slow (warn); a request skipped (fail)"
            },
            Steps =
            [
                new SequenceStep
                {
                    Label = "Control: two GETs in one write",
                    PayloadFactory = ctx => MakeRequest(
                        $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n" +
                        $"GET /echo HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nX-Seq: control-second\r\n\r\n")
                },
                new SequenceStep
                {
                    Label = "The same, but the first GET offers an Upgrade",
                    PayloadFactory = ctx => MakeRequest(
                        $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nConnection: Upgrade\r\nUpgrade: made-up/1.0\r\n\r\n" +
                        $"GET /echo HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nX-Seq: behind-offer\r\n\r\n")
                },
                new SequenceStep
                {
                    // The pause collects the answers of a server that is slow, but skips nothing.
                    Label = "Last GET",
                    SendPartsFactory = ctx =>
                    [
                        new SequenceSendPart
                        {
                            PayloadFactory = _ => MakeRequest(
                                $"GET /echo HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nX-Seq: last-one\r\n\r\n"),
                            DelayAfter = TimeSpan.FromMilliseconds(500)
                        }
                    ]
                }
            ],
            Validator = steps => JudgeUpgradePipeline(steps).Verdict,
            BehavioralAnalyzer = steps => JudgeUpgradePipeline(steps).Note
        };

        yield return new SequenceTestCase
        {
            Id = "COMP-UPGRADE-H2C-HTTP10",
            Description = "Upgrade in an HTTP/1.0 request must be ignored",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9110 §7.8",
            Expected = new ExpectedBehavior
            {
                Description = "2xx (pass); HTTP/1.0 refused also without the offer (warn); 101, or refused because of the offer (fail)"
            },
            Steps =
            [
                new SequenceStep
                {
                    Label = "Control: HTTP/1.0 GET without an offer",
                    PayloadFactory = ctx => MakeRequest($"GET / HTTP/1.0\r\nHost: {ctx.HostHeader}\r\n\r\n")
                },
                // WS-UPGRADE-HTTP10 needs a WebSocket endpoint to show anything; h2c needs none.
                new SequenceStep
                {
                    Label = "The same GET, but it offers h2c",
                    NewConnection = true,
                    PayloadFactory = ctx => MakeRequest(
                        $"GET / HTTP/1.0\r\nHost: {ctx.HostHeader}\r\nConnection: Upgrade, HTTP2-Settings\r\nUpgrade: h2c\r\n" +
                        "HTTP2-Settings: AAMAAABkAAQAoAAAAAIAAAAA\r\n\r\n")
                }
            ],
            Validator = steps => steps[1].Response?.StatusCode switch
            {
                101 => TestVerdict.Fail,
                >= 200 and < 300 => TestVerdict.Pass,
                // The control shows whether the server refuses the offer or HTTP/1.0.
                _ => steps[0].Response is { StatusCode: >= 200 and < 300 } ? TestVerdict.Fail : TestVerdict.Warn
            },
            BehavioralAnalyzer = steps => (steps[0].Response?.StatusCode, steps[1].Response?.StatusCode) switch
            {
                (_, 101) => "Switched an HTTP/1.0 connection to another protocol",
                (_, >= 200 and < 300) => null,
                (>= 200 and < 300 and var control, null) => $"Answered {control} without the offer, and nothing with it",
                (>= 200 and < 300 and var control, var offer) => $"Answered {control} without the offer, but {offer} with it",
                _ => "Refuses HTTP/1.0 also without the offer"
            }
        };

        yield return new SequenceTestCase
        {
            Id = "COMP-BARE-CR-IN-TARGET",
            Description = "Bare CR inside the request-target must be rejected or replaced with SP, not deleted or kept",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9112 §2.2",
            Expected = new ExpectedBehavior
            {
                Description = "400 or 301 (pass); CR deleted, or kept where a space is refused (fail); any other refusal, or no telling (warn)"
            },
            Steps =
            [
                new SequenceStep
                {
                    Label = "Control: a space inside the request-target",
                    PayloadFactory = ctx => MakeRequest(
                        $"GET /ec ho HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nX-Probe-Marker: {EchoMarker}\r\n\r\n")
                },
                // "/ec<CR>ho" reaches /echo, which returns the marker, only if the CR is deleted.
                new SequenceStep
                {
                    Label = "A bare CR in its place",
                    NewConnection = true,
                    PayloadFactory = ctx => MakeRequest(
                        $"GET /ec\rho HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nX-Probe-Marker: {EchoMarker}\r\n\r\n")
                }
            ],
            Validator = steps => JudgeBareCrInTarget(steps).Verdict,
            BehavioralAnalyzer = steps => JudgeBareCrInTarget(steps).Note
        };

        yield return new SequenceTestCase
        {
            Id = "COMP-EXPECT-CASE",
            Description = "Expect: 100-Continue with a capital C must be answered without waiting for the body",
            Category = TestCategory.Compliance,
            RfcReference = "RFC 9110 §10.1.1",
            Expected = new ExpectedBehavior
            {
                Description = "100 Continue or a final status before the body is sent; 408, or 417 for this spelling only (fail)"
            },
            Steps =
            [
                new SequenceStep
                {
                    Label = "Control: Expect: 100-continue, body withheld",
                    PayloadFactory = ctx => MakeRequest(
                        $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: 5\r\nExpect: 100-continue\r\n\r\n")
                },
                new SequenceStep
                {
                    Label = "The same with Expect: 100-Continue",
                    NewConnection = true,
                    PayloadFactory = ctx => MakeRequest(
                        $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: 5\r\nExpect: 100-Continue\r\n\r\n")
                }
            ],
            Validator = steps => steps[1].Response?.StatusCode switch
            {
                // The body is never sent. A server that waits for it says nothing, or 408 when its patience ends.
                null or 408 => TestVerdict.Fail,
                // It took the value for an unknown expectation. A server that answers 417 to both spellings supports none.
                417 when steps[0].Response is { StatusCode: 100 } => TestVerdict.Fail,
                _ => TestVerdict.Pass
            },
            BehavioralAnalyzer = steps => (steps[0].Response?.StatusCode, steps[1].Response?.StatusCode) switch
            {
                (_, 100) => "Sent 100 Continue before the body",
                (100, null or 408) => "Answers 100-continue with 100, but 100-Continue not at all",
                (100, 417) => "Answers 100-continue with 100, but takes 100-Continue for an unknown expectation (417)",
                (_, null or 408) => "No answer before the body, as with 100-continue",
                (_, var status) => $"Sent final status {status} before the body"
            }
        };

        // A sequence, although it is one step: the answer to the garbage is a second final response and no fault here.
    }

    private static (TestVerdict Verdict, string? Note) JudgeBareCrInTarget(IReadOnlyList<StepResult> steps)
    {
        if (steps[1].Response is not { } response)
            return steps[1].ConnectionState == ConnectionState.ClosedByServer
                ? (TestVerdict.Warn, "Closed without an answer")
                : (TestVerdict.Fail, "No answer");
        // The two answers that RFC 9112 §3.2 recommends for an invalid request-line.
        if (response.StatusCode is 400 or 301)
            return (TestVerdict.Pass, null);
        if (response.StatusCode is >= 200 and < 300 && IsEchoBody(GetEffectiveBody(response)))
            return (TestVerdict.Fail, "Deleted the CR and served /echo");
        if (response.StatusCode is (>= 200 and < 300) or 404)
        {
            // It went on with the request-line, so it must have replaced the CR with SP. Then SP itself gets the same answer.
            var control = steps[0];
            var spaceRefused = control.Response is { } answer
                ? answer.StatusCode is >= 400 and not 404
                : control.ConnectionState == ConnectionState.ClosedByServer;
            return spaceRefused
                ? (TestVerdict.Fail, $"Took the CR as a part of the target ({response.StatusCode}); refuses a space in its place ({control.Response?.StatusCode.ToString() ?? "close"})")
                : (TestVerdict.Warn, "Accepted the request-line, but did not reach /echo");
        }
        // Any other refusal considers the request-line invalid as well.
        return response.StatusCode is (>= 300 and < 500) or 501 or 505
            ? (TestVerdict.Warn, $"Refused with {response.StatusCode}, not with 400 or 301")
            : (TestVerdict.Fail, null);
    }

    /// <summary>
    /// Requests 2, 4 and 5 of COMP-UPGRADE-PIPELINE ask for /echo and carry a value of their own, so the answers show which
    /// of them were served. The step in which an answer arrives does not count: a slow server answers later.
    /// </summary>
    private static (TestVerdict Verdict, string Note) JudgeUpgradePipeline(IReadOnlyList<StepResult> steps)
    {
        var answers = string.Concat(steps.Select(s => s.Response?.RawResponse));
        var count = System.Text.RegularExpressions.Regex.Count(answers, @"HTTP/\d\.\d [2-5]\d\d");
        var control = answers.IndexOf("control-second", StringComparison.Ordinal);
        var behindOffer = answers.IndexOf("behind-offer", StringComparison.Ordinal);
        var last = answers.IndexOf("last-one", StringComparison.Ordinal);
        var closed = steps.Any(s => s.ConnectionState == ConnectionState.ClosedByServer);

        if (behindOffer >= 0)
        {
            if (control > behindOffer || last >= 0 && last < behindOffer)
                return (TestVerdict.Fail, "Answered in the wrong order");
            if (last >= 0)
                return (TestVerdict.Pass, "All five requests answered");
            // A close tells the client which requests were not served. That is no fault.
            if (closed)
                return (TestVerdict.Pass, "Both pairs answered, then the connection closed");
            return steps[2].Response is null
                ? (TestVerdict.Fail, "No answer to the last request")
                : (TestVerdict.Warn, "Too slow to judge");
        }

        if (last >= 0)
        {
            // The control lost its second request too, so the Upgrade is not the reason.
            if (control < 0)
                return (TestVerdict.Warn, "Does not answer the second of two pipelined requests, with or without the offer");
            return count >= 5
                ? (TestVerdict.Warn, "The request behind the offer got another answer than the echo")
                : (TestVerdict.Fail, "Skipped the request behind the offer and answered the next one");
        }

        if (closed)
            return (TestVerdict.Warn, $"Closed the connection after {count} of 5 answers");
        if (count == 0)
            return (TestVerdict.Fail, "No answer at all");
        if (control < 0)
            return count >= 5
                ? (TestVerdict.Pass, "Five answers, which do not show the requests they belong to")
                : (TestVerdict.Warn, "Cannot be judged — the answers do not show the requests they belong to");
        return steps[^1].Response is null
            ? (TestVerdict.Fail, "No answer to the request behind the offer")
            : (TestVerdict.Warn, "Too slow to judge");
    }

    private static TestVerdict ValidateAbsoluteForm(HttpResponse? response, ConnectionState state)
    {
        // RFC 9112 §3.2.2: "A server MUST accept the absolute-form in requests even though most
        // HTTP/1.1 clients will only send the absolute-form to a proxy."
        if (response is null)
            return TestVerdict.Fail;
        // The marker in the body shows the request reached /echo, so the absolute URI was parsed into
        // its path. A 2xx without it is a static or catch-all answer: accepted, but unverifiable.
        if (response.StatusCode is >= 200 and < 300)
            return GetEffectiveBody(response).Contains(AbsoluteFormMarker, StringComparison.Ordinal)
                ? TestVerdict.Pass
                : TestVerdict.Warn;
        if (response.StatusCode is >= 300 and < 400)
            return TestVerdict.Warn;
        // 404: the server has /echo, so the absolute URI was routed as an opaque path.
        return TestVerdict.Fail;
    }

    // ── RFC gap test helpers ───────────────────────────────────

    private enum EchoOutcome { Sanitized, Unverifiable, Dropped, Violation }

    // Sent as a header with every -ECHO request; only the echo handler copies it into the body.
    private const string EchoMarker = "echo-marker-5f1c";

    private const string NoFieldNamesNote = "Cannot be judged — the response does not show the header fields by name";

    /// <summary>
    /// True when the body is /echo output: it contains the marker header. Matching any "Name: Value" line instead
    /// would also accept a static fallback that prints request details (Glyph11's "Method: GET" / "Path: /echo").
    /// </summary>
    private static bool IsEchoBody(string body) => body.Contains(EchoMarker, StringComparison.Ordinal);

    /// <summary>
    /// Values the /echo endpoint reported for <paramref name="name"/>. Values keep embedded
    /// CR and NUL octets so the caller sees exactly what reached the application.
    /// </summary>
    private static List<string> EchoValues(HttpResponse response, string name)
    {
        var values = new List<string>();
        foreach (var raw in GetEffectiveBody(response).Split('\n'))
        {
            var line = raw.EndsWith('\r') ? raw[..^1] : raw;
            var colon = line.IndexOf(':');
            if (colon <= 0) continue;
            if (line[..colon].Trim().Equals(name, StringComparison.OrdinalIgnoreCase))
                values.Add(line[(colon + 1)..].Trim(' ', '\t'));
        }
        return values;
    }

    /// <summary>
    /// The value /echo reported for X-Ows, with the whitespace around it (EchoValues trims that away), but without the one
    /// SP that every echo handler writes behind the colon. Null when the field is not in the response.
    /// </summary>
    private static string? GetEchoedOwsValue(HttpResponse response)
    {
        const string name = "X-Ows:";
        var line = GetEffectiveBody(response).Split('\n').FirstOrDefault(l => l.StartsWith(name, StringComparison.OrdinalIgnoreCase));
        if (line is null)
            return null;
        var value = line[name.Length..].TrimEnd('\r');
        return value.StartsWith(' ') ? value[1..] : value;
    }

    private static EchoOutcome ClassifyObsFoldEcho(HttpResponse response)
    {
        var body = GetEffectiveBody(response);
        var values = EchoValues(response, "X-Folded");
        if (values.Count == 0)
        {
            // The continuation line surfacing on its own means the fold was not joined.
            if (body.Contains("second", StringComparison.Ordinal))
                return EchoOutcome.Violation;
            return IsEchoBody(body) ? EchoOutcome.Dropped : EchoOutcome.Unverifiable;
        }
        // RFC 9112 §5.2: each obs-fold is replaced with one or more SP octets.
        return values.Count == 1 && System.Text.RegularExpressions.Regex.IsMatch(values[0], "^first +second$")
            ? EchoOutcome.Sanitized
            : EchoOutcome.Violation;
    }

    /// <summary>
    /// RFC 9110 §5.5 / RFC 9112 §2.2: a CR or NUL in a field value must make the message invalid,
    /// or be replaced with SP before the value is used. The probe value is "a&lt;CTL&gt;b".
    /// </summary>
    private static EchoOutcome ClassifyControlCharEcho(HttpResponse response, string name, char control)
    {
        var values = EchoValues(response, name);
        if (values.Count == 0)
        {
            var body = GetEffectiveBody(response);
            if (!IsEchoBody(body))
                return EchoOutcome.Unverifiable;
            // An echo can print the value under another name. The raw octet in it still shows that the
            // application received the value unchanged.
            return body.Contains($"a{control}b", StringComparison.Ordinal) ? EchoOutcome.Violation : EchoOutcome.Dropped;
        }
        // "a b" = replaced with SP. Anything else — the raw octet, "ab" (stripped, which can join
        // tokens), or "a" (treated as a line break) — is neither rejection nor replacement.
        return values.Count == 1 && values[0] == "a b" ? EchoOutcome.Sanitized : EchoOutcome.Violation;
    }

    private static TestVerdict ValidateControlCharEcho(HttpResponse? response, ConnectionState state, string name, char control)
    {
        if (response is null)
            return state == ConnectionState.ClosedByServer ? TestVerdict.Pass : TestVerdict.Fail;
        if (response.StatusCode == 400)
            return TestVerdict.Pass;
        if (response.StatusCode is < 200 or >= 300)
            return TestVerdict.Fail;
        return ClassifyControlCharEcho(response, name, control) == EchoOutcome.Violation
            ? TestVerdict.Fail
            : TestVerdict.Warn;
    }

    private static string? AnalyzeControlCharEcho(HttpResponse? response, string name, char control, string what)
    {
        if (response is null || response.StatusCode is < 200 or >= 300) return null;
        return ClassifyControlCharEcho(response, name, control) switch
        {
            EchoOutcome.Sanitized => $"Replaced the {what} with SP",
            EchoOutcome.Unverifiable => $"Static response — cannot see how the {what} was handled",
            EchoOutcome.Dropped => $"Accepted, but {name} is missing from the echo",
            _ when EchoValues(response, name).Count == 0 => $"Accepted; the echo contains the {what}, but not under the name {name}",
            _ => DescribeEchoMismatch(response, name, null)
        };
    }

    private static string DescribeEchoMismatch(HttpResponse response, string name, string? strayMarker)
    {
        var values = EchoValues(response, name);
        if (values.Count == 0)
            return strayMarker is not null
                ? $"Accepted; the continuation line was not joined to {name} (\"{strayMarker}\" appears on its own)"
                : $"Accepted; {name} not found in the echo";
        var shown = string.Join(" | ", values.Select(v =>
            v.Replace("\0", "\\0").Replace("\r", "\\r").Replace("\t", "\\t")));
        return $"Accepted; the application saw {name} = \"{shown}\"";
    }

    private static bool TryGetContentLength(HttpResponse response, out long length)
    {
        length = 0;
        return response.Headers.TryGetValue("Content-Length", out var value)
            && long.TryParse(value.Trim(), System.Globalization.NumberStyles.None, null, out length);
    }

    /// <summary>Octets of content in a GET response: its Content-Length, or the decoded chunked body.</summary>
    private static long? GetContentOctets(HttpResponse response)
    {
        if (TryGetContentLength(response, out var length))
            return length;
        if (response.Headers.TryGetValue("Transfer-Encoding", out var te)
            && te.Contains("chunked", StringComparison.OrdinalIgnoreCase))
            return TryDecodeChunked(response.Body ?? "") is { } decoded ? Encoding.ASCII.GetByteCount(decoded) : null;
        return null;
    }

    /// <summary>
    /// What the echo shows behind the "hello" that the client sent, or null. Such octets come from the server itself,
    /// for example from what its buffer held before.
    /// </summary>
    private static string? UnsentOctets(HttpResponse response)
    {
        var body = GetEffectiveBody(response).TrimEnd('\r', '\n');
        return body.Length > 5 && body.StartsWith("hello", StringComparison.Ordinal)
            ? string.Concat(body.Skip(5).Take(40).Select(c => char.IsControl(c) ? $"\\x{(int)c:x2}" : c.ToString()))
            : null;
    }

    /// <summary>True when the response ends before its framing says so: some of the Content-Length octets or the last chunk are missing.</summary>
    private static bool IsCutOff(HttpResponse response)
    {
        var body = response.Body ?? "";
        if (response.Headers.TryGetValue("Transfer-Encoding", out var te)
            && te.Contains("chunked", StringComparison.OrdinalIgnoreCase))
            return !System.Text.RegularExpressions.Regex.IsMatch(body, @"(^|\r\n)0+[ \t]*(;[^\r\n]*)?\r\n");
        return TryGetContentLength(response, out var length) && body.Length < length;
    }

    /// <summary>
    /// Counts HTTP status lines ("HTTP/x.y NNN") in a raw read buffer. Not anchored to line starts:
    /// a second response can follow a body that has no trailing newline. Echoed request lines
    /// ("GET / HTTP/1.1") do not match because no status code follows the version.
    /// </summary>
    private static int CountStatusLines(string? raw) =>
        string.IsNullOrEmpty(raw)
            ? 0
            : System.Text.RegularExpressions.Regex.Count(raw, @"HTTP/\d\.\d \d{3}");

    // ── Echo verification helpers ──────────────────────────────

    private static bool IsStaticResponse(string body) => body == "OK";

    /// <summary>
    /// Extracts the effective body from a response, decoding chunked TE if present.
    /// </summary>
    private static string GetEffectiveBody(HttpResponse response)
    {
        var raw = response.Body ?? "";

        if (response.Headers.TryGetValue("Transfer-Encoding", out var te) &&
            te.Contains("chunked", StringComparison.OrdinalIgnoreCase))
        {
            var decoded = TryDecodeChunked(raw);
            if (decoded is not null)
                return decoded;
        }

        return raw.TrimEnd('\r', '\n');
    }

    /// <summary>The content of the first response in the read buffer, without a second response behind it.</summary>
    private static string GetFirstContent(HttpResponse response)
    {
        var body = GetEffectiveBody(response);
        return TryGetContentLength(response, out var length) && length < body.Length ? body[..(int)length] : body;
    }

    private static string? TryDecodeChunked(string raw)
    {
        var sb = new StringBuilder();
        var pos = 0;

        while (pos < raw.Length)
        {
            var lineEnd = raw.IndexOf("\r\n", pos, StringComparison.Ordinal);
            if (lineEnd < 0) return null;

            var sizeLine = raw[pos..lineEnd];
            var semiIdx = sizeLine.IndexOf(';');
            if (semiIdx >= 0) sizeLine = sizeLine[..semiIdx];
            sizeLine = sizeLine.Trim();

            if (!int.TryParse(sizeLine, System.Globalization.NumberStyles.HexNumber, null, out var chunkSize))
                return null;

            if (chunkSize == 0)
                break;

            var dataStart = lineEnd + 2;
            var dataEnd = dataStart + chunkSize;
            if (dataEnd > raw.Length) return null;

            sb.Append(raw[dataStart..dataEnd]);

            // Skip past chunk data + CRLF
            pos = dataEnd;
            if (pos + 2 <= raw.Length && raw[pos] == '\r' && raw[pos + 1] == '\n')
                pos += 2;
            else if (pos < raw.Length)
                pos++;
        }

        return sb.ToString();
    }

    internal static Func<HttpResponse?, string?> EchoAnalyzer(string expectedBody)
    {
        return response =>
        {
            if (response is null || response.StatusCode is < 200 or >= 300) return null;
            var body = GetEffectiveBody(response);
            if (IsStaticResponse(body)) return "Static response — server does not echo POST body";
            if (body == expectedBody) return "Echoed correctly";
            if (body.Length == 0) return "Empty body — server did not echo";
            return $"Echo mismatch: expected \"{expectedBody}\", got \"{(body.Length > 40 ? body[..40] + "..." : body)}\"";
        };
    }

    internal static Func<HttpResponse?, ConnectionState, TestVerdict> EchoValidator(string expectedBody)
    {
        return (response, state) =>
        {
            if (response is null)
                return TestVerdict.Fail;
            if (response.StatusCode is < 200 or >= 300)
                return TestVerdict.Fail;
            var body = GetEffectiveBody(response);
            if (body == expectedBody) return TestVerdict.Pass;
            if (IsStaticResponse(body)) return TestVerdict.Pass;
            return TestVerdict.Fail;
        };
    }

    private static byte[] MakeRequest(string request) => Encoding.ASCII.GetBytes(request);
}
