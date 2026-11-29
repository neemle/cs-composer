[← Contributing](README.md)

# Continuous integration

[Build and test](../../.github/workflows/build.yml) runs on every push and pull request to `main` and on every
release.

```mermaid
flowchart LR
    subgraph verify
        direction TB
        R[Restore locked deps<br/>no Roslyn, no Generator] --> B[Build Release]
        B --> U[Unit tests<br/>+ coverage gate]
        U --> I[Integration tests<br/>+ coverage gate]
        I --> C[Corpus gate]
        C --> P[Render icon · pack]
    end
    verify --> Pub[publish to NuGet]
    verify --> Prune[prune-runs]
    Pub --> Prune
    classDef rel fill:#fde68a,stroke:#b45309,color:#000
    classDef clean fill:#e5e7eb,stroke:#6b7280,color:#000
    class Pub rel
    class Prune clean
```

| Job | Runs on | Does |
|---|---|---|
| verify | push, PR, release | Build, all gates, pack. Reports are uploaded even on failure. |
| publish 🟨 | release only | Pushes the package `verify` built. See [Releasing](releasing.md). |
| prune-runs ⬜ | push to `main`, release | Keeps the newest 20 runs (`KEEP_RUNS`), deletes older ones. |

> [!NOTE]
> Integration tests still run when unit tests fail, so one run shows both.
