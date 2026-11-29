# Contributing

## Build and test

```bash
dotnet build Neemle.CSharpComposer.slnx -c Release
dotnet test tests/Neemle.CSharpComposer.Tests -c Release
```

`dotnet pack` needs Docker. NuGet accepts only PNG icons, so packing renders `assets/icon.svg` to PNG with
`rsvg-convert` in the official Alpine image (pinned by digest in the project file); nothing else has to be installed.
Build and test do not need Docker. To render only the icon, as CI does in its own step:

```bash
dotnet msbuild src/Neemle.CSharpComposer/Neemle.CSharpComposer.csproj -t:RenderPackageIcon
```

The PNG is written to `.dev-temp/obj/Neemle.CSharpComposer/icon/icon.png` and is rendered again only when the SVG
changes.

Install both .NET 10 and .NET 11 SDKs for the full compiler test suite. When .NET 11 is installed separately,
set `COMPOSER_TEST_DOTNET11` to its `dotnet` executable. CI installs both SDKs. `global.json` builds the repository
with the .NET 10 SDK: coverlet does not report branches of .NET 11 SDK builds reliably, and CI requires 100% line,
branch and method coverage from the unit and the integration tests separately. The C# 15 compiler tests build their
generated projects outside the repository, so they still use the .NET 11 SDK.

To run one category and its coverage gate as CI does, pass `--filter Category=Unit` (or `Category=Integration`) with
the coverage settings, then run the gate on the results directory with the same category name:

```bash
dotnet test tests/Neemle.CSharpComposer.Tests -c Release --filter Category=Unit \
    --settings tests/coverage.runsettings --collect:"XPlat Code Coverage" --results-directory .dev-temp/results/unit
dotnet run tools/CoverageGate.cs -- .dev-temp/results/unit Unit
```

The gate, [`tools/CoverageGate.cs`](tools/CoverageGate.cs), is a C# file-based app that uses only the .NET base class
library, so it needs nothing beyond the .NET 10 SDK. Run it from the repository root so that `global.json` selects that
SDK. It is not part of the solution or the package. It expects exactly one `coverage.cobertura.xml` in the results
directory, ignoring the copies the TRX logger puts under an `In/` directory, so use an empty directory for each run. It
prints line, branch and method coverage, lists the uncovered lines, branches and methods, and exits with 1 unless all
three are 100%. It exits with 2 on a usage error, a missing report or package, or a results directory that does not hold
exactly one report.

Every test class carries exactly one class-level `[Trait("Category", "Unit")]`, `[Trait("Category", "Integration")]` or
`[Trait("Category", "Corpus")]`. A class without one would run in no filtered run and drop out of the gates.
`TestCategoryTests` enforces this: it fails when a test class has no Category trait, several or an unknown one, when a
test method sets its own, or when a category holds no tests.

The `Corpus` category holds the corpus gate, `CorpusPropertyGateTests`. It runs over every `src/**` and `tests/**`
`.cs` file, which the test project embeds, and checks these properties:
- OWN-a: the comments lexed from the source equal the comments of the parsed model, plus the comments inside opaque and
  inactive text and on directive lines. Text is compared line by line with surrounding whitespace trimmed.
- P3: re-parsing the output gives the same coverage and diagnostic codes and a tree equal to the intended model. Added
  parentheses and an `else` braced around one statement are treated as transparent.
- OWN-b: after an edit, the model's comments are the original's. For a removal, they are the original's minus exactly
  the removed subtree's.
- OWN-c: every comment of the re-parse has the same owner, placement and text as in the intended model.
- IDEM: rendering the re-parse gives the same text again.

