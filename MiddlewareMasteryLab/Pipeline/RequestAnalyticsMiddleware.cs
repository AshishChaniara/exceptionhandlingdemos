namespace MiddlewareMasteryLab.Pipeline;

public sealed class RequestIdentity
{
    public Guid Id { get; } = Guid.NewGuid();
}

public sealed class RequestAnalyticsMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, RequestIdentity identity, PipelineTrace trace)
    {
        trace.Add("Inbound", $"Convention-based analytics received scoped instance {identity.Id}.");
        try { await next(context); }
        finally { trace.Add("Outbound", "Convention-based analytics finished."); }
    }
}
