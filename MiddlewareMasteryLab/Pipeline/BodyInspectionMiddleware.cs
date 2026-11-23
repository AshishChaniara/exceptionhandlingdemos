using System.Text;

namespace MiddlewareMasteryLab.Pipeline;

public sealed class BodyInspectionMiddleware(RequestDelegate next)
{
    private const int BodyLimit = 4096;

    public async Task InvokeAsync(HttpContext context, PipelineTrace trace)
    {
        if (context.Request.Path != "/test/stream" || !HttpMethods.IsPost(context.Request.Method))
        {
            await next(context);
            return;
        }

        context.Request.EnableBuffering();
        var sample = new byte[BodyLimit + 1];
        var count = 0;
        while (count < sample.Length)
        {
            var read = await context.Request.Body.ReadAsync(sample.AsMemory(count), context.RequestAborted);
            if (read == 0) break;
            count += read;
        }
        context.Request.Body.Position = 0;
        if (count > BodyLimit)
        {
            trace.Add("Terminal", "Body exceeded the 4 KiB demo limit.");
            context.Response.StatusCode = StatusCodes.Status413PayloadTooLarge;
            await context.Response.WriteAsync("The stream demo accepts up to 4 KiB.");
            return;
        }
        trace.Add("Inbound", $"EnableBuffering inspected {count} bytes and rewound the request body.");

        var original = context.Response.Body;
        await using var buffer = new MemoryStream();
        context.Response.Body = buffer;
        try
        {
            await next(context);
            // This route returns small plain text. Preserve the rest of the site's response semantics.
            if (context.Response.StatusCode == 200 && context.Response.ContentType?.StartsWith("text/plain") == true)
            {
                await buffer.WriteAsync(Encoding.UTF8.GetBytes("\n\n[Footer added by response middleware]"), context.RequestAborted);
                context.Response.ContentLength = buffer.Length;
            }
            trace.Add("Outbound", $"Response wrapper is writing {buffer.Length} bytes.");
            buffer.Position = 0;
            context.Response.Body = original;
            await buffer.CopyToAsync(original, context.RequestAborted);
        }
        finally { context.Response.Body = original; }
    }
}
