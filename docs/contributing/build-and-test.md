[← Contributing](README.md)

# Build and test

```mermaid
flowchart LR
    SDK10([.NET 10 SDK]) --> build[build] & test[test]
    SDK11([.NET 11 SDK]) -.-> cs15[C# 15 and preview<br/>compiler tests]
    Docker([Docker]) --> pack[pack]
```

| Task | Command |
|---|---|
| Build | `dotnet build Neemle.CSharpComposer.slnx -c Release` |
| Test everything | `dotnet test tests/Neemle.CSharpComposer.Tests -c Release` |
| Test one category | add `--filter Category=Unit` |
| Pack | `dotnet pack src/Neemle.CSharpComposer -c Release` |
| Render only the icon | `dotnet msbuild src/Neemle.CSharpComposer/Neemle.CSharpComposer.csproj -t:RenderPackageIcon` |

## Test categories

| Category | Holds | Gate |
|---|---|---|
| `Unit` | Tests of single features | [Coverage](coverage-gate.md) |
| `Integration` | Wider tests, incl. the real C# compiler | [Coverage](coverage-gate.md) |
| `Corpus` | Round trips of the repository's own source | [Corpus](corpus-gate.md) |

> [!WARNING]
> Every test class needs exactly **one** class-level `[Trait("Category", …)]`. Without it the class runs in no
> filtered run, so `TestCategoryTests` fails.

## Good to know

- `global.json` pins .NET 10: coverlet misses branches in .NET 11 builds.
- .NET 11 installed separately? Set `COMPOSER_TEST_DOTNET11` to its `dotnet`.
- Pack renders `assets/icon.svg` to PNG in a pinned Alpine image (NuGet takes only PNG). Rendered again only when
  the SVG changes.
- Compiler integration lives in [Neemle.GeneratorEngine](https://github.com/ratushnyi-labs/generator-engine).
