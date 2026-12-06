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
