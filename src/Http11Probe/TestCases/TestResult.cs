using Http11Probe.Client;
using Http11Probe.Response;

namespace Http11Probe.TestCases;

public sealed class TestResult
{
    public required ITestCase TestCase { get; init; }
    
    public required TestVerdict Verdict { get; init; }
    
    public HttpResponse? Response { get; init; }

    /// <summary>What the server sent, if it does not start with a status line. <see cref="Response"/> is null then.</summary>
    public string? BytesWithoutStatusLine { get; init; }
    
    public ConnectionState ConnectionState { get; init; }
    
    public string? ErrorMessage { get; init; }
    
    public string? BehavioralNote { get; init; }
    
    public string? RawRequest { get; init; }
    
    public bool DrainCaughtData { get; init; }
    
    /// <summary>The server refused connections, either when the test began or right after one of its requests.</summary>
    public bool ServerDown { get; init; }
    
    public TimeSpan Duration { get; init; }
}
