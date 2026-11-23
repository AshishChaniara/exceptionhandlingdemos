namespace MiddlewareMasteryLab.Pipeline;

public sealed class FeatureFlagMiddleware(RequestIdentity identity, PipelineTrace trace) : IMiddleware
{
    public async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        trace.Add("Inbound", $"Scoped IMiddleware resolved the same request instance {identity.Id}.");
        if (context.Request.Path == "/test/feature" && context.Request.Headers["X-Lab-Feature"] != "on")
        {
            trace.Add("Terminal", "Feature flag denied the request.");
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsync("Feature disabled. Send X-Lab-Feature: on.");
            return;
        }
        try { await next(context); }
        finally { trace.Add("Outbound", "Factory-based middleware finished."); }
    }
}
