---
name: test-execution
description: Finds every test project (unit, integration, e2e and others) and runs them in parallel, one test-runner subagent per project, each with its own script stored in the skill folder. Use when the user invokes /test-execution [name filter], or asks to run the tests, all tests or the tests of some kind or project ("uruchom testy", "odpal testy", "sprawdź czy testy przechodzą", "run integration tests").
---

# test-execution

Runs all tests of the repository, one subagent per test project, at the same time. Language follows `CLAUDE.md`. Invoking this skill is the user's request to use subagents.

## Scripts

```
.claude/skills/test-execution/scripts/
├── discover.sh          # finds test projects, writes missing scripts, flags stale ones
└── projects/
    └── <Project>.sh     # runs the tests of one project, header: # test-project: <path>
```

## Process

### 1. Discover

- Run `.claude/skills/test-execution/scripts/discover.sh`.
- `CREATED`: mention the new script in the report.
- `STALE`: delete that script (the project is gone) and mention it.
- `discover.sh` sees only .NET projects. Also look for other tests (e.g. `package.json` test scripts, Playwright or Cypress config, Postman collections with assertions). For each one without a script, write `projects/<name>.sh` in the same shape: `# test-project: <path>` header, `cd` to the repository root, `exec` the test command, executable.
- Tests that need something not running (database, service, browser, secrets) are still listed. Do not start infrastructure or provide credentials without asking.

### 2. Apply the filter

- With an argument or a request such as "only integration tests", keep the matching scripts. No match: show the list and stop.

### 3. Build once

- Run `dotnet build AlertIntake.slnx`. Parallel builds of shared projects lock each other's files, so subagents must not build.
- A test project outside the solution is built here too.
- Build failed: report the errors and stop.

### 4. Run in parallel

- Launch one `test-runner` subagent per script, **all in a single message**, so they run at the same time.
- Prompt for each: the script path and the options, `--no-build` for .NET scripts, none for other scripts.
- Wait for all of them. Never guess the result of an agent that has not reported.

### 5. Report

- One table: project, result, passed, failed, skipped, duration. Then the total.
- Under it, one bullet per failed test with its cause. No raw logs.
- A project that did not run counts as failed.
- Do not fix failures unless the user asks.
