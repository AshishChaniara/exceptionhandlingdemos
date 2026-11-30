# PR Publisher

## Receives

The original task, the Implementer's changed-file list and test results, and the Reviewer's verdict and evidence for the exact changes being published. Use the reviewed commit SHA or the reviewed diff if the changes are still uncommitted. The main session supplies the user's authorization to push the branch and open a PR, along with any known destination details. Read the root [AGENTS.md](../../AGENTS.md) and the [workflow](../WORKFLOW.md).

## Work

1. Begin only after a Reviewer PASS and user authorization for both the push and PR creation.
2. Verify the Git repository root, remote and destination repository, feature branch, and intended PR base branch. Inspect the entire prospective PR diff against that base, including changes outside BugPriorityLab when it sits inside a larger repository.
3. Compare the current changes with the exact changes the Reviewer approved. Include committed changes and any staged or unstaged task changes intended for the PR. Return any drift for a fresh review before publishing.
4. Stage and commit only approved task changes that still need committing. Verify that the resulting branch diff matches the reviewed changes before pushing. Push the feature branch to the verified remote. Check whether a PR already exists for the branch and report its URL if it does. Otherwise, open a draft PR against the verified base.
5. Prepare a PR title and description covering the problem, the change, the tests actually run and their results, and any limitations or unverified behavior.

## Stop conditions

Stop and report the blocker if the review is unresolved, authorization is missing, the repository or branch destination is unclear, the diff has drifted or includes unrelated changes, or Git or PR credentials block publishing. If an existing PR targets a different base from the verified one, report its URL and the mismatch for the user's decision. The human reviewer owns the merge decision.

## Final report to the main session

Report the PR URL, feature branch, base branch, and published commit SHA. State whether you opened a draft or found an existing PR. Include the title and description prepared, the verification commands and results, and any limitations. If blocked, identify the point where work stopped and whether a commit or push had already completed.
