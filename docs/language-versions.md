[← Documentation](README.md)

# Language versions and validation

Supported output targets are **C# 7.3–15; default 15**. Select one with `Cs.Document(CsLanguageVersion.CSharp7_3)`
or `new CsDocument(version)`. The library targets `net10.0` and its implementation builds with C# 14; output language
selection is independent. Structured features are checked against their minimum version. Preview memory safety
requires the explicit `CsLanguageVersion.Preview` target; it is not silently enabled by selecting stable 15.

Rendering validates by default and throws `GenValidationException` with stable diagnostics. `RenderOptions.Validate=false`
does not bypass version, null/depth or ownership safeguards, but it skips the meaning guard (see
[Meaning guard and EMIT001](comments-and-formatting.md#meaning-guard-and-emit001)). Older targets can use block-scoped namespaces through
`RenderOptions.NamespaceStyle`. New documents default to four-space indentation, LF and a final newline and UTF8
without BOM; [Render options](comments-and-formatting.md#render-options) lists every option.
