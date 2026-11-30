# Coding agent workflow

Consult this guide at the start of a coding task. Read the project-root `AGENTS.md` and any instructions in the folders the task touches.

1. **Inspect the task.** Identify the expected outcome and scope. Read the relevant code, API contracts, and existing checks.
2. **Plan the change.** Identify which files need edits and which checks will show that the task is complete. Account for any API contracts that need to be preserved.
3. **Capture a baseline when relevant.** Before editing, run the check that exercises the current behavior and record its result. For example, if changing API startup, check the status code and body returned by `GET /health`. For a documentation-only task, inspect the existing instructions.
4. **Edit.** Make the changes needed for the task. Follow the instructions for each affected folder and reuse existing project patterns where they fit.
5. **Verify.** Run the planned checks and compare the results with the expected outcome and any recorded baseline. For code changes, build from `BugPriorityLab` with `dotnet build .\BugPriorityLab.csproj` and exercise the affected behavior where practical.
6. **Report.** Summarize what changed, list the verification commands you ran and their results, and identify anything that remains unverified.

## Sequential agent workflow

For a multi-agent task, the main session coordinates the handoffs. It starts each stage as a distinct agent and provides the original task, the applicable project instructions, and the role file. Wait for each agent to finish before starting the next.

1. Start the [Planner](agents/planner.md). Give it the task and the project paths it needs to inspect. Collect its work item and implementation handoff.
2. Start the [Implementer](agents/implementer.md). Forward the Planner's full handoff and ask the Implementer to make and verify the change. Collect its review handoff.
3. Start the [Reviewer](agents/reviewer.md). Forward the work item and the Implementer's full handoff. Give the Reviewer access to the resulting workspace so it can inspect the changes and verify each criterion independently.
4. Start the [PR Publisher](agents/pr-publisher.md) only after the Reviewer gives a PASS for the exact changes and the user authorizes both pushing the branch and opening a PR. Forward the original task, the Implementer's changed-file list and test results, the Reviewer's verdict and reviewed commit or diff, and any destination details the user provided.

The main session reports the handoffs and review verdict. For review-only tasks, finish after step three. If review is unresolved or publishing authorization is missing, stop before starting the PR Publisher. If the Publisher reports drift, send the current changes back to the Reviewer and wait for a fresh PASS. If the destination is unclear, the diff contains unrelated changes, or credentials block publishing, report the blocker and stop until it is resolved.

When publishing succeeds, relay the PR URL, branch, and commit SHA. The human reviewer decides whether to merge. If subagents are unavailable, tell the user before beginning the workflow.
