using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;

namespace BugPriorityLab.Checks;

// Runs requests through ASP.NET Core routing, binding and response writing without a socket.
internal sealed class InProcessServer : IServer
{
    private Func<IFeatureCollection, Task> dispatch = null!;

    public IFeatureCollection Features { get; } = new FeatureCollection();

    public Task StartAsync<TContext>(IHttpApplication<TContext> app, CancellationToken cancellationToken)
        where TContext : notnull
    {
        dispatch = async features =>
        {
            var context = app.CreateContext(features);
            Exception? error = null;
            try
            {
                await app.ProcessRequestAsync(context);
            }
            catch (Exception exception)
            {
                error = exception;
                throw;
            }
            finally
            {
                app.DisposeContext(context, error);
            }
        };
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public void Dispose() { }

    public async Task<(int Status, string Body)> SendAsync(
        string path, string? text = null, Action? onBodyBinding = null)
    {
        using var input = new MemoryStream(text is null ? [] : JsonSerializer.SerializeToUtf8Bytes(new { text }));
        using var output = new MemoryStream();
        var request = new HttpRequestFeature
        {
            Method = text is null ? HttpMethods.Get : HttpMethods.Post,
            Path = path,
            Body = input
        };
        if (text is not null)
            request.Headers.ContentType = "application/json";

        var response = new HttpResponseFeature();
        var features = new FeatureCollection();
        features.Set<IHttpRequestFeature>(request);
        features.Set<IHttpRequestBodyDetectionFeature>(new RequestBodyDetection(text is not null, onBodyBinding));
        features.Set<IHttpResponseFeature>(response);
        features.Set<IHttpResponseBodyFeature>(new StreamResponseBodyFeature(output));
        await dispatch(features);
        return (response.StatusCode, Encoding.UTF8.GetString(output.ToArray()));
    }

    private sealed class RequestBodyDetection(bool canHaveBody, Action? onBodyBinding)
        : IHttpRequestBodyDetectionFeature
    {
        private Action? notify = onBodyBinding;

        public bool CanHaveBody
        {
            get
            {
                Interlocked.Exchange(ref notify, null)?.Invoke();
                return canHaveBody;
            }
        }
    }
}
