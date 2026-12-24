# Project specification template

Step 6 of the skill appends a block like this to `project_rules.md`. Fields left empty are asked again next run.

```markdown
## Project decisions (<YYYY-MM-DD>)

- Documentation file: <path>
- Branches built: <list>
- Repository plan: <Free|Team|Enterprise>, visibility <public|private>
- Runners: <GitHub-hosted|self-hosted>
- NuGet source: <url / feed, credential variable name>
- Unit test projects: <list>
- Integration test projects: <list>, needs: <Docker/service containers/none>
- Coverage: tool <...>, threshold <n%|none>, blocking <yes|no>
- Mutation tests: projects <list>, thresholds <high/low/break>, mode <incremental on PR|full>, blocking <yes|no>
- Static analysis: <SonarQube|Roslyn+SARIF|build analyzers>
- Format check: <mode>, informational
- Secret scan: <tool>
- Vulnerability scan: <tools>, blocking severity <...>
- Artifact retention: build <...>, reports <...>, coverage <...>
- Scope: <CI | CI + image | CI + image + deploy>
- Registry / tags / cleanup: <...>
- Triggers: PR <...>; default branch <...>; tag <...>; schedule <...>
- Deploy: <target, auth, approval | none>
- Conscious exceptions: <e.g. multi-stage Dockerfile>
```
```