It checks P3, OWN-c and IDEM once per file on the untouched parse, rendered as every render formats it (with
`SortUsings` off, since sorting reorders the model). It also edits a small seeded sample of nodes per file, at most 5
per variant and one per node kind, and checks P3, OWN-b, OWN-c and IDEM after each edit. The variants are `detach`
(replace the node with `node.Detach()`), `remove` (remove a list item) and `move` (move a list item to the start of its
list). An edit that the library refuses (a validation error) counts as rejected, not as a violation; a render that
fails, `EMIT001` included, is a violation. Source layout is not part of any property: output is not compared with the
source bytes.

CI runs the gate as its own step, without coverage collection, so the Unit and Integration coverage gates never depend
on corpus content; it takes about a minute. The step is enforcing for every property and variant: any OWN-a violation,
and any render error, reparse error or P3, OWN-b, OWN-c or IDEM violation of the untouched render or of any sampled
edit fails it. It writes `corpus-gate.json`, which holds counts per property and variant, the most frequent violation
patterns with examples, and timings. CI uploads that file as the `corpus-gate` artifact. Infrastructure errors always
fail the run. The manual `Corpus gate (full)` workflow runs the same gate in one job with a larger sample, 25 nodes per
file and variant by default (`all` edits every eligible node), and is enforcing in the same way unless its `enforce`
input is `none`; it has no schedule. To run the gate locally on a few files:

```bash
CORPUS_GATE_FILES="Model/CsBody.cs;Tests/LoopTests.cs" CORPUS_GATE_REPORT=.dev-temp/corpus-gate.json \
    dotnet test tests/Neemle.CSharpComposer.Tests -c Release --filter Category=Corpus
```

Settings are environment variables:
- `CORPUS_GATE_FILES` takes semicolon-separated path fragments.
- `CORPUS_GATE_VARIANTS` selects the edits: any of `detach`, `remove` and `move`, comma-separated. The default is
  `detach,remove,move`; `none` runs only the per-file checks.
- `CORPUS_GATE_NODES_PER_FILE` caps the edited nodes per file and variant. The default is 5, and `all` edits every
  eligible node.
- `CORPUS_GATE_UNTOUCHED` is `formatted` (the default) or `none`.
- `CORPUS_GATE_ENFORCE` is `all` (the CI step and the full workflow: every property and variant), `untouched` (only
  the untouched render and OWN-a) or `none` (the default: report only).
- `CORPUS_GATE_SEED` changes the sample. The default is 29.
- `CORPUS_GATE_PARALLELISM` sets the number of workers.

Compiler integration lives in [Neemle.GeneratorEngine](https://github.com/ratushnyi-labs/generator-engine); it
consumes Composer as a package and submits documents with explicit generator hint names.

## Continuous integration

[Build and test](.github/workflows/build.yml) runs on pushes and pull requests to `main`, and published releases.
It restores locked dependencies, checks that the library and direct test graphs contain neither Roslyn nor Generator
and builds the Release solution. It then runs the `Unit` and `Integration` test categories as two separate test runs,
each with a TRX log and Cobertura coverage, and `tools/CoverageGate.cs` fails a run unless line, branch and method
coverage of `src/Neemle.CSharpComposer` are all 100%. The integration run and its gate still run when the unit tests or
the unit gate fail, so one CI run reports both categories. Last, it packs a local NuGet artifact. Test and coverage
reports are uploaded even when a step fails; the package is uploaded only after successful checks.

Published releases also run a separate publication job. The release tag must be `v` followed by the project version
(currently `v0.7.0`), and the tagged commit must be contained in `main`. The job downloads the package built and tested
by that same workflow run and pushes it to NuGet; it does not rebuild it. Normal pushes and pull requests never publish.
Rerunning an already published version skips the duplicate package.

Publication uses NuGet Trusted Publishing for the NuGet user `neemle`. Configure its GitHub policy with owner
`neemle`, repository `cs-composer` and workflow `build.yml`, without an environment restriction. Only the release
publication job has `id-token: write`; `NuGet/login` exchanges the GitHub OIDC token for a temporary API key.
No long-lived NuGet API key or repository secret is required. Publication fails if authentication returns no key.
