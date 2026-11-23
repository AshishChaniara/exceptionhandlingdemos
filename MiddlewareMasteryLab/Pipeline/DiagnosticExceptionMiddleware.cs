namespace MiddlewareMasteryLab.Pipeline;

public sealed class DiagnosticExceptionMiddleware(RequestDelegate next, IWebHostEnvironment environment,
    ILogger<DiagnosticExceptionMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context, PipelineTrace trace)
    {
        trace.Add("Inbound", "Global exception handler entered.");
        try
        {
            await next(context);
        }
        catch (Exception ex) when (!context.Response.HasStarted && !context.RequestAborted.IsCancellationRequested)
        {
            logger.LogError(ex, "Pipeline failure for trace {TraceId}", trace.Id);
            trace.Add("Exception", $"Caught {ex.GetType().Name}. Rendering the diagnostic error page.");
            context.Response.Clear();
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            context.Response.ContentType = "text/html; charset=utf-8";
            var view = await File.ReadAllTextAsync(Path.Combine(environment.ContentRootPath, "Pipeline", "DiagnosticError.html"),
                context.RequestAborted);
            await context.Response.WriteAsync(view.Replace("{{traceId}}", trace.Id.ToString()), context.RequestAborted);
        }
        finally { trace.Add("Outbound", "Global exception handler finished."); }
    }
}
