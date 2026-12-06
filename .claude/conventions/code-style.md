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
