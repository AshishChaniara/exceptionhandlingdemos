using ExceptionLab.CSharp;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddExceptionHandler<OrderExceptionHandler>();
builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
        context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier;
});

var app = builder.Build();
app.UseDefaultFiles();
app.UseStaticFiles();

app.Map("/demo/developer", branch =>
{
    if (app.Environment.IsDevelopment())
    {
        branch.UseDeveloperExceptionPage();
        branch.Run(_ => throw new InvalidOperationException("Developer-only diagnostic example."));
    }
    else
    {
        branch.Run(context => Results.Problem(
            statusCode: 404, title: "This demo requires the Development environment.").ExecuteAsync(context));
    }
});

app.Map("/demo/error-page", branch =>
{
    branch.UseExceptionHandler(error => error.Run(async context =>
    {
        context.Response.ContentType = "text/html; charset=utf-8";
        await context.Response.WriteAsync("""
            <!doctype html><html lang="en"><head><meta charset="utf-8">
            <meta name="viewport" content="width=device-width, initial-scale=1">
            <title>Request failed</title><link rel="stylesheet" href="/lab.css">
            </head><body><main class="error-page"><h1>We couldn't complete the request.</h1>
            <p>A server error interrupted this demo.</p><a href="/">Return to Exception Lab</a>
            </main></body></html>
            """);
    }));
    branch.Run(_ => throw new InvalidOperationException("Simulated page failure."));
});

app.Map("/demo/custom-middleware", branch =>
{
    branch.UseMiddleware<DemoExceptionMiddleware>();
    branch.Run(_ => throw new TimeoutException("Simulated dependency timeout."));
});

app.UseExceptionHandler();
app.UseStatusCodePages();

var demo = app.MapGroup("/demo");
demo.MapGet("/catch", (int divisor) => LanguageExamples.Catch(divisor));
demo.MapGet("/multiple", (string input) => LanguageExamples.Multiple(input));
demo.MapGet("/filter", (bool retryable) => LanguageExamples.Filter(retryable));
demo.MapGet("/cleanup", () => LanguageExamples.Cleanup());
demo.MapGet("/rethrow", () => LanguageExamples.Rethrow());
demo.MapGet("/wrap", () => LanguageExamples.Wrap());
demo.MapGet("/async", LanguageExamples.AsyncFailure);
demo.MapGet("/parallel", LanguageExamples.ParallelFailures);
demo.MapGet("/cancel", LanguageExamples.Cancel);
demo.MapGet("/order-conflict", IResult () => throw new OrderConflictException());
demo.MapGet("/unexpected", IResult () => throw new InvalidOperationException("Simulated unexpected failure."));
demo.MapGet("/status", () => Results.NotFound());
demo.MapGet("/endpoint-filter", IResult () => throw new TimeoutException("Simulated endpoint timeout."))
    .AddEndpointFilter(async (context, next) =>
    {
        try
        {
            return await next(context);
        }
        catch (TimeoutException)
        {
            return Results.Problem(title: "The endpoint timed out.", statusCode: 504);
        }
    });

app.MapControllers();
app.Run();

public sealed class OrderConflictException : Exception
{
    public OrderConflictException() : base("Simulated order conflict.") { }
}

public sealed class OrderExceptionHandler(ILogger<OrderExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not OrderConflictException)
        {
            return false;
        }

        logger.LogInformation("Order conflict for request {TraceId}", context.TraceIdentifier);
        await Results.Problem(statusCode: 409, title: "Order already exists.",
            detail: "Use a different order reference.").ExecuteAsync(context);
        return true;
    }
}

public sealed class DemoExceptionMiddleware(RequestDelegate next, ILogger<DemoExceptionMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (TimeoutException ex) when (!context.Response.HasStarted)
        {
            logger.LogWarning(ex, "Demo dependency timed out.");
            context.Response.Clear();
            await Results.Problem(title: "A dependency timed out.", statusCode: 504).ExecuteAsync(context);
        }
    }
}

public sealed class DemoExceptionFilter : Microsoft.AspNetCore.Mvc.Filters.IExceptionFilter
{
    public void OnException(Microsoft.AspNetCore.Mvc.Filters.ExceptionContext context)
    {
        if (context.Exception is FormatException)
        {
            context.Result = new ObjectResult(new ProblemDetails
            {
                Title = "The controller could not read the supplied format.",
                Status = 400
            }) { StatusCode = 400 };
            context.ExceptionHandled = true;
        }
    }
}

[ApiController]
[Route("demo/controller")]
public sealed class DemoController : ControllerBase
{
    [HttpGet("filter")]
    [TypeFilter(typeof(DemoExceptionFilter))]
    public IActionResult FilterExample() => throw new FormatException("Simulated format error.");

    [HttpPost("validation")]
    public IActionResult Validate(CreateOrder input) => Ok(input);
}

public sealed record CreateOrder(
    [System.ComponentModel.DataAnnotations.Required] string? Reference);
