using System.Text.Json;
using Microsoft.Extensions.DependencyInjection.Extensions;

if (args is ["train"])
{
    var dataDirectory = Path.Combine(Directory.GetCurrentDirectory(), "Data");
    var training = ReadReports(Path.Combine(dataDirectory, "train.tsv"));
    var evaluation = ReadReports(Path.Combine(dataDirectory, "evaluation.tsv"));
    var trainedModel = PriorityClassifier.Train(training);
    var correct = evaluation.Count(report => trainedModel.Predict(report.Text) == report.Label);

    File.WriteAllText(Path.Combine(dataDirectory, ModelFile), JsonSerializer.Serialize(trainedModel));
    Console.WriteLine($"Held-out accuracy: {correct}/{evaluation.Length}");
    return;
}

BuildApi(WebApplication.CreateBuilder(args)).Run();

static LabeledReport[] ReadReports(string path) =>
    File.ReadLines(path).Select((line, index) =>
    {
        var fields = line.Split('\t');
        if (fields.Length != 2 || fields[0] is not ("urgent" or "normal") ||
            string.IsNullOrWhiteSpace(fields[1]))
            throw new InvalidDataException($"Invalid TSV row at {path}:{index + 1}.");

        return new LabeledReport(fields[0], fields[1]);
    }).ToArray();

record PredictionRequest(string? Text);

partial class Program
{
    private const string ModelFile = "model.json";
    private const int MaxReportLength = 2_000;

    internal static WebApplication BuildApi(WebApplicationBuilder builder)
    {
        var modelPath = Path.Combine(builder.Environment.ContentRootPath, "Data", ModelFile);
        builder.Services.TryAddSingleton<ModelLoader>(_ => () => PredictionService.LoadModel(modelPath));
        builder.Services.AddSingleton<PredictionService>();

        var app = builder.Build();
        app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
        app.MapPost("/predict", (PredictionRequest request, PredictionService predictions) =>
        {
            if (string.IsNullOrWhiteSpace(request.Text))
                return Results.BadRequest(new { error = "Provide a non-empty text field." });

            if (request.Text.Length > MaxReportLength)
                return Results.BadRequest(new { error = "Bug reports must be 2,000 characters or fewer." });

            var prediction = predictions.Predict(request.Text);
            return prediction is null
                ? Results.Problem("Train the model with dotnet run -- train.", statusCode: 503)
                : Results.Ok(new { prediction });
        });
        return app;
    }
}
