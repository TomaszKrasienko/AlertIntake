# Code style

## Always use braces

Always wrap `if`/`else`/loop bodies in braces `{ }`, with each statement on its own line, even for a single statement.

**Why:** Consistent, readable control flow; no one-liners like `if (x) return;` or `if (a) b++; else c++;`.
**How to apply:**

```csharp
if (!validation.IsValid)
{
    throw new ValidationException(validation.Errors);
}
```

## One type per file

Put each top-level type (class, record, interface, enum, struct) in its own file named after the type. The only exception is a private nested type used internally by its containing type.

**Why:** Types are easy to find by file name and diffs stay focused.
**How to apply:** e.g. `AlertmanagerWebhookRequestDto.cs` and `AlertmanagerAlertDto.cs` are separate files even though one contains a list of the other.

## No null checks on non-nullable parameters

Do not null-check parameters of non-nullable reference types (no `ArgumentNullException.ThrowIfNull`), and do not test passing `null!` to them.

**Why:** `Nullable` is enabled and warnings are errors, so the compiler already rejects null; a missing collection is empty, never null.
**How to apply:** Declare external input (e.g. JSON DTO properties) as nullable and map null to an empty value at the boundary (e.g. `alert.Labels ?? new Dictionary<string, string>(StringComparer.Ordinal)`). Guards for real invariants stay allowed (e.g. an empty collection), except empty-string checks in entities (below).

## Name objects after their role

Name fields, parameters and variables so that the name says what the object is: a service carries its role, not the name of the data it works on.

**Why:** `evidence` reads as a piece of data, while the object is a service.
**How to apply:** `EvidenceExecutor evidenceExecutor`, `ILogRetrievalService logRetrievalService`, not `evidence` or `logs`.

## No empty-string checks in entities

Entities do not guard against empty or blank strings (no `ArgumentException.ThrowIfNullOrWhiteSpace`), and there are no tests for passing them.

**Why:** Input is validated at the boundary with FluentValidation; repeating it in entities only adds noise.
**How to apply:** `Incident`, `LogEvidence` and other entities assign the strings they get; validate external input in `<Area>/DTOs/Validators/`.

## No comments that explain the code

Do not add `//` comments that explain what code does or why; names and tests carry the meaning. XML `///` summaries on types and members are allowed.

**Why:** Explaining comments add noise and drift away from the code.
**How to apply:** In `src/` and `tests/`, including `PLAN.md` snippets being turned into code. The `// Arrange`, `// Act` and `// Assert` section markers in tests stay (see `testing.md`). If code needs explaining, rename or extract instead.
