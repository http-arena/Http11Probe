using System.Text;
using Http11Probe.Client;

namespace Http11Probe.TestCases.Suites;

public static class CapabilitiesSuite
{
    private static byte[] MakeRequest(string raw) => Encoding.ASCII.GetBytes(raw);

    /// <summary>
    /// The first two steps of a test on a rule for If-None-Match. Supporting conditional requests is optional, but a server that
    /// answers the control with 304 evaluates If-None-Match, and then its rules apply.
    /// </summary>
    private static SequenceStep InitialGet() => new()
    {
        Label = "Initial GET (capture ETag)",
        PayloadFactory = ctx => MakeRequest($"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n")
    };

    private static SequenceStep IfNoneMatchControl() => new()
    {
        Label = "Control: If-None-Match alone",
        DynamicPayloadFactory = (ctx, previousSteps) => MakeRequest(
            $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nIf-None-Match: {EntityTagOrWildcard(previousSteps)}\r\n\r\n")
    };

    private static string EntityTagOrWildcard(IReadOnlyList<StepResult> steps) => GetHeader(steps[0], "ETag") ?? "*";

    private static TestVerdict JudgeAfterControl(IReadOnlyList<StepResult> steps)
    {
        if (steps[0].Response?.StatusCode is not (>= 200 and < 300))
            return TestVerdict.Error;

        // If-None-Match is not supported, or the connection closed too early to tell.
        if (steps[1].Response is null || steps[1].Response!.StatusCode is >= 200 and < 300)
            return TestVerdict.Warn;
        if (steps[1].Response!.StatusCode != 304)
            return TestVerdict.Fail;
        if (steps[2].Response is null)
            return TestVerdict.Warn;

        return steps[2].Response!.StatusCode == 304 ? TestVerdict.Pass : TestVerdict.Fail;
    }

    private static string ExplainAfterControl(IReadOnlyList<StepResult> steps, string pass, string fail)
    {
        if (steps[0].Response is null) return "Step 1 failed";
        if (steps[1].Response is null) return "Connection closed before conditional request";
        if (steps[1].Response!.StatusCode != 304) return $"If-None-Match not evaluated: {steps[1].Response!.StatusCode}";
        if (steps[2].Response is null) return "Connection closed before the last request";
        return $"{(steps[2].Response!.StatusCode == 304 ? pass : fail)}: 304, then {steps[2].Response!.StatusCode}";
    }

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
                        $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n")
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
                        $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n")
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
            RfcLevel = RfcLevel.Must,
            RfcReference = "RFC 9110 §15.4.5",
            Expected = new ExpectedBehavior { Description = "304 with ETag" },
            Steps =
            [
                new SequenceStep
                {
                    Label = "Initial GET (capture ETag)",
                    PayloadFactory = ctx => MakeRequest(
                        $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n")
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
                // RFC 9110 §15.4.5: a 304 MUST carry the ETag that the 200 has.
                return etagIn304 is not null ? TestVerdict.Pass : TestVerdict.Fail;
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
            RfcLevel = RfcLevel.Must,
            RfcReference = "RFC 9110 §13.1.3",
            Expected = new ExpectedBehavior { Description = "304 for If-None-Match, and 304 again with a stale If-Modified-Since next to it" },
            Steps =
            [
                InitialGet(),
                IfNoneMatchControl(),
                new SequenceStep
                {
                    Label = "If-None-Match + stale If-Modified-Since",
                    // The epoch is far in the past, so If-Modified-Since alone would not produce a 304.
                    DynamicPayloadFactory = (ctx, previousSteps) => MakeRequest(
                        $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nIf-None-Match: {EntityTagOrWildcard(previousSteps)}\r\nIf-Modified-Since: Thu, 01 Jan 1970 00:00:00 GMT\r\n\r\n")
                }
            ],
            Validator = JudgeAfterControl,
            BehavioralAnalyzer = steps => ExplainAfterControl(steps, "If-Modified-Since ignored (correct)", "If-Modified-Since was not ignored")
        };

        // ── CAP-INM-WILDCARD ──────────────────────────────────────────
        yield return new SequenceTestCase
        {
            Id = "CAP-INM-WILDCARD",
            Description = "If-None-Match: * on existing resource returns 304",
            Category = TestCategory.Capabilities,
            Scored = false,
            RfcLevel = RfcLevel.Must,
            RfcReference = "RFC 9110 §13.1.2",
            Expected = new ExpectedBehavior { Description = "304" },
            Steps =
            [
                InitialGet(),
                IfNoneMatchControl(),
                new SequenceStep
                {
                    Label = "If-None-Match: *",
                    PayloadFactory = ctx => MakeRequest(
                        $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nIf-None-Match: *\r\n\r\n")
                }
            ],
            Validator = JudgeAfterControl,
            BehavioralAnalyzer = steps => ExplainAfterControl(steps, "Wildcard If-None-Match recognized", "Evaluates If-None-Match, but not the wildcard")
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
                        $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n")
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
            RfcLevel = RfcLevel.Must,
            RfcReference = "RFC 9110 §13.1.3",
            Expected = new ExpectedBehavior { Description = "200" },
            Steps =
            [
                new SequenceStep
                {
                    Label = "Initial GET (confirm 2xx)",
                    PayloadFactory = ctx => MakeRequest(
                        $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n")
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
                    return TestVerdict.Fail; // Server treated garbage as valid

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
                        $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\n\r\n")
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
            RfcLevel = RfcLevel.Must,
            RfcReference = "RFC 9110 §13.1.2",
            Expected = new ExpectedBehavior { Description = "304 for the ETag, and 304 again for its weak form" },
            Steps =
            [
                InitialGet(),
                IfNoneMatchControl(),
                new SequenceStep
                {
                    Label = "If-None-Match: W/etag",
                    DynamicPayloadFactory = (ctx, previousSteps) =>
                    {
                        var etag = GetHeader(previousSteps[0], "ETag") ?? "\"no-etag\"";
                        // If already weak, send as-is; if strong, prepend W/
                        var weakEtag = etag.StartsWith("W/") ? etag : $"W/{etag}";
                        return MakeRequest(
                            $"GET / HTTP/1.1\r\nHost: {ctx.HostHeader}\r\nIf-None-Match: {weakEtag}\r\n\r\n");
                    }
                }
            ],
            Validator = steps => GetHeader(steps[0], "ETag") is null && steps[0].Response is not null ? TestVerdict.Warn : JudgeAfterControl(steps),
            BehavioralAnalyzer = steps => GetHeader(steps[0], "ETag") is null
                ? "No ETag support"
                : ExplainAfterControl(steps, "Weak comparison matched", "Weak form of its own ETag not matched")
        };
    }
}
