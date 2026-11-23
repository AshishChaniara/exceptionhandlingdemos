namespace MiddlewareMasteryLab.Pipeline;

public sealed record TraceStep(DateTimeOffset At, string Stage, string Detail);

public sealed class PipelineTrace
{
    private readonly List<TraceStep> steps = [];
    public Guid Id { get; } = Guid.NewGuid();

    public void Add(string stage, string detail) => steps.Add(new(DateTimeOffset.UtcNow, stage, detail));
    public TraceStep[] Snapshot() => steps.ToArray();
}

public sealed class TraceStore
{
    private readonly Lock gate = new();
    private readonly Dictionary<Guid, TraceStep[]> traces = [];
    private readonly Queue<Guid> order = [];

    public void Save(PipelineTrace trace)
    {
        lock (gate)
        {
            if (order.Count >= 256) traces.Remove(order.Dequeue());
            order.Enqueue(trace.Id);
            traces.Add(trace.Id, trace.Snapshot());
        }
    }

    public TraceStep[]? Find(Guid id)
    {
        lock (gate) return traces.GetValueOrDefault(id);
    }
}
