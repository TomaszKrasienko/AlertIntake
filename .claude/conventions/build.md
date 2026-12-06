# Build

## Central package management and shared build settings

Package versions live only in `Directory.Packages.props` (`ManagePackageVersionsCentrally`); `.csproj` files reference packages without `Version`. Shared build settings (`TargetFramework`, `Nullable`, `ImplicitUsings`, `TreatWarningsAsErrors`) live in the root `Directory.Build.props`; test-wide packages and settings (xUnit, Shouldly, test SDK, `IsPackable=false`, global `using Xunit`; no coverage collector) live in `tests/Directory.Build.props`.

**Why:** One place to bump a version or change a build setting; project files only state what is specific to them.
**How to apply:** Add a package by adding `<PackageVersion>` to `Directory.Packages.props` (in the matching labeled group) and a version-less `<PackageReference>` to the project. Keep related package lines aligned (e.g. all ASP.NET Core / Microsoft.Extensions 10.0.x on the same patch).

## Warnings are errors

`TreatWarningsAsErrors` is on for every project. Fix warnings (including NuGet audit warnings such as `NU1903`) instead of suppressing them.

**Why:** A clean build stays clean; vulnerable dependencies block the build instead of being ignored.
**How to apply:** For a vulnerable transitive package, bump the direct dependency to a version that pulls a fixed one; suppress only with the user's explicit consent and a comment explaining why.

## Code style and analyzers run in the build

`.editorconfig` defines code style and naming; `EnforceCodeStyleInBuild` makes its rules run in `dotnet build`, and Meziantou.Analyzer runs in every project (both in `Directory.Build.props`). With `TreatWarningsAsErrors`, any finding fails the build.

**Why:** Style and common pitfalls (e.g. string comparisons without an explicit comparer) are caught by the build, not by review.
**How to apply:** Fix findings in code (e.g. `new Dictionary<string, string>(StringComparer.Ordinal)`, `string.Equals(a, b, StringComparison.Ordinal)`); change a rule's severity in `.editorconfig` only with the user's consent.
