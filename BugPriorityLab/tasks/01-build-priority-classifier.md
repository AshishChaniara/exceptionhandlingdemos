# Build the bug priority classifier

## Before editing

Read [AGENTS.md](../AGENTS.md) for project rules, [Data/AGENTS.md](../Data/AGENTS.md) for TSV rules, and [docs/WORKFLOW.md](../docs/WORKFLOW.md) for the implementation workflow.

## Implementation requirements

- Implement a small Naive Bayes text classifier in C# that predicts `urgent` or `normal` from a bug report.
- Add separate fictional datasets in `Data/train.tsv` and `Data/evaluation.tsv`. Include both labels in each file. Put the label first and the report second, separated by a tab. Use the training file to fit the model and the evaluation file to measure held-out accuracy.
- From `BugPriorityLab`, support `dotnet run -- train`. This command must train the classifier, write a JSON model artifact to `Data/model.json`, print held-out accuracy as correct predictions over total evaluation examples (for example, `Held-out accuracy: 3/4`), and exit.
- Add `POST /predict`. Accept a JSON body such as `{"text":"The app crashes on startup for every user"}` and use the saved model to return HTTP 200 with `{"prediction":"urgent"}` or `{"prediction":"normal"}`.
- Preserve the existing `GET /health` contract.

## Acceptance criteria

- From `BugPriorityLab`, `dotnet build .\BugPriorityLab.csproj` succeeds.
- Run `dotnet run -- train` successfully at least once. Confirm that `Data/model.json` contains valid JSON and that the accuracy denominator matches the number of examples in `Data/evaluation.tsv`.
- Start the API with `dotnet run` after training. Send two fictional reports to `POST /predict`, one expected to return `urgent` and one expected to return `normal`. Confirm HTTP 200 and the expected prediction for each.
- Confirm `GET /health` still returns HTTP 200 with `{"status":"ok"}`.
- Report the verification commands and their results, including the observed accuracy and both prediction responses.
