using Http11Probe.Client;
using Http11Probe.Response;

namespace Http11Probe.TestCases;

public sealed class ExpectedBehavior
{
    public StatusCodeRange? ExpectedStatus { get; init; }
    public ConnectionState? ExpectedConnectionState { get; init; }
    public bool AllowConnectionClose { get; init; }

    /// <summary>
    /// The RFC asks for rejection only at SHOULD level (an invalid construct a recipient may recover from, RFC 9110
    /// §2.4), so a 2xx is a deviation from the recommendation, not a violation: Warn instead of Fail.
    /// </summary>
    public bool AcceptIsWarn { get; init; }

    /// <summary>
    /// The request-line is invalid. RFC 9112 §3.2: recipients "SHOULD respond with either a 400 (Bad Request) error
    /// or a 301 (Moved Permanently) redirect with the request-target properly encoded", and "SHOULD NOT attempt to
    /// autocorrect and then process the request". A 301 passes; a 2xx is Warn.
    /// </summary>
    public bool InvalidRequestLine { get; init; }
    public Func<HttpResponse?, ConnectionState, TestVerdict>? CustomValidator { get; init; }
    public string? Description { get; init; }

    public string GetDescription()
    {
        var description = Description ?? BuildDescription();
        if (InvalidRequestLine)
            description += "; 301 = pass";
        if (AcceptIsWarn || InvalidRequestLine)
            description += "; 2xx = warn";
        return description;
    }

    private string BuildDescription()
    {
        var parts = new List<string>();
        if (ExpectedStatus is not null)
            parts.Add(ExpectedStatus.ToString());
        if (AllowConnectionClose)
            parts.Add("close");
        return parts.Count > 0 ? string.Join(" or ", parts) : "custom";
    }

    public TestVerdict Evaluate(HttpResponse? response, ConnectionState connectionState)
    {
        if (response is not null)
        {
            if (InvalidRequestLine && response.StatusCode == 301)
                return TestVerdict.Pass;
            if ((AcceptIsWarn || InvalidRequestLine) && response.StatusCode is >= 200 and < 300)
                return TestVerdict.Warn;
        }

        if (CustomValidator is not null)
            return CustomValidator(response, connectionState);

        if (ExpectedConnectionState.HasValue && connectionState == ExpectedConnectionState.Value)
            return TestVerdict.Pass;

        if (AllowConnectionClose && connectionState == ConnectionState.ClosedByServer && response is null)
            return TestVerdict.Pass;

        if (response is null)
            return AllowConnectionClose ? TestVerdict.Pass : TestVerdict.Fail;

        if (ExpectedStatus is not null && ExpectedStatus.Contains(response.StatusCode))
            return TestVerdict.Pass;

        return TestVerdict.Fail;
    }
}
