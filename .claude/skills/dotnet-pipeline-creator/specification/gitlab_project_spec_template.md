# Project specification template

Step 6 of the skill appends a block like this to `project_rules.md`. Fields left empty are asked again next run.

```markdown
## Project decisions (<YYYY-MM-DD>)

- Documentation file: <path>
- Branches built: <list>
- GitLab tier: <Free|Premium|Ultimate>
- Runners: <executor, distributed cache yes/no>
- NuGet source: <url / feed, credential variable name>
- Unit test projects: <list>
- Integration test projects: <list>, needs: <DinD/db/none>
- Coverage: tool <...>, threshold <n%|none>, blocking <yes|no>
- Mutation tests: projects <list>, thresholds <high/low/break>, mode <incremental on MR|full>, blocking <yes|no>
- Static analysis: <SonarQube|Roslyn+SARIF|build analyzers>
- Format check: <mode>, informational
- Secret scan: <tool>
- Vulnerability scan: <tools>, blocking severity <...>
- Artifact lifetime: build <...>, reports <...>, coverage <...>
- Scope: <CI | CI + image | CI + image + deploy>
- Registry / tags / cleanup: <...>
- Triggers: MR <...>; default branch <...>; tag <...>; schedule <...>
- Deploy: <target, auth, approval | none>
- Conscious exceptions: <e.g. multi-stage Dockerfile>
```
```
