namespace ExceptionLab.CSharp;

public sealed record DemoResult(string[] Steps);

public static class LanguageExamples
{
    public static DemoResult Catch(int divisor)
    {
        try
        {
            return new([$"42 / {divisor} = {42 / divisor}"]);
        }
        catch (DivideByZeroException ex)
        {
            return new([$"Caught {ex.GetType().Name}", "Recovered locally."]);
        }
    }

    public static DemoResult Multiple(string input)
    {
        try
        {
            int count = int.Parse(input);
            ArgumentOutOfRangeException.ThrowIfNegative(count);
            return new([$"Accepted {count}."]);
        }
        catch (FormatException)
        {
            return new(["FormatException: enter a whole number."]);
        }
        catch (OverflowException)
        {
            return new(["OverflowException: the number exceeds Int32 limits."]);
        }
        catch (ArgumentOutOfRangeException)
        {
            return new(["ArgumentOutOfRangeException: enter a nonnegative number."]);
        }
    }

    public static DemoResult Filter(bool retryable)
    {
        try
        {
            throw new DemoDependencyException(retryable);
        }
        catch (DemoDependencyException ex) when (ex.Retryable)
        {
            return new(["The when filter matched.", "The caller can try again."]);
        }
        catch (DemoDependencyException)
        {
            return new(["The when filter declined.", "The following catch handled the failure."]);
        }
    }

    public static DemoResult Cleanup()
    {
        var steps = new List<string>();
        try
        {
            using var resource = new DemoResource(steps);
            steps.Add("Resource acquired.");
            throw new IOException("Simulated read failure.");
        }
        catch (IOException)
        {
            steps.Add("IOException caught.");
        }
        finally
        {
            steps.Add("Outer finally executed.");
        }

        return new(steps.ToArray());
    }

    public static DemoResult Rethrow()
    {
        try
        {
            ReadWithRethrow();
            return new(["Read completed."]);
        }
        catch (IOException ex)
        {
            return new(["Inner catch used throw;.", $"Original method preserved: {ex.StackTrace?.Contains(nameof(ReadRecord))}."]);
        }
    }

    private static void ReadWithRethrow()
    {
        try
        {
            ReadRecord();
        }
        catch (IOException)
        {
            throw;
        }
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static void ReadRecord() => throw new IOException("Simulated read failure.");

    public static DemoResult Wrap()
    {
        try
        {
            ReadSettings();
            return new(["Settings loaded."]);
        }
        catch (SettingsException ex)
        {
            return new([ex.Message, $"Inner exception: {ex.InnerException?.GetType().Name}"]);
        }
    }

    private static void ReadSettings()
    {
        try
        {
            _ = int.Parse("invalid");
        }
        catch (FormatException ex)
        {
            throw new SettingsException("Settings could not be loaded.", ex);
        }
    }

    public static async Task<DemoResult> AsyncFailure()
    {
        try
        {
            await FailAfterYield();
            return new(["Task completed."]);
        }
        catch (InvalidOperationException)
        {
            return new(["The task faulted after yielding.", "The exception surfaced at await."]);
        }
    }

    private static async Task FailAfterYield()
    {
        await Task.Yield();
        throw new InvalidOperationException("Simulated asynchronous failure.");
    }

    public static async Task<DemoResult> ParallelFailures()
    {
        Task combined = Task.WhenAll(
            Task.FromException(new IOException("File read failed.")),
            Task.FromException(new InvalidOperationException("Operation failed.")));

        try
        {
            await combined;
            return new(["Both tasks completed."]);
        }
        catch (Exception ex)
        {
            return new([$"await surfaced {ex.GetType().Name}.",
                .. combined.Exception!.InnerExceptions.Select(error => error.GetType().Name)]);
        }
    }

    public static async Task<DemoResult> Cancel(CancellationToken requestAborted)
    {
        using var source = CancellationTokenSource.CreateLinkedTokenSource(requestAborted);
        source.Cancel();

        try
        {
            await Task.Delay(TimeSpan.FromSeconds(1), source.Token);
            return new(["Task completed."]);
        }
        catch (OperationCanceledException) when (source.IsCancellationRequested && !requestAborted.IsCancellationRequested)
        {
            return new(["The demo canceled its own operation.", "OperationCanceledException was handled locally."]);
        }
    }

    private sealed class DemoResource(List<string> steps) : IDisposable
    {
        public void Dispose() => steps.Add("Dispose ran while leaving the using scope.");
    }

    private sealed class DemoDependencyException(bool retryable) : Exception
    {
        public bool Retryable { get; } = retryable;
    }

    private sealed class SettingsException(string message, Exception innerException) : Exception(message, innerException);
}
