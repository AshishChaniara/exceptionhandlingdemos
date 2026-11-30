using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace BugPriorityLab.Checks;

internal static class PredictionChecks
{
    private const string UrgentReport = "Checkout crashes and blocks every payment";
    private const string NormalReport = "The settings tooltip contains a typo";
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    public static async Task Main()
    {
        using var missingRoot = new ModelFixture();
        await CheckMissingAndRecovery(missingRoot);
        Console.WriteLine("PASS: health without model, missing model, and recovery on the same app");

        using var concurrentRoot = new ModelFixture();
        concurrentRoot.WriteModel();
        await CheckConcurrentFirstRequests(concurrentRoot);
        Console.WriteLine("PASS: concurrent first requests and repeated predictions reuse one load");
    }

    private static async Task CheckMissingAndRecovery(ModelFixture fixture)
    {
        // Exercise the production registration and disk loader in this scenario.
        var (app, server) = await StartApp(fixture.Root);
        await using var runningApp = app;

        Equal((200, "{\"status\":\"ok\"}"), await server.SendAsync("/health"));
        var missing = await server.SendAsync("/predict", UrgentReport);
        Equal(503, missing.Status);
        using var problem = JsonDocument.Parse(missing.Body);
        Equal("Train the model with dotnet run -- train.", problem.RootElement.GetProperty("detail").GetString());
        Directory.CreateDirectory(Path.GetDirectoryName(fixture.ModelPath)!);
        Equal(503, (await server.SendAsync("/predict", UrgentReport)).Status);

        fixture.WriteModel();
        Equal((200, "{\"prediction\":\"urgent\"}"), await server.SendAsync("/predict", UrgentReport));
        File.Delete(fixture.ModelPath);
        Equal((200, "{\"prediction\":\"normal\"}"), await server.SendAsync("/predict", NormalReport));
    }

    private static async Task CheckConcurrentFirstRequests(ModelFixture fixture)
    {
        var loadCount = 0;
        var enteredLoad = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var releaseLoad = new ManualResetEventSlim();
        using var otherRequestsBinding = new CountdownEvent(3);
        var (app, server) = await StartApp(fixture.Root, () =>
        {
            Interlocked.Increment(ref loadCount);
            enteredLoad.TrySetResult();
            if (!releaseLoad.Wait(Timeout))
                throw new TimeoutException("Test did not release the model loader.");
            return PredictionService.LoadModel(fixture.ModelPath);
        });
        await using var runningApp = app;

        Equal((200, "{\"status\":\"ok\"}"), await server.SendAsync("/health"));
        Equal(400, (await server.SendAsync("/predict", " ")).Status);
        Equal(0, Volatile.Read(ref loadCount));

        var first = Task.Run(() => server.SendAsync("/predict", UrgentReport));
        Task<(int Status, string Body)>[] others;
        try
        {
            await enteredLoad.Task.WaitAsync(Timeout);
            others = Enumerable.Range(0, otherRequestsBinding.InitialCount)
                .Select(_ => Task.Factory.StartNew(
                    () => server.SendAsync("/predict", NormalReport, () => otherRequestsBinding.Signal()),
                    CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default).Unwrap())
                .ToArray();
            if (!otherRequestsBinding.Wait(Timeout))
                throw new TimeoutException("Concurrent requests did not reach request binding.");
        }
        finally
        {
            releaseLoad.Set();
        }

        Equal((200, "{\"prediction\":\"urgent\"}"), await first.WaitAsync(Timeout));
        foreach (var response in await Task.WhenAll(others).WaitAsync(Timeout))
            Equal((200, "{\"prediction\":\"normal\"}"), response);
        Equal((200, "{\"prediction\":\"urgent\"}"), await server.SendAsync("/predict", UrgentReport));
        Equal(1, Volatile.Read(ref loadCount));
        Console.WriteLine("Observed model loads: 1 across 5 prediction requests");
    }

    private static async Task<(WebApplication App, InProcessServer Server)> StartApp(
        string root, ModelLoader? loader = null)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { ContentRootPath = root });
        builder.Logging.ClearProviders();
        var server = new InProcessServer();
        builder.Services.AddSingleton<IServer>(server);
        if (loader is not null)
            builder.Services.AddSingleton(loader);
        var app = global::Program.BuildApi(builder);
        try
        {
            await app.StartAsync();
            return (app, server);
        }
        catch
        {
            await app.DisposeAsync();
            throw;
        }
    }

    private static void Equal<T>(T expected, T actual)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            throw new InvalidOperationException($"Expected {expected}, got {actual}.");
    }

    private sealed class ModelFixture : IDisposable
    {
        public string Root { get; } = Directory.CreateTempSubdirectory("priority-check-").FullName;
        public string ModelPath => Path.Combine(Root, "Data", "model.json");

        public void WriteModel()
        {
            var model = PriorityClassifier.Train(
                [new LabeledReport("urgent", UrgentReport), new LabeledReport("normal", NormalReport)]);
            Directory.CreateDirectory(Path.GetDirectoryName(ModelPath)!);
            File.WriteAllText(ModelPath, JsonSerializer.Serialize(model));
        }

        public void Dispose()
        {
            var dataDirectory = Path.GetDirectoryName(ModelPath)!;
            if (Directory.Exists(dataDirectory))
            {
                File.Delete(ModelPath);
                Directory.Delete(dataDirectory);
            }
            Directory.Delete(Root);
        }
    }
}
