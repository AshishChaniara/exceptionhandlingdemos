using System.Text.RegularExpressions;

internal sealed record LabeledReport(string Label, string Text);

internal sealed record LabelStatistics(
    int ReportCount, int TokenCount, Dictionary<string, int> WordCounts);

internal sealed record PriorityClassifier(
    Dictionary<string, LabelStatistics> Labels, HashSet<string> Vocabulary)
{
    public static PriorityClassifier Train(IEnumerable<LabeledReport> reports)
    {
        var vocabulary = new HashSet<string>();
        var labels = new Dictionary<string, LabelStatistics>();

        foreach (var group in reports.GroupBy(report => report.Label))
        {
            var counts = new Dictionary<string, int>();
            var tokenCount = 0;
            foreach (var token in group.SelectMany(report => Tokenize(report.Text)))
            {
                counts[token] = counts.GetValueOrDefault(token) + 1;
                vocabulary.Add(token);
                tokenCount++;
            }

            labels.Add(group.Key, new LabelStatistics(group.Count(), tokenCount, counts));
        }

        if (!labels.ContainsKey("urgent") || !labels.ContainsKey("normal") || vocabulary.Count == 0)
            throw new InvalidDataException("Training requires both labels and a non-empty vocabulary.");

        return new PriorityClassifier(labels, vocabulary);
    }

    public string Predict(string text)
    {
        var tokens = Tokenize(text).Where(Vocabulary.Contains).ToArray();
        var reportCount = Labels.Values.Sum(label => label.ReportCount);
        return Labels.Keys.OrderBy(label => label, StringComparer.Ordinal).MaxBy(label =>
        {
            var statistics = Labels[label];
            var logPrior = Math.Log((double)statistics.ReportCount / reportCount);
            // Add-one smoothing gives words absent from this label a nonzero likelihood.
            var denominator = (double)statistics.TokenCount + Vocabulary.Count;
            return logPrior + tokens.Sum(token =>
                Math.Log((statistics.WordCounts.GetValueOrDefault(token) + 1) / denominator));
        })!;
    }

    private static IEnumerable<string> Tokenize(string text) =>
        Regex.Matches(text.ToLowerInvariant(), @"[\p{L}\p{Nd}]+").Select(match => match.Value);
}
