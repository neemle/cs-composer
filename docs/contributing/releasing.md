[← Contributing](README.md)

# Releasing

```mermaid
sequenceDiagram
    actor You
    participant Main as main
    participant GH as GitHub release
    participant CI
    participant NuGet
    You->>Main: push changelog entry
    You->>GH: publish release, tag v0.8.0
    GH->>CI: release event
    CI->>CI: tag → version 0.8.0
    CI->>CI: build · test · pack
    CI->>NuGet: push 0.8.0 (Trusted Publishing)
```

The project file never changes: the version comes from the tag.

| Tag | Version |
|---|---|
| `v1.2.3` | 1.2.3 |
| `v1.2.3-beta.1` | 1.2.3-beta.1 |
| anything else | ❌ release fails |
| local build | `0.0.0-dev` |
| other CI runs | `0.0.0-ci.<run>`, never published |

> [!IMPORTANT]
> The tagged commit must be in `main`.

## Publication

- Publishes the exact package `verify` built and tested; never rebuilds. Re-runs skip a duplicate version.
- NuGet Trusted Publishing, user `neemle`. Policy: owner `neemle`, repository `cs-composer`, workflow `build.yml`, no
  environment.
- Only `publish` gets `id-token: write`, exchanged for a temporary key. No secrets stored.
