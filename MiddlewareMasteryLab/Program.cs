using System.Threading.RateLimiting;
using MiddlewareMasteryLab.Pipeline;
using Microsoft.AspNetCore.RateLimiting;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorPages();
builder.Services.AddSingleton<TraceStore>();
builder.Services.AddScoped<PipelineTrace>();
builder.Services.AddScoped<RequestIdentity>();
builder.Services.AddScoped<FeatureFlagMiddleware>();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddFixedWindowLimiter("test-burst", limiter =>
    {
        limiter.PermitLimit = 3;
        limiter.Window = TimeSpan.FromSeconds(10);
        limiter.QueueLimit = 0;
    });
    options.OnRejected = async (rejected, cancellationToken) =>
    {
        var context = rejected.HttpContext;
        context.RequestServices.GetRequiredService<PipelineTrace>().Add("Terminal", "Rate limiter rejected the request.");
        if (rejected.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retry))
            context.Response.Headers.RetryAfter = Math.Ceiling(retry.TotalSeconds).ToString(System.Globalization.CultureInfo.InvariantCulture);
        await context.Response.WriteAsync("Rate limit reached. Retry in the next window.", cancellationToken);
    };
});

var app = builder.Build();
app.UseCustomMiddleware();
app.UseStaticFiles();

app.Use(async (context, next) =>
{
    var trace = context.RequestServices.GetRequiredService<PipelineTrace>();
    trace.Add("Inbound", "Routing is selecting an endpoint.");
    try { await next(context); }
    finally { trace.Add("Outbound", "Routing and endpoint stage finished."); }
});
app.UseRouting();
app.Use(async (context, next) =>
{
    var trace = context.RequestServices.GetRequiredService<PipelineTrace>();
    trace.Add("Inbound", $"Rate limiter stage. Route: {context.GetEndpoint()?.DisplayName ?? "none"}.");
    try { await next(context); }
    finally { trace.Add("Outbound", "Rate limiter stage finished."); }
});
app.UseRateLimiter();

app.MapRazorPages();
app.MapGet("/test/normal", (PipelineTrace trace) => Reply(trace, "Normal endpoint reached."));
app.MapGet("/test/feature", (PipelineTrace trace) => Reply(trace, "Feature flag allowed the endpoint."));
app.MapGet("/test/rate", (PipelineTrace trace) => Reply(trace, "Rate limiter allowed the endpoint."))
    .RequireRateLimiting("test-burst");
app.MapGet("/test/error", (PipelineTrace trace) =>
{
    trace.Add("Endpoint", "Throwing the intentional demonstration exception.");
    return Task.FromException<IResult>(new InvalidOperationException("Intentional pipeline demo failure."));
});
app.MapPost("/test/stream", async (HttpContext context, PipelineTrace trace) =>
{
    using var reader = new StreamReader(context.Request.Body, leaveOpen: true);
    var body = await reader.ReadToEndAsync(context.RequestAborted);
    return Reply(trace, "Endpoint received the full body:\n" + body);
});
app.Run();

static IResult Reply(PipelineTrace trace, string message)
{
    trace.Add("Endpoint", message.Split('\n')[0]);
    return Results.Text(message);
}
