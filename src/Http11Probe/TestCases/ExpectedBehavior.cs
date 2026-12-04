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
    public Func<HttpResponse?, ConnectionState, TestVerdict>? CustomValidator { get; init; }
    public string? Description { get; init; }

    public string GetDescription()
    {
        if (Description is not null)
            return Description;

        var parts = new List<string>();
        if (ExpectedStatus is not null)
            parts.Add(ExpectedStatus.ToString());
        if (AllowConnectionClose)
            parts.Add("close");
        if (AllowTimeout)
            parts.Add("waiting");
        return parts.Count > 0 ? string.Join(" or ", parts) : "custom";
    }

    public TestVerdict Evaluate(HttpResponse? response, ConnectionState connectionState)
    {
        // No response and a connection still open: the server neither answered nor rejected the request.
        // Waiting is only correct when the request is incomplete under some valid reading (AllowTimeout).
        if (response is null && connectionState == ConnectionState.TimedOut && !AllowTimeout)
            return TestVerdict.Fail;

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
