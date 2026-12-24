[← Documentation](README.md)

# Changelog

## 0.8.0

0.8.0 removes `Reformat` and renames two factories; rendered output does not change. The
[migration guide](migration.md) has the before and after of every change.

- **Removed.** `CsNode.Reformat`, `CsDocument.Reformat` and `CsTree.Reformat`, obsolete since 0.7.0. Remove the call.
- **Renamed.** `Cs.String(value)` is `Cs.Literal(value)`, and `Cs.String` is now the `string` type, beside `Cs.Int`,
  `Cs.Bool` and `Cs.Void`. `Cs.Arg` is `Cs.AttributeArgument`.
- **Added.** Short `Cs` factories for expressions that needed record constructors: `New`, `NewArray`, `Cast`, `As`,
  `Is`, `TypeOf`, `DefaultExpression`, `Checked`, `NullForgiving`, `Index`, `This`, `Conditional`, `Ref`,
  `RefArgument`, `OutArgument`, `TypeReference` and `Parenthesized`; and `Generic` for type arguments, on an
  expression (`Cs.Id("Make").Generic(Cs.Int)`) and on `Cs`. See
  [Expression factories](statements-and-expressions.md#expression-factories).
- **Added.** `MethodBuilder.ExplicitInterface` builds an explicit interface implementation.
- **Diagnostics.** Validation refuses two text parts in a row in an interpolated string (`GEN092`): they read back as
  one part. Such a model was already refused at render, with `EMIT001`; now the edit that makes it is refused.

## 0.7.1

No library changes: the code is the same as 0.7.0.

- The package has an icon.
- The package README is a short overview; the full documentation is in [docs](README.md).
- Package release notes link to this changelog.

## 0.7.0

0.7.0 changes rendered output and some public behaviour. Code that compared rendered text with its source, or that
called `Reformat`, needs to change:

- **Output is formatted, not preserved.** Rendering a parsed document, edited or not, is no longer byte-identical to
  the source. Encoding and BOM are kept and the dominant newline (LF or CRLF) is used; mixed newlines, a missing final
  newline, tabs or spaces, alignment and blank lines are not.
- **Comments belong to nodes.** A comment separated from the next list item by a blank line is that item's leading
  comment. A built container comment is written at the end of its container. A parsed comment over several lines is
  stored without the indentation of the line it starts on (`CsComment.Text` no longer holds source indentation). A
  comment built on a node other than its canonical owner moves to that owner in a checked render.
- **Render options.** New `Newline` and `MaxLineLength`. `SortUsings` now also sorts the usings of parsed documents,
  within runs that no directive or inactive text interrupts. `Validate` also turns the meaning guard on and off.
- **Reformat is obsolete.** `CsNode.Reformat`, `CsDocument.Reformat()`, `CsDocument.Reformat(path, options)` and
  `CsTree.Reformat` return their input unchanged (`Reformat(path)` still checks the path); they are removed in 0.8.0.
- **Diagnostics.** The new `EMIT001` refuses a render that does not read back as its model. `EmissionDiagnostics`
  reports `FORMAT001` for every opaque node, since every render formats. Validation refuses what reads back as
  something else: a positional pattern of one unnamed subpattern without a type, property clause or designation
  (`GEN076`), a throw expression anywhere but the right operand of `??`, a conditional branch, a switch arm or an expression body
  (`GEN083`), a named argument outside an
  argument list and a document item after a file-scoped namespace (`GEN092`).
- **Parsing.** `(p) { }`, `(p) d` and `()` are positional patterns, and a comment before a named attribute argument
  belongs to that argument.

## 0.6.1

Source-editing fixes: edits keep the surrounding layout (directives, chains, lambdas, interpolated
strings, type headers, brace-less statements) and never change meaning. See [Known limitations](known-limitations.md).

## 0.6.0

Parse-time nesting limit with raw recovery, iterative chains of any length, cancellable parsing,
parser and edit-layout fixes, and 100% unit and integration coverage gates. See [Known limitations](known-limitations.md).

## 0.5.0

Expanded typed syntax support, semantic directives and source-editing fixes.
See the [compiler-backed follow-up audit and regression scope](syntax-gaps.md).
