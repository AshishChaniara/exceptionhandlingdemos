using System.Text.Json;

internal delegate PriorityClassifier ModelLoader();

internal sealed class PredictionService(ModelLoader loadModel)
{
    private readonly object modelLock = new();
    private PriorityClassifier? model;

    public string? Predict(string text) => GetModel()?.Predict(text);

    private PriorityClassifier? GetModel()
    {
        lock (modelLock)
        {
            if (model is not null)
                return model;

            try
            {
                model = loadModel();
                return model;
            }
            catch (FileNotFoundException)
            {
                return null;
            }
            catch (DirectoryNotFoundException)
            {
                return null;
            }
        }
    }

    internal static PriorityClassifier LoadModel(string path)
    {
        using var file = File.OpenRead(path);
        return JsonSerializer.Deserialize<PriorityClassifier>(file)
            ?? throw new InvalidDataException("The model artifact does not contain a model.");
    }
}
