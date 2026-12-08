# Contributing to Worklligent

This document defines the shared Git workflow used across the Worklligent repositories.

These conventions apply to:
- `swe`
- `task-queue`
- `bff`
- `gateway`
- `ui`
- `java-sdk`

Repository-specific build, test, and code-style instructions should be documented in that repository's README or additional contributor documentation.

## 1. Branch naming

Create a separate branch for each ClickUp task. Use this format:

```text
<type>/CU-<clickup-task-id>-<short-description>
```

Examples:

```text
feature/CU-123r7ktkfn7-user-auth
fix/CU-123r7ktkfn7-login-error
docs/CU-123r7ktkfn7-api-documentation
test/CU-123r7ktkfn7-auth-tests
refactor/CU-123r7ktkfn7-cleanup
ci/CU-123r7ktkfn7-github-actions
chore/CU-123r7ktkfn7-update-config
```

Allowed branch types:

| Type | Use it for |
|---|---|
| `feature` | A new feature |
| `fix` | A bug fix |
| `docs` | Documentation-only changes |
| `test` | Adding or updating tests |
| `refactor` | Code restructuring without intended behavior changes |
| `ci` | CI/CD configuration and workflows |
| `chore` | Maintenance and repository housekeeping |

Guidelines:
- Use lowercase letters and hyphens.
- Keep the description short and meaningful.
- Include the ClickUp task ID exactly as shown in ClickUp.
- Do not commit directly to the default branch.
- Start from the latest default branch before creating your task branch.

## 2. Commit messages

Use the Conventional Commits format:

```text
<type>(<scope>): <short description>
```

Examples:

```text
feat(auth): add JWT authentication
fix(gateway): handle connection timeout
docs(devops): document local compose setup
test(queue): add retry mechanism tests
ci(java-sdk): add build workflow
chore(infra): update compose configuration
```

Common commit types:

| Type | Meaning |
|---|---|
| `feat` | Add a feature |
| `fix` | Fix a bug |
| `docs` | Documentation |
| `test` | Tests |
| `refactor` | Refactoring |
| `ci` | CI/CD changes |
| `chore` | Maintenance |

Use a concise, imperative description (for example, `add healthcheck`, not `added healthcheck`). Use a scope when it helps identify the affected component.

The branch name is the primary place to include the ClickUp task ID. Including the ID in the commit message is optional.

## 3. Pull requests

- Open a Pull Request (PR) from your task branch into the repository's agreed target branch.
- Use the PR template in `.github/pull_request_template.md`.
- In the PR title, use this format:

```text
[WL-<work-package-id>] <short description>
```

Example:

```text
WL-OPS-003 Java Build & CI Pipeline
```

- Link the relevant ClickUp task in the PR description when possible.
- Explain what changed and how it was tested.
- Request review from the appropriate teammate or code owner.
- Address review feedback before merging.
- Do not merge your own PR unless the team has explicitly agreed to that workflow.

## 4. Basic workflow

Replace `<default-branch>` below with the repository's actual default branch name (for example, `main`), and replace the task ID and description with your own.

```bash
git switch <default-branch>
git pull origin <default-branch>

git switch -c feature/CU-<clickup-task-id>-<short-description>

# Make your changes

git add .
git commit -m "feat(scope): describe the change"
git push -u origin feature/CU-<clickup-task-id>-<short-description>
```

Then open a PR on GitHub and complete the template.

## 5. Important notes

- Never include secrets, credentials, API keys, private keys, or `.env` files in commits.
- Keep each PR focused on one ClickUp task where practical.
- Do not assume every repository uses the same build or test commands; follow that repository's README.
- Agree with the team on the target branch and required reviewers before enabling branch protection rules.
