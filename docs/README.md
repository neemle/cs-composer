# Neemle.CSharpComposer documentation

New to the library? Start with [Create, parse and edit documents](documents.md).

## Guides

- [Create, parse and edit documents](documents.md): fluent builders, parsing from text, bytes or streams, and
  immutable edits.
- [Symbols and instructions in one tree](symbol-tree.md): the `Cs.Symbol` / `Cs.Instruction` model and `Cs.ParseTree`.
- [Statements, expressions and Raw](statements-and-expressions.md): control flow, switches, loops, lambdas, `Raw`
  escapes and syntax coverage.
- [Comments and formatting](comments-and-formatting.md): who owns a comment, how output is formatted, every
  `RenderOptions` setting and the `EMIT001` meaning guard.

## Reference

- [Language versions and validation](language-versions.md): C# 7.3 to 15 and preview targets.
- [Limits and untrusted input](limits-and-untrusted-input.md): the nesting limit, long chains, cancellation.
- [Streams and encoding](streams-and-encoding.md): BOMs, encodings and stream handling.
- [Known limitations](known-limitations.md)
- [Changelog](changelog.md)
- [Migration guide](migration.md): what to change when moving from 0.7.1 to 0.8.0.
- [Demo application](demo.md)

## Syntax support

- [Syntax support plan and acceptance checks](syntax-support.md)
- [Syntax audit regressions](syntax-gaps.md)
- [Syntax coverage matrix](syntax-coverage.json) (250 grammar forms)

## Contributing

- [Contributing](contributing/README.md): how to build, test and improve Composer, and how releases work.
