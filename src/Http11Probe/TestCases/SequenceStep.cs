namespace Http11Probe.TestCases;

public sealed class SequenceStep
{
    // One-shot send (existing behavior)
    public Func<TestContext, byte[]>? PayloadFactory { get; init; }

    // Dynamic payload that can reference previous step results (e.g., for conditional requests).
    public Func<TestContext, IReadOnlyList<StepResult>, byte[]>? DynamicPayloadFactory { get; init; }

    // How long to wait for a second final response. For steps that send two requests, or hide one in the first.
    public TimeSpan WaitForSecondResponse { get; init; }

    // Multi-part send with optional delays between parts (used for pause-based desync / partial sends).
    public Func<TestContext, IReadOnlyList<SequenceSendPart>>? SendPartsFactory { get; init; }
    public string? Label { get; init; }

    // Send this step on a new connection, whatever became of the one before. So a control request can go first.
    public bool NewConnection { get; init; }
}
