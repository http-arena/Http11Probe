using System.Text;
using Http11Probe.Client;

namespace Http11Probe.TestCases.Suites;

public static class CapabilitiesSuite
{
    private static byte[] MakeRequest(string raw) => Encoding.ASCII.GetBytes(raw);

    private static string? GetHeader(StepResult step, string headerName)
    {
        if (step.Response?.Headers is null) return null;
        foreach (var kv in step.Response.Headers)
        {
            if (string.Equals(kv.Key, headerName, StringComparison.OrdinalIgnoreCase))
                return kv.Value;
        }
        return null;
    }

    public static IEnumerable<SequenceTestCase> GetSequenceTestCases()
    {
        // ── CAP-ETAG-304 ──────────────────────────────────────────────
        yield return new SequenceTestCase
        {
            Id = "CAP-ETAG-304",
            Description = "ETag conditional GET returns 304 Not Modified",
            Category = TestCategory.Capabilities,
            Scored = false,
            RfcLevel = RfcLevel.Should,
            RfcReference = "RFC 9110 §13.1.2",
            Expected = new ExpectedBehavior { Description = "304" },
            Steps =
            [
                new SequenceStep
                {
                    Label = "Initial GET (capture ETag)",
                    PayloadFactory = ctx => MakeRequest(
                        $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nConnection: keep-alive\r\n\r\n")
                },
                new SequenceStep
                {
                    Label = "Conditional GET (If-None-Match)",
                    DynamicPayloadFactory = (ctx, previousSteps) =>
                    {
                        var etag = GetHeader(previousSteps[0], "ETag") ?? "\"no-etag\"";
                        return MakeRequest(
                            $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nIf-None-Match: {etag}\r\n\r\n");
                    }
                }
            ],
            Validator = steps =>
            {
                var step1 = steps[0];
                var step2 = steps[1];

                if (!step1.Executed || step1.Response is null)
                    return TestVerdict.Error;

                if (step1.Response.StatusCode is < 200 or >= 300)
                    return TestVerdict.Error;

                var etag = GetHeader(step1, "ETag");
                if (etag is null)
                    return TestVerdict.Warn; // No ETag support

                if (!step2.Executed || step2.Response is null)
                    return TestVerdict.Warn; // Connection closed before step 2

                if (step2.Response.StatusCode == 304)
                    return TestVerdict.Pass;

                if (step2.Response.StatusCode is >= 200 and < 300)
                    return TestVerdict.Warn; // Server ignores If-None-Match

                return TestVerdict.Fail;
            },
            BehavioralAnalyzer = steps =>
            {
                var step1 = steps[0];
                if (!step1.Executed || step1.Response is null) return "Step 1 failed";
                var etag = GetHeader(step1, "ETag");
                if (etag is null) return "No ETag header in response";
                var step2 = steps[1];
                if (!step2.Executed || step2.Response is null) return "Connection closed before conditional request";
                return $"ETag: {etag} → {step2.Response.StatusCode}";
            }
        };

        // ── CAP-LAST-MODIFIED-304 ─────────────────────────────────────
        yield return new SequenceTestCase
        {
            Id = "CAP-LAST-MODIFIED-304",
            Description = "Last-Modified conditional GET returns 304 Not Modified",
            Category = TestCategory.Capabilities,
            Scored = false,
            RfcLevel = RfcLevel.Should,
            RfcReference = "RFC 9110 §13.1.3",
            Expected = new ExpectedBehavior { Description = "304" },
            Steps =
            [
                new SequenceStep
                {
                    Label = "Initial GET (capture Last-Modified)",
                    PayloadFactory = ctx => MakeRequest(
                        $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nConnection: keep-alive\r\n\r\n")
                },
                new SequenceStep
                {
                    Label = "Conditional GET (If-Modified-Since)",
                    DynamicPayloadFactory = (ctx, previousSteps) =>
                    {
                        var lm = GetHeader(previousSteps[0], "Last-Modified") ?? "Thu, 01 Jan 2099 00:00:00 GMT";
                        return MakeRequest(
                            $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nIf-Modified-Since: {lm}\r\n\r\n");
                    }
                }
            ],
            Validator = steps =>
            {
                var step1 = steps[0];
                var step2 = steps[1];

                if (!step1.Executed || step1.Response is null)
                    return TestVerdict.Error;

                if (step1.Response.StatusCode is < 200 or >= 300)
                    return TestVerdict.Error;

                var lm = GetHeader(step1, "Last-Modified");
                if (lm is null)
                    return TestVerdict.Warn; // No Last-Modified support

                if (!step2.Executed || step2.Response is null)
                    return TestVerdict.Warn;

                if (step2.Response.StatusCode == 304)
                    return TestVerdict.Pass;

                if (step2.Response.StatusCode is >= 200 and < 300)
                    return TestVerdict.Warn; // Server ignores If-Modified-Since

                return TestVerdict.Fail;
            },
            BehavioralAnalyzer = steps =>
            {
                var step1 = steps[0];
                if (!step1.Executed || step1.Response is null) return "Step 1 failed";
                var lm = GetHeader(step1, "Last-Modified");
                if (lm is null) return "No Last-Modified header in response";
                var step2 = steps[1];
                if (!step2.Executed || step2.Response is null) return "Connection closed before conditional request";
                return $"Last-Modified: {lm} → {step2.Response.StatusCode}";
            }
        };

        // ── CAP-ETAG-IN-304 ──────────────────────────────────────────
        yield return new SequenceTestCase
        {
            Id = "CAP-ETAG-IN-304",
            Description = "304 response includes ETag header",
            Category = TestCategory.Capabilities,
            Scored = false,
            RfcLevel = RfcLevel.Should,
            RfcReference = "RFC 9110 §15.4.5",
            Expected = new ExpectedBehavior { Description = "304 with ETag" },
            Steps =
            [
                new SequenceStep
                {
                    Label = "Initial GET (capture ETag)",
                    PayloadFactory = ctx => MakeRequest(
                        $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nConnection: keep-alive\r\n\r\n")
                },
                new SequenceStep
                {
                    Label = "Conditional GET (If-None-Match)",
                    DynamicPayloadFactory = (ctx, previousSteps) =>
                    {
                        var etag = GetHeader(previousSteps[0], "ETag") ?? "\"no-etag\"";
                        return MakeRequest(
                            $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nIf-None-Match: {etag}\r\n\r\n");
                    }
                }
            ],
            Validator = steps =>
            {
                var step1 = steps[0];
                var step2 = steps[1];

                if (!step1.Executed || step1.Response is null)
                    return TestVerdict.Error;

                if (step1.Response.StatusCode is < 200 or >= 300)
                    return TestVerdict.Error;

                var etag = GetHeader(step1, "ETag");
                if (etag is null)
                    return TestVerdict.Warn; // No ETag support at all

                if (!step2.Executed || step2.Response is null)
                    return TestVerdict.Warn;

                if (step2.Response.StatusCode != 304)
                    return TestVerdict.Warn; // No conditional support

                var etagIn304 = GetHeader(step2, "ETag");
                return etagIn304 is not null ? TestVerdict.Pass : TestVerdict.Warn;
            },
            BehavioralAnalyzer = steps =>
            {
                var step1 = steps[0];
                if (!step1.Executed || step1.Response is null) return "Step 1 failed";
                var etag = GetHeader(step1, "ETag");
                if (etag is null) return "No ETag support";
                var step2 = steps[1];
                if (!step2.Executed || step2.Response is null) return "Connection closed before conditional request";
                if (step2.Response.StatusCode != 304) return $"Step 2 returned {step2.Response.StatusCode} (no conditional support)";
                var etagIn304 = GetHeader(step2, "ETag");
                return etagIn304 is not null ? $"304 includes ETag: {etagIn304}" : "304 response missing ETag header";
            }
        };

        // ── CAP-INM-PRECEDENCE ────────────────────────────────────────
        yield return new SequenceTestCase
        {
            Id = "CAP-INM-PRECEDENCE",
            Description = "If-None-Match takes precedence over If-Modified-Since",
            Category = TestCategory.Capabilities,
            Scored = false,
            RfcLevel = RfcLevel.Should,
            RfcReference = "RFC 9110 §13.1.2",
            Expected = new ExpectedBehavior { Description = "304" },
            Steps =
            [
                new SequenceStep
                {
                    Label = "Initial GET (capture ETag)",
                    PayloadFactory = ctx => MakeRequest(
                        $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nConnection: keep-alive\r\n\r\n")
                },
                new SequenceStep
                {
                    Label = "Conditional GET (INM + stale IMS)",
                    DynamicPayloadFactory = (ctx, previousSteps) =>
                    {
                        var etag = GetHeader(previousSteps[0], "ETag") ?? "\"no-etag\"";
                        // Use epoch as IMS — far in the past, so IMS alone would NOT produce 304.
                        return MakeRequest(
                            $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nIf-None-Match: {etag}\r\nIf-Modified-Since: Thu, 01 Jan 1970 00:00:00 GMT\r\n\r\n");
                    }
                }
            ],
            Validator = steps =>
            {
                var step1 = steps[0];
                var step2 = steps[1];

                if (!step1.Executed || step1.Response is null)
                    return TestVerdict.Error;

                if (step1.Response.StatusCode is < 200 or >= 300)
                    return TestVerdict.Error;

                var etag = GetHeader(step1, "ETag");
                if (etag is null)
                    return TestVerdict.Warn; // No ETag support

                if (!step2.Executed || step2.Response is null)
                    return TestVerdict.Warn;

                if (step2.Response.StatusCode == 304)
                    return TestVerdict.Pass; // INM matched, IMS ignored

                if (step2.Response.StatusCode is >= 200 and < 300)
                    return TestVerdict.Warn; // Server used IMS (stale) and ignored INM

                return TestVerdict.Fail;
            },
            BehavioralAnalyzer = steps =>
            {
                var step1 = steps[0];
                if (!step1.Executed || step1.Response is null) return "Step 1 failed";
                var etag = GetHeader(step1, "ETag");
                if (etag is null) return "No ETag support";
                var step2 = steps[1];
                if (!step2.Executed || step2.Response is null) return "Connection closed before conditional request";
                if (step2.Response.StatusCode == 304) return "If-None-Match took precedence (correct)";
                if (step2.Response.StatusCode is >= 200 and < 300) return "If-Modified-Since took precedence (INM ignored)";
                return $"Unexpected: {step2.Response.StatusCode}";
            }
        };

        // ── CAP-INM-WILDCARD ──────────────────────────────────────────
        yield return new SequenceTestCase
        {
            Id = "CAP-INM-WILDCARD",
            Description = "If-None-Match: * on existing resource returns 304",
            Category = TestCategory.Capabilities,
            Scored = false,
            RfcLevel = RfcLevel.Should,
            RfcReference = "RFC 9110 §13.1.2",
            Expected = new ExpectedBehavior { Description = "304" },
            Steps =
            [
                new SequenceStep
                {
                    Label = "Initial GET (confirm 2xx)",
                    PayloadFactory = ctx => MakeRequest(
                        $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nConnection: keep-alive\r\n\r\n")
                },
                new SequenceStep
                {
                    Label = "Conditional GET (If-None-Match: *)",
                    PayloadFactory = ctx => MakeRequest(
                        $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nIf-None-Match: *\r\n\r\n")
                }
            ],
            Validator = steps =>
            {
                var step1 = steps[0];
                var step2 = steps[1];

                if (!step1.Executed || step1.Response is null)
                    return TestVerdict.Error;

                if (step1.Response.StatusCode is < 200 or >= 300)
                    return TestVerdict.Error;

                if (!step2.Executed || step2.Response is null)
                    return TestVerdict.Warn;

                if (step2.Response.StatusCode == 304)
                    return TestVerdict.Pass;

                if (step2.Response.StatusCode is >= 200 and < 300)
                    return TestVerdict.Warn; // Server ignores wildcard

                return TestVerdict.Fail;
            },
            BehavioralAnalyzer = steps =>
            {
                var step1 = steps[0];
                if (!step1.Executed || step1.Response is null) return "Step 1 failed";
                if (step1.Response.StatusCode is < 200 or >= 300) return $"Step 1: {step1.Response.StatusCode}";
                var step2 = steps[1];
                if (!step2.Executed || step2.Response is null) return "Connection closed before conditional request";
                if (step2.Response.StatusCode == 304) return "Wildcard If-None-Match recognized";
                if (step2.Response.StatusCode is >= 200 and < 300) return "Server ignores If-None-Match: *";
                return $"Unexpected: {step2.Response.StatusCode}";
            }
        };

        // ── CAP-IMS-FUTURE ──────────────────────────────────────────────
        yield return new SequenceTestCase
        {
            Id = "CAP-IMS-FUTURE",
            Description = "If-Modified-Since with a future date — the representation is not modified since then",
            Category = TestCategory.Capabilities,
            Scored = false,
            RfcLevel = RfcLevel.Should,
            RfcReference = "RFC 9110 §13.1.3",
            Expected = new ExpectedBehavior { Description = "304 (pass), 200 (warn)" },
            Steps =
            [
                new SequenceStep
                {
                    Label = "Initial GET (confirm 2xx)",
                    PayloadFactory = ctx => MakeRequest(
                        $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nConnection: keep-alive\r\n\r\n")
                },
                new SequenceStep
                {
                    Label = "Conditional GET (If-Modified-Since: future date)",
                    PayloadFactory = ctx => MakeRequest(
                        $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nIf-Modified-Since: Thu, 01 Jan 2099 00:00:00 GMT\r\n\r\n")
                }
            ],
            Validator = steps =>
            {
                var step1 = steps[0];
                var step2 = steps[1];

                if (!step1.Executed || step1.Response is null)
                    return TestVerdict.Error;

                if (step1.Response.StatusCode is < 200 or >= 300)
                    return TestVerdict.Error;

                if (!step2.Executed || step2.Response is null)
                    return TestVerdict.Warn;

                // RFC 9110 §13.1.3: if the last modification date is earlier than or equal to the field
                // value, the server SHOULD answer 304. RFC 2616 treated a future date as invalid; RFC 9110
                // does not.
                if (step2.Response.StatusCode == 304)
                    return TestVerdict.Pass;

                if (step2.Response.StatusCode is >= 200 and < 300)
                    return TestVerdict.Warn; // condition not evaluated (or no Last-Modified to compare)

                return TestVerdict.Fail;
            },
            BehavioralAnalyzer = steps =>
            {
                var step1 = steps[0];
                if (!step1.Executed || step1.Response is null) return "Step 1 failed";
                if (step1.Response.StatusCode is < 200 or >= 300) return $"Step 1: {step1.Response.StatusCode}";
                var step2 = steps[1];
                if (!step2.Executed || step2.Response is null) return "Connection closed before conditional request";
                if (step2.Response.StatusCode is >= 200 and < 300) return "Answered 200 — did not evaluate If-Modified-Since (or has no Last-Modified to compare)";
                if (step2.Response.StatusCode == 304) return "Answered 304 — not modified since the given date";
                return $"Unexpected: {step2.Response.StatusCode}";
            }
        };

        // ── CAP-IMS-INVALID ─────────────────────────────────────────────
        yield return new SequenceTestCase
        {
            Id = "CAP-IMS-INVALID",
            Description = "If-Modified-Since with garbage date ignored",
            Category = TestCategory.Capabilities,
            Scored = false,
            RfcLevel = RfcLevel.Should,
            RfcReference = "RFC 9110 §13.1.3",
            Expected = new ExpectedBehavior { Description = "200" },
            Steps =
            [
                new SequenceStep
                {
                    Label = "Initial GET (confirm 2xx)",
                    PayloadFactory = ctx => MakeRequest(
                        $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nConnection: keep-alive\r\n\r\n")
                },
                new SequenceStep
                {
                    Label = "Conditional GET (If-Modified-Since: garbage)",
                    PayloadFactory = ctx => MakeRequest(
                        $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nIf-Modified-Since: not-a-date\r\n\r\n")
                }
            ],
            Validator = steps =>
            {
                var step1 = steps[0];
                var step2 = steps[1];

                if (!step1.Executed || step1.Response is null)
                    return TestVerdict.Error;

                if (step1.Response.StatusCode is < 200 or >= 300)
                    return TestVerdict.Error;

                if (!step2.Executed || step2.Response is null)
                    return TestVerdict.Warn;

                if (step2.Response.StatusCode is >= 200 and < 300)
                    return TestVerdict.Pass; // Server correctly ignores invalid date

                if (step2.Response.StatusCode == 304)
                    return TestVerdict.Warn; // Server treated garbage as valid

                return TestVerdict.Fail;
            },
            BehavioralAnalyzer = steps =>
            {
                var step1 = steps[0];
                if (!step1.Executed || step1.Response is null) return "Step 1 failed";
                if (step1.Response.StatusCode is < 200 or >= 300) return $"Step 1: {step1.Response.StatusCode}";
                var step2 = steps[1];
                if (!step2.Executed || step2.Response is null) return "Connection closed before conditional request";
                if (step2.Response.StatusCode is >= 200 and < 300) return "Correctly ignored invalid If-Modified-Since";
                if (step2.Response.StatusCode == 304) return "Server returned 304 for garbage date (treated as valid)";
                return $"Unexpected: {step2.Response.StatusCode}";
            }
        };

        // ── CAP-INM-UNQUOTED ────────────────────────────────────────────
        yield return new SequenceTestCase
        {
            Id = "CAP-INM-UNQUOTED",
            Description = "If-None-Match with unquoted ETag",
            Category = TestCategory.Capabilities,
            Scored = false,
            RfcLevel = RfcLevel.Should,
            RfcReference = "RFC 9110 §8.8.3",
            Expected = new ExpectedBehavior { Description = "200" },
            Steps =
            [
                new SequenceStep
                {
                    Label = "Initial GET (capture ETag)",
                    PayloadFactory = ctx => MakeRequest(
                        $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nConnection: keep-alive\r\n\r\n")
                },
                new SequenceStep
                {
                    Label = "Conditional GET (If-None-Match: unquoted)",
                    DynamicPayloadFactory = (ctx, previousSteps) =>
                    {
                        var etag = GetHeader(previousSteps[0], "ETag");
                        if (etag is null)
                            return MakeRequest(
                                $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nIf-None-Match: no-etag\r\n\r\n");

                        // Strip surrounding quotes (and optional W/ prefix)
                        var stripped = etag;
                        if (stripped.StartsWith("W/"))
                            stripped = stripped[2..];
                        if (stripped.StartsWith('"') && stripped.EndsWith('"'))
                            stripped = stripped[1..^1];

                        return MakeRequest(
                            $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nIf-None-Match: {stripped}\r\n\r\n");
                    }
                }
            ],
            Validator = steps =>
            {
                var step1 = steps[0];
                var step2 = steps[1];

                if (!step1.Executed || step1.Response is null)
                    return TestVerdict.Error;

                if (step1.Response.StatusCode is < 200 or >= 300)
                    return TestVerdict.Error;

                var etag = GetHeader(step1, "ETag");
                if (etag is null)
                    return TestVerdict.Warn; // No ETag support

                if (!step2.Executed || step2.Response is null)
                    return TestVerdict.Warn;

                if (step2.Response.StatusCode is >= 200 and < 300)
                    return TestVerdict.Pass; // Correctly rejects malformed ETag syntax

                if (step2.Response.StatusCode == 304)
                    return TestVerdict.Warn; // Accepted unquoted ETag

                return TestVerdict.Fail;
            },
            BehavioralAnalyzer = steps =>
            {
                var step1 = steps[0];
                if (!step1.Executed || step1.Response is null) return "Step 1 failed";
                var etag = GetHeader(step1, "ETag");
                if (etag is null) return "No ETag support";
                var step2 = steps[1];
                if (!step2.Executed || step2.Response is null) return "Connection closed before conditional request";
                if (step2.Response.StatusCode is >= 200 and < 300) return "Correctly rejected unquoted ETag syntax";
                if (step2.Response.StatusCode == 304) return "Accepted unquoted ETag (lenient parsing)";
                return $"Unexpected: {step2.Response.StatusCode}";
            }
        };

        // ── CAP-ETAG-WEAK ───────────────────────────────────────────────
        yield return new SequenceTestCase
        {
            Id = "CAP-ETAG-WEAK",
            Description = "Weak ETag comparison for GET",
            Category = TestCategory.Capabilities,
            Scored = false,
            RfcLevel = RfcLevel.Should,
            RfcReference = "RFC 9110 §13.1.2",
            Expected = new ExpectedBehavior { Description = "304" },
            Steps =
            [
                new SequenceStep
                {
                    Label = "Initial GET (capture ETag)",
                    PayloadFactory = ctx => MakeRequest(
                        $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nConnection: keep-alive\r\n\r\n")
                },
                new SequenceStep
                {
                    Label = "Conditional GET (If-None-Match: W/etag)",
                    DynamicPayloadFactory = (ctx, previousSteps) =>
                    {
                        var etag = GetHeader(previousSteps[0], "ETag");
                        if (etag is null)
                            return MakeRequest(
                                $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nIf-None-Match: W/\"no-etag\"\r\n\r\n");

                        // If already weak, send as-is; if strong, prepend W/
                        var weakEtag = etag.StartsWith("W/") ? etag : $"W/{etag}";

                        return MakeRequest(
                            $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nIf-None-Match: {weakEtag}\r\n\r\n");
                    }
                }
            ],
            Validator = steps =>
            {
                var step1 = steps[0];
                var step2 = steps[1];

                if (!step1.Executed || step1.Response is null)
                    return TestVerdict.Error;

                if (step1.Response.StatusCode is < 200 or >= 300)
                    return TestVerdict.Error;

                var etag = GetHeader(step1, "ETag");
                if (etag is null)
                    return TestVerdict.Warn; // No ETag support

                if (!step2.Executed || step2.Response is null)
                    return TestVerdict.Warn;

                if (step2.Response.StatusCode == 304)
                    return TestVerdict.Pass; // Weak comparison matched

                if (step2.Response.StatusCode is >= 200 and < 300)
                    return TestVerdict.Warn; // Server didn't match weak ETag

                return TestVerdict.Fail;
            },
            BehavioralAnalyzer = steps =>
            {
                var step1 = steps[0];
                if (!step1.Executed || step1.Response is null) return "Step 1 failed";
                var etag = GetHeader(step1, "ETag");
                if (etag is null) return "No ETag support";
                var step2 = steps[1];
                if (!step2.Executed || step2.Response is null) return "Connection closed before conditional request";
                var weakEtag = etag.StartsWith("W/") ? etag : $"W/{etag}";
                if (step2.Response.StatusCode == 304) return $"Weak comparison matched: {weakEtag} → 304";
                if (step2.Response.StatusCode is >= 200 and < 300) return $"Weak comparison not matched: {weakEtag} → {step2.Response.StatusCode}";
                return $"Unexpected: {step2.Response.StatusCode}";
            }
        };

        // ── CAP-INM-POST ──────────────────────────────────────────────
        yield return new SequenceTestCase
        {
            Id = "CAP-INM-POST",
            Description = "If-None-Match that matches must not turn a POST into a 304",
            Category = TestCategory.Capabilities,
            Scored = false,
            RfcReference = "RFC 9110 §13.1.2",
            Expected = new ExpectedBehavior { Description = "412 (pass); any other answer that is not 304 (warn); 304 (fail)" },
            Steps =
            [
                new SequenceStep
                {
                    Label = "Conditional POST (If-None-Match: *)",
                    PayloadFactory = ctx => MakeRequest(
                        $"POST / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nContent-Length: 5\r\nIf-None-Match: *\r\n\r\nhello")
                }
            ],
            Validator = steps => steps[0].Response?.StatusCode switch
            {
                412 => TestVerdict.Pass,
                304 => TestVerdict.Fail,
                // 2xx: the server ignores If-None-Match. Anything else: it does not accept the POST, and then it has to
                // ignore the condition (RFC 9110 §13.2.1).
                >= 200 => TestVerdict.Warn,
                null when steps[0].ConnectionState == ConnectionState.ClosedByServer => TestVerdict.Warn,
                _ => TestVerdict.Fail
            },
            BehavioralAnalyzer = steps => steps[0].Response?.StatusCode switch
            {
                null => "No response",
                412 => "Refused the POST, because the resource exists (correct)",
                304 => "Answered a POST with 304, which is for GET and HEAD only",
                >= 200 and < 300 => "Ran the POST: If-None-Match ignored",
                var status => $"POST not accepted ({status}), so the condition does not count"
            }
        };

        // ── CAP-IF-RANGE-MISMATCH ─────────────────────────────────────
        yield return new SequenceTestCase
        {
            Id = "CAP-IF-RANGE-MISMATCH",
            Description = "If-Range that does not match must switch off the Range next to it",
            Category = TestCategory.Capabilities,
            Scored = false,
            RfcReference = "RFC 9110 §13.1.5",
            Expected = new ExpectedBehavior { Description = "206, then 200 (pass); no range support (warn)" },
            Steps =
            [
                new SequenceStep
                {
                    Label = "Control: Range alone",
                    PayloadFactory = ctx => MakeRequest(
                        $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nRange: bytes=0-0\r\n\r\n")
                },
                new SequenceStep
                {
                    Label = "Range + If-Range with an entity tag that does not exist",
                    PayloadFactory = ctx => MakeRequest(
                        $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nRange: bytes=0-0\r\nIf-Range: \"no-such-tag\"\r\n\r\n")
                }
            ],
            Validator = steps => (steps[0].Response?.StatusCode, steps[1].Response?.StatusCode) switch
            {
                (206, 200) => TestVerdict.Pass,
                (206, null) when steps[1].ConnectionState != ConnectionState.TimedOut => TestVerdict.Warn, // Connection closed before step 2
                (206, _) => TestVerdict.Fail,
                ((>= 200 and < 300) or 416, _) => TestVerdict.Warn, // No range support, or no first octet
                _ => TestVerdict.Fail
            },
            BehavioralAnalyzer = steps => (steps[0].Response?.StatusCode, steps[1].Response?.StatusCode) switch
            {
                (null, _) => "Step 1 failed",
                (206, null) => "No answer to the second request",
                (206, 200) => "Ignored Range, because If-Range did not match (correct)",
                (206, 206) => "Sent the range although If-Range did not match",
                (206, var status) => $"Unexpected: 206, then {status}",
                ((>= 200 and < 300) or 416, _) => $"No range to look at: {steps[0].Response?.StatusCode}",
                (var status, _) => $"Unexpected: {status}"
            }
        };
    }
}
