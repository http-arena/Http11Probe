using Http11Probe.Response;

namespace Http11Probe.TestCases;

public sealed class TestCase : ITestCase
{
    public required string Id { get; init; }
    
    public required string Description { get; init; }
    
    public required TestCategory Category { get; init; }
    
    public string? RfcReference { get; init; }
    
    public required Func<TestContext, byte[]> PayloadFactory { get; init; }
    
    public required ExpectedBehavior Expected { get; init; }
    
    /// <summary>
    /// Close the sending side behind the payload, so the server reads the end of the stream there. The probe still
    /// receives the answer.
    /// </summary>
    public bool EndStreamAfterPayload { get; init; }

    public bool Scored { get; init; } = true;
    
    public RfcLevel RfcLevel { get; init; } = RfcLevel.Must;
    
    public Func<HttpResponse?, string?>? BehavioralAnalyzer { get; init; }
}
