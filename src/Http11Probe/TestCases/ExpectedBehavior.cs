using Http11Probe.Client;
using Http11Probe.Response;

namespace Http11Probe.TestCases;

public sealed class ExpectedBehavior
{
    public StatusCodeRange? ExpectedStatus { get; init; }
    public ConnectionState? ExpectedConnectionState { get; init; }
    public bool AllowConnectionClose { get; init; }

    /// <summary>
    /// The request is incomplete under some valid reading (nothing sent, an unterminated header section, a body
    /// still owed, a valid but enormous length), so a server that waits without answering is behaving correctly.
    /// Without this, no response before the read timeout is a failure, whatever the validator would make of it.
    /// </summary>
    public bool AllowTimeout { get; init; }

    /// <summary>
    /// The payload goes on behind the end of the request, under some reading of it: a second request, or octets that are
    /// left over. A second final response is then an answer to those octets and no fault.
    /// </summary>
    public bool BytesAfterRequest { get; init; }

    /// <summary>
    /// The RFC asks for rejection only at SHOULD level (an invalid construct a recipient may recover from, RFC 9110
    /// §2.4), so a 2xx is a deviation from the recommendation, not a violation: Warn instead of Fail.
    /// </summary>
    public bool AcceptIsWarn { get; init; }

    /// <summary>
    /// The request-line is invalid. RFC 9112 §3.2: recipients "SHOULD respond with either a 400 (Bad Request) error
    /// or a 301 (Moved Permanently) redirect with the request-target properly encoded", and "SHOULD NOT attempt to
    /// autocorrect and then process the request". A 301 passes. A 2xx is Warn, and so is a 404: the server looked the
    /// target up instead of refusing the line, and only the routes behind it decide which of the two comes back.
    /// </summary>
    public bool InvalidRequestLine { get; init; }

    /// <summary>
    /// The request is a valid HTTP/0.9 request, and an HTTP/0.9 response is a body without a status line. Bytes that
    /// do not start with one mean the server answered in that protocol instead of refusing: Warn. In every other
    /// test such bytes count as no response.
    /// </summary>
    public bool Http09AnswerIsWarn { get; init; }

    public Func<HttpResponse?, ConnectionState, TestVerdict>? CustomValidator { get; init; }
    public string? Description { get; init; }

    public string GetDescription()
    {
        var description = Description ?? BuildDescription();
        if (InvalidRequestLine)
            description += "; 301 = pass; 404 = warn";
        if (AcceptIsWarn || InvalidRequestLine)
            description += "; 2xx = warn";
        if (Http09AnswerIsWarn)
            description += "; HTTP/0.9 answer = warn";
        return description;
    }

    private string BuildDescription()
    {
        var parts = new List<string>();
        if (ExpectedStatus is not null)
            parts.Add(ExpectedStatus.ToString());
        if (AllowConnectionClose)
            parts.Add("close");
        if (AllowTimeout)
            parts.Add("waiting");
        return parts.Count > 0 ? string.Join(" or ", parts) : "custom";
    }

    public TestVerdict Evaluate(HttpResponse? response, ConnectionState connectionState, bool withoutStatusLine = false)
    {
        if (withoutStatusLine && Http09AnswerIsWarn)
            return TestVerdict.Warn;

        // No response and a connection still open: the server neither answered nor rejected the request.
        // Waiting is only correct when the request is incomplete under some valid reading (AllowTimeout).
        if (response is null && connectionState == ConnectionState.TimedOut && !AllowTimeout)
            return TestVerdict.Fail;

        if (response is not null)
        {
            // RFC 9110 §6.2: "A server MUST NOT send a version to which it is not conformant." Some servers copy the
            // version of the request into the status line.
            if (response.HttpVersion is not ("HTTP/1.1" or "HTTP/1.0"))
                return TestVerdict.Fail;

            if (InvalidRequestLine && response.StatusCode == 301)
                return TestVerdict.Pass;
            if (InvalidRequestLine && response.StatusCode == 404)
                return TestVerdict.Warn;
            if ((AcceptIsWarn || InvalidRequestLine) && response.StatusCode is >= 200 and < 300)
                return TestVerdict.Warn;
        }

        if (CustomValidator is not null)
            return CustomValidator(response, connectionState);

        if (ExpectedConnectionState.HasValue && connectionState == ExpectedConnectionState.Value)
            return TestVerdict.Pass;

        if (response is null)
        {
            if (AllowConnectionClose && connectionState == ConnectionState.ClosedByServer)
                return TestVerdict.Pass;
            if (AllowTimeout && connectionState == ConnectionState.TimedOut)
                return TestVerdict.Pass;
            return TestVerdict.Fail;
        }

        if (ExpectedStatus is not null && ExpectedStatus.Contains(response.StatusCode))
            return TestVerdict.Pass;

        return TestVerdict.Fail;
    }
}
