[← Contributing](README.md)

# Corpus gate

Every `.cs` file in `src/` and `tests/` must survive parse → render → re-parse without changing meaning or losing a
comment.

```mermaid
flowchart TD
    F[Each .cs file] --> P[Parse]
    P --> A{{OWN-a}}
    P --> U[Render untouched]
    P --> S[Sample up to 5 nodes<br/>per variant]
    S --> E[detach · remove · move]
    E --> R[Render edited]
    U --> RP1[Re-parse]
    R --> RP2[Re-parse]
    RP1 --> C1{{P3 · OWN-c · IDEM}}
    RP2 --> C2{{P3 · OWN-b · OWN-c · IDEM}}
```

| Check | Passes when |
|---|---|
| OWN-a | Comments in the source = comments in the model |
| OWN-b | An edit keeps every comment (a removal drops exactly the removed ones) |
| OWN-c | Each comment keeps its owner, placement and text after re-parse |
| P3 | Re-parse gives the same tree, coverage and diagnostics |
| IDEM | Rendering the re-parse gives the same text |

> [!NOTE]
> An edit the library **refuses** is fine. A render that **fails**, `EMIT001` included, is a violation.

## Run it

```bash
CORPUS_GATE_FILES="Model/CsBody.cs;Tests/LoopTests.cs" CORPUS_GATE_REPORT=.dev-temp/corpus-gate.json \
    dotnet test tests/Neemle.CSharpComposer.Tests -c Release --filter Category=Corpus
```

| Variable | Values | Default |
|---|---|---|
| `CORPUS_GATE_FILES` | path fragments, `;`-separated | all |
| `CORPUS_GATE_VARIANTS` | `detach`, `remove`, `move` (`,`-separated) or `none` | all three |
| `CORPUS_GATE_NODES_PER_FILE` | number or `all` | 5 |
| `CORPUS_GATE_UNTOUCHED` | `formatted` or `none` | `formatted` |
| `CORPUS_GATE_ENFORCE` | `all` · `untouched` · `none` | `none` (report only) |
| `CORPUS_GATE_SEED` | any number | 29 |
| `CORPUS_GATE_PARALLELISM` | worker count | CPU count |
| `CORPUS_GATE_REPORT` | JSON report path | none |

## Where it runs

| | Nodes per file | Fails on |
|---|---|---|
| CI step, every push (~1 min) | 5 | any violation |
| **Corpus gate (full)**, manual workflow | 25 or `all` | any violation, unless `enforce: none` |

CI uploads the report as the `corpus-gate` artifact: counts, top violations with examples, timings.
