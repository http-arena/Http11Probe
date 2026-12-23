namespace Http11Probe.Cli.Reporting;

internal static class DocsUrlMap
{
    private const string BaseUrl = "https://www.http-probe.com/docs/";

    private static readonly Dictionary<string, string> ComplianceSlugs = new(StringComparer.OrdinalIgnoreCase)
    {
        // body
        ["COMP-CHUNKED-BODY"] = "body/chunked-body",
        ["COMP-CHUNKED-EMPTY"] = "body/chunked-empty",
        ["COMP-CHUNKED-EXTENSION"] = "body/chunked-extension",
        ["COMP-CHUNKED-HEX-UPPERCASE"] = "body/chunked-hex-uppercase",
        ["COMP-CHUNKED-MULTI"] = "body/chunked-multi",
        ["COMP-CHUNKED-NO-FINAL"] = "body/chunked-no-final",
        ["COMP-CHUNKED-TRAILER-VALID"] = "body/chunked-trailer-valid",
        ["COMP-GET-CL-ZERO"] = "body/get-cl-zero",
        ["COMP-GET-WITH-CL-BODY"] = "body/get-with-cl-body",
        ["COMP-HEAD-CL-ZERO"] = "body/head-cl-zero",
        ["COMP-POST-CL-BODY"] = "body/post-cl-body",
        ["COMP-POST-CL-UNDERSEND"] = "body/post-cl-undersend",
        ["COMP-POST-CL-ZERO"] = "body/post-cl-zero",
        ["COMP-POST-NO-CL-NO-TE"] = "body/post-no-cl-no-te",
        ["COMP-POST-UNSUPPORTED-CT"] = "body/post-unsupported-ct",
        ["COMP-CHUNKED-TE-CASE"] = "body/chunked-te-case",
        ["COMP-TRAILER-NOT-MERGED"] = "body/trailer-not-merged",
        ["COMP-POST-CL-TRUNCATED-EOF"] = "body/post-cl-truncated-eof",

        // content-length
        ["COMP-NO-CL-IN-204"] = "content-length/no-cl-in-204",
        ["RFC9112-6.1-CL-NON-NUMERIC"] = "content-length/cl-non-numeric",
        ["RFC9112-6.1-CL-PLUS-SIGN"] = "content-length/cl-plus-sign",
        ["COMP-HEAD-CL-MATCHES-GET"] = "content-length/head-cl-matches-get",
        ["COMP-304-CONTENT-LENGTH"] = "content-length/304-content-length",

        // headers
        ["COMP-ACCEPT-NONSENSE"] = "headers/accept-nonsense",
        ["COMP-CONNECTION-CLOSE"] = "headers/connection-close",
        ["COMP-CONTENT-TYPE"] = "headers/content-type-presence",
        ["COMP-DATE-FORMAT"] = "headers/date-format",
        ["COMP-DATE-HEADER"] = "headers/date-header",
        ["COMP-DUPLICATE-CT"] = "headers/duplicate-ct",
        ["RFC9112-5-EMPTY-HEADER-NAME"] = "headers/empty-header-name",
        ["COMP-EXPECT-UNKNOWN"] = "headers/expect-unknown",
        ["RFC9112-5-HEADER-NO-COLON"] = "headers/header-no-colon",
        ["COMP-HTTP10-DEFAULT-CLOSE"] = "headers/http10-default-close",
        ["COMP-NO-1XX-HTTP10"] = "headers/no-1xx-http10",
        ["RFC9112-5-INVALID-HEADER-NAME"] = "headers/invalid-header-name",
        ["RFC9112-5.1-OBS-FOLD"] = "headers/obs-fold",
        ["RFC9110-5.6.2-SP-BEFORE-COLON"] = "headers/sp-before-colon",
        ["COMP-WHITESPACE-BEFORE-HEADERS"] = "headers/whitespace-before-headers",
        ["COMP-WHITESPACE-BEFORE-HEADERS-ECHO"] = "headers/whitespace-before-headers-echo",
        ["COMP-OBS-FOLD-ECHO"] = "headers/obs-fold-echo",
        ["COMP-NUL-IN-VALUE-ECHO"] = "headers/nul-in-value-echo",
        ["COMP-BARE-CR-IN-VALUE-ECHO"] = "headers/bare-cr-in-value-echo",
        ["COMP-HTTP10-NO-CHUNKED-RESPONSE"] = "headers/http10-no-chunked-response",
        ["COMP-CONNECTION-CLOSE-PIPELINED"] = "headers/connection-close-pipelined",
        ["COMP-EXPECT-100-NO-WAIT"] = "headers/expect-100-no-wait",
        ["COMP-EMPTY-VALUE-ECHO"] = "headers/empty-value-echo",
        ["COMP-REPEATED-FIELD-ECHO"] = "headers/repeated-field-echo",
        ["COMP-OWS-TRIM-ECHO"] = "headers/ows-trim-echo",
        ["COMP-EXPECT-CASE"] = "headers/expect-case",
        ["COMP-CONNECTION-CLOSE-LIST"] = "headers/connection-close-list",
        ["COMP-DATE-ON-400"] = "headers/date-on-400",
        ["COMP-IUS-NO-DATE"] = "headers/ius-no-date",
        ["COMP-UPGRADE-H2C-HTTP10"] = "headers/upgrade-h2c-http10",
        ["COMP-UPGRADE-PIPELINE"] = "headers/upgrade-pipeline",
        ["COMP-PIPELINE-BAD-SECOND"] = "headers/pipeline-bad-second",

        // host-header
        ["RFC9110-5.4-DUPLICATE-HOST"] = "host-header/duplicate-host",
        ["COMP-DUPLICATE-HOST-SAME"] = "host-header/duplicate-host-same",
        ["COMP-HOST-EMPTY-VALUE"] = "host-header/host-empty-value",
        ["COMP-HOST-EMPTY-ABSOLUTE-FORM"] = "host-header/host-empty-absolute-form",
        ["COMP-HOST-WITH-PATH"] = "host-header/host-with-path",
        ["COMP-HOST-WITH-USERINFO"] = "host-header/host-with-userinfo",
        ["COMP-HTTP10-NO-HOST"] = "host-header/http10-no-host",
        ["RFC9112-7.1-MISSING-HOST"] = "host-header/missing-host",
        ["COMP-HOST-IPV6"] = "host-header/host-ipv6",
        ["COMP-HOST-UNDERSCORE"] = "host-header/host-underscore",
        ["COMP-HOST-INVALID-PORT"] = "host-header/host-invalid-port",

        // line-endings
        ["RFC9112-2.2-BARE-LF-HEADER"] = "line-endings/bare-lf-header",
        ["RFC9112-2.2-BARE-LF-REQUEST-LINE"] = "line-endings/bare-lf-request-line",
        ["RFC9112-3-CR-ONLY-LINE-ENDING"] = "line-endings/cr-only-line-ending",
        ["COMP-LEADING-CRLF"] = "line-endings/leading-crlf",
        ["COMP-SPLIT-HEADER-SECTION"] = "line-endings/split-header-section",

        // request-line
        ["COMP-ABSOLUTE-FORM"] = "request-line/absolute-form",
        ["COMP-ASTERISK-WITH-GET"] = "request-line/asterisk-with-get",
        ["RFC9112-3.2-FRAGMENT-IN-TARGET"] = "request-line/fragment-in-target",
        ["RFC9112-2.3-HTTP09-REQUEST"] = "request-line/http09-request",
        ["COMP-HTTP12-VERSION"] = "request-line/http12-version",
        ["RFC9112-2.3-INVALID-VERSION"] = "request-line/invalid-version",
        ["COMP-METHOD-CASE"] = "request-line/method-case",
        ["COMP-HEAD-NO-BODY"] = "request-line/head-no-body",
        ["COMP-METHOD-CONNECT"] = "request-line/method-connect",
        ["COMP-METHOD-TRACE"] = "request-line/method-trace",
        ["RFC9112-3-MISSING-TARGET"] = "request-line/missing-target",
        ["RFC9112-3-MULTI-SP-REQUEST-LINE"] = "request-line/multi-sp-request-line",
        ["COMP-OPTIONS-ALLOW"] = "request-line/options-allow",
        ["COMP-405-ALLOW"] = "request-line/405-allow",
        ["COMP-OPTIONS-STAR"] = "request-line/options-star",
        ["COMP-REQUEST-LINE-TAB"] = "request-line/request-line-tab",
        ["COMP-SPACE-IN-TARGET"] = "request-line/space-in-target",
        ["COMP-TRACE-SENSITIVE"] = "request-line/trace-sensitive",
        ["COMP-TRACE-WITH-BODY"] = "request-line/trace-with-body",
        ["COMP-UNKNOWN-METHOD"] = "request-line/unknown-method",
        ["COMP-UNKNOWN-TE-501"] = "request-line/unknown-te-501",
        ["COMP-VERSION-CASE"] = "request-line/version-case",
        ["COMP-VERSION-LEADING-ZEROS"] = "request-line/version-leading-zeros",
        ["COMP-VERSION-MISSING-MINOR"] = "request-line/version-missing-minor",
        ["COMP-VERSION-WHITESPACE"] = "request-line/version-whitespace",
        ["COMP-LONG-URL-OK"] = "request-line/long-url-ok",
        ["COMP-ABSOLUTE-FORM-SCHEME-CASE"] = "request-line/absolute-form-scheme-case",
        ["COMP-ABSOLUTE-FORM-EMPTY-HOST"] = "request-line/absolute-form-empty-host",
        ["COMP-BARE-CR-IN-TARGET"] = "request-line/bare-cr-in-target",
        ["COMP-HEAD-ERROR-NO-BODY"] = "request-line/head-error-no-body",
        ["COMP-TE-GZIP-CHUNKED"] = "request-line/te-gzip-chunked",

        // range
        ["COMP-RANGE-INVALID"] = "body/range-invalid",
        ["COMP-RANGE-POST"] = "body/range-post",

    };

