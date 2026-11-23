using System.Diagnostics;
using System.Globalization;

namespace MiddlewareMasteryLab.Pipeline;

public static class PipelineExtensions
{
    public static WebApplication UseCustomMiddleware(this WebApplication app)
    {
        // An isolated read-only endpoint exposes completed traces without changing them.
        app.Map("/trace", branch => branch.Run(async context =>
        {
            var store = context.RequestServices.GetRequiredService<TraceStore>();
            if (!HttpMethods.IsGet(context.Request.Method) ||
                !Guid.TryParse(context.Request.Path.Value?.Trim('/'), out var id) ||
                store.Find(id) is not { } steps)
            {
                context.Response.StatusCode = 404;
                return;
            }
            context.Response.Headers.CacheControl = "no-store";
            await context.Response.WriteAsJsonAsync(steps, context.RequestAborted);
        }));

        app.Use(async (context, next) =>
        {
            var trace = context.RequestServices.GetRequiredService<PipelineTrace>();
            var store = context.RequestServices.GetRequiredService<TraceStore>();
            var timer = Stopwatch.StartNew();
            context.Response.Headers["X-Pipeline-Trace"] = trace.Id.ToString();
            trace.Add("Inbound", $"Inline Use entered for {context.Request.Method} {context.Request.Path}.");
            context.Response.OnStarting(() =>
            {
                var duration = timer.Elapsed.TotalMilliseconds.ToString("F2", CultureInfo.InvariantCulture);
                context.Response.Headers["X-Pipeline-Trace"] = trace.Id.ToString();
                if (!context.Response.Headers.TryGetValue("X-Execution-Time-Ms", out var measured))
                    context.Response.Headers["X-Execution-Time-Ms"] = duration;
                else
                    duration = measured.ToString();
                trace.Add("Headers", $"X-Pipeline-Trace: {trace.Id}; X-Execution-Time-Ms: {duration}");
                return Task.CompletedTask;
            });
            // Publish after both outbound middleware and OnStarting callbacks have run.
            context.Response.OnCompleted(() =>
            {
                store.Save(trace);
                return Task.CompletedTask;
            });
            try { await next(context); }
            finally
            {
                var duration = timer.Elapsed.TotalMilliseconds;
                if (!context.Response.HasStarted)
                    context.Response.Headers["X-Execution-Time-Ms"] = duration.ToString("F2", CultureInfo.InvariantCulture);
                trace.Add("Outbound", $"Inline Use unwound after {duration:F2} ms.");
            }
        });

        app.Use(async (context, next) =>
        {
            var trace = context.RequestServices.GetRequiredService<PipelineTrace>();
            context.Response.OnStarting(() =>
            {
                context.Response.Headers["X-Content-Type-Options"] = "nosniff";
                context.Response.Headers["X-Frame-Options"] = "DENY";
                context.Response.Headers["Content-Security-Policy"] =
                    "default-src 'self'; object-src 'none'; base-uri 'self'; frame-ancestors 'none'; form-action 'self'";
                trace.Add("Headers", "Security headers set: nosniff, DENY, Content-Security-Policy.");
                return Task.CompletedTask;
            });
            trace.Add("Inbound", "Security headers middleware registered its OnStarting callback.");
            try { await next(context); }
            finally { trace.Add("Outbound", "Security headers middleware finished."); }
        });

        app.UseMiddleware<DiagnosticExceptionMiddleware>();
        app.UseMiddleware<RequestAnalyticsMiddleware>();
        app.UseMiddleware<FeatureFlagMiddleware>();

        app.Map("/branch-demo", branch =>
        {
            branch.Use(async (context, next) =>
            {
                var trace = context.RequestServices.GetRequiredService<PipelineTrace>();
                trace.Add("Branch", $"Map matched PathBase {context.Request.PathBase}; remaining path {context.Request.Path}.");
                try { await next(context); }
                finally { trace.Add("Outbound", "Map branch middleware finished."); }
            });
            branch.Run(context => Terminal(context, "Map branch terminated the sub-pipeline."));
        });

        app.MapWhen(context => context.Request.Query.ContainsKey("maintenance"), branch =>
            branch.Run(context => Terminal(context, "MapWhen maintenance branch ended the request.", 503)));

        app.Map("/test/terminal", branch =>
            branch.Run(context => Terminal(context, "Terminal app.Run handled the request. No later middleware ran.")));

        app.UseWhen(context => context.Request.Query.ContainsKey("decorate") ||
                              context.Request.Headers["X-Lab-Decorate"] == "on", branch =>
        {
            branch.Use(async (context, next) =>
            {
                var trace = context.RequestServices.GetRequiredService<PipelineTrace>();
                context.Response.Headers["X-Lab-Decorated"] = "yes";
                trace.Add("Branch", "UseWhen set X-Lab-Decorated and rejoined the main pipeline.");
                try { await next(context); }
                finally { trace.Add("Outbound", "UseWhen branch unwound."); }
            });
        });
        app.UseMiddleware<BodyInspectionMiddleware>();
        return app;
    }

    private static Task Terminal(HttpContext context, string detail, int status = 200)
    {
        context.RequestServices.GetRequiredService<PipelineTrace>().Add("Terminal", detail);
        context.Response.StatusCode = status;
        context.Response.ContentType = "text/plain; charset=utf-8";
        return context.Response.WriteAsync(detail);
    }
}
