[← Contributing](README.md)

# Coverage gate

**100%** line, branch and method coverage, for `Unit` and `Integration` separately.

```mermaid
flowchart LR
    T[dotnet test<br/>one category<br/>+ coverage] --> X[(coverage.cobertura.xml)]
    X --> G[[tools/CoverageGate.cs]]
    G -- all 100% --> OK([exit 0 ✅])
    G -- gaps listed --> FAIL([exit 1 ❌])
    G -- no or many reports,<br/>bad arguments --> ERR([exit 2 ⚠️])
```

```bash
dotnet test tests/Neemle.CSharpComposer.Tests -c Release --filter Category=Unit \
    --settings tests/coverage.runsettings --collect:"XPlat Code Coverage" --results-directory .dev-temp/results/unit
dotnet run tools/CoverageGate.cs -- .dev-temp/results/unit Unit
```

> [!TIP]
> Swap `Unit` for `Integration` in both lines. Use an empty results directory each time, and run from the repository
> root so `global.json` picks .NET 10.

[`CoverageGate.cs`](../../tools/CoverageGate.cs) is a file-based app with no dependencies beyond the .NET base class
library; it is not part of the solution or the package.
