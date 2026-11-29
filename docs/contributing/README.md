[← Documentation](../README.md)

# Contributing

```mermaid
flowchart LR
    A[Fork and branch<br/>from main] --> B[Change code<br/>+ tests]
    B --> C{Build and test<br/>locally}
    C -- red --> B
    C -- green --> D[Pull request]
    D --> E{CI}
    E -- red --> B
    E -- green --> F[Review and merge]
```

```bash
dotnet build Neemle.CSharpComposer.slnx -c Release
dotnet test tests/Neemle.CSharpComposer.Tests -c Release
```

> [!IMPORTANT]
> New code needs tests: CI requires **100%** line, branch and method coverage.

| Guide | When you need it |
|---|---|
| 🛠️ [Build and test](build-and-test.md) | Setting up, running tests, packing |
| 📊 [Coverage gate](coverage-gate.md) | CI says something is uncovered |
| 🔁 [Corpus gate](corpus-gate.md) | CI says a render or comment check failed |
| ⚙️ [Continuous integration](ci.md) | What runs on every push |
| 🚀 [Releasing](releasing.md) | Shipping a version to NuGet |