    // Special cases where the doc filename doesn't match the ID suffix
    private static readonly Dictionary<string, string> SpecialSlugs = new(StringComparer.OrdinalIgnoreCase)
    {
        ["COMP-BASELINE"] = "baseline",
        ["COOK-NUL"] = "cookies/null",
        ["MAL-CHUNK-EXT-64K"] = "malformed-input/chunk-extension-long",
        ["SMUG-TRANSFER_ENCODING"] = "smuggling/transfer-encoding-underscore",
    };

    public static string? GetUrl(string testId)
    {
        if (SpecialSlugs.TryGetValue(testId, out var special))
            return BaseUrl + special;

        if (ComplianceSlugs.TryGetValue(testId, out var slug))
            return BaseUrl + slug;

        // SMUG-* → smuggling/{suffix}
        if (testId.StartsWith("SMUG-", StringComparison.OrdinalIgnoreCase))
        {
            var suffix = testId[5..].ToLowerInvariant();
            return BaseUrl + "smuggling/" + suffix;
        }

        // MAL-* → malformed-input/{suffix}
        if (testId.StartsWith("MAL-", StringComparison.OrdinalIgnoreCase))
        {
            var suffix = testId[4..].ToLowerInvariant();
            return BaseUrl + "malformed-input/" + suffix;
        }

        // NORM-* → normalization/{suffix}
        if (testId.StartsWith("NORM-", StringComparison.OrdinalIgnoreCase))
        {
            var suffix = testId[5..].ToLowerInvariant();
            return BaseUrl + "normalization/" + suffix;
        }

        // COOK-* → cookies/{suffix}
        if (testId.StartsWith("COOK-", StringComparison.OrdinalIgnoreCase))
        {
            var suffix = testId[5..].ToLowerInvariant();
            return BaseUrl + "cookies/" + suffix;
        }

        // CAP-* → caching/{suffix}
        if (testId.StartsWith("CAP-", StringComparison.OrdinalIgnoreCase))
        {
            var suffix = testId[4..].ToLowerInvariant();
            return BaseUrl + "caching/" + suffix;
        }

        // WS-* → websockets/{suffix}
        if (testId.StartsWith("WS-", StringComparison.OrdinalIgnoreCase))
        {
            var suffix = testId[3..].ToLowerInvariant();
            return BaseUrl + "websockets/" + suffix;
        }

        return null;
    }
}
