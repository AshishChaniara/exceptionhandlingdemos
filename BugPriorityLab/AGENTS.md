# BugPriorityLab agent instructions

## Build

From the `BugPriorityLab` directory, run:

```powershell
dotnet build .\BugPriorityLab.csproj
```

## Project rules

- Preserve existing API contracts unless the task explicitly changes them. For example, `GET /health` returns HTTP 200 with `{"status":"ok"}`.
- Use only fictional bug reports in examples, tests, and training data.

## Verification

- In your final response, list the verification commands you ran and report each result. If you ran none, say so.
