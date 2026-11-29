[← Documentation](README.md)

# Known limitations

By design:

- Source layout is not preserved: every render formats the whole document, so the whitespace, indentation, blank
  lines and mixed newlines of parsed source are replaced by the formatter's (see
  [Comments and formatting](comments-and-formatting.md)).
- Inactive `#if` text and opaque units (raw nodes and recovered source) are written verbatim. A raw node that holds
  valid code reads back as typed nodes, which the formatter writes, so rendering its re-parse can differ from its
  first render.
- An `Opaque` `Cs.ParseTree` result (see [Limits and untrusted input](limits-and-untrusted-input.md)) renders verbatim
  but cannot be edited: `Replace` and `Insert` throw `GenValidationException` with `SYM001`. An opaque tree is source
  that did not validate, so it has no typed nodes to edit; parse such source with `Cs.Parse`, which keeps only the
  rejected statement or member as raw source.
- The cost of directives inside a long chain grows with the chain's length, because each one anchors to the tokens of
  its owning link (see [Limits and untrusted input](limits-and-untrusted-input.md)).

Models that no C# text can express are refused with `EMIT001` (see
[Meaning guard and EMIT001](comments-and-formatting.md#meaning-guard-and-emit001)):

- Two trailing line comments on one node: a line comment runs to the end of its line, so only one can trail a node.
- A comment on a text part of an interpolated string, or on an interpolation hole itself: the text part is string
  content, and the hole's braces hold only its expression, which is where such a comment belongs.
- A format specifier that holds a `"` in an interpolated string: the C# compiler ends the hole there (CS8076).
- A raw unit whose text starts with a directive (recovered from a directive that did not start its line), after a
  directive line or a trailing line comment: it can only continue a line that holds code, and on a line of its own it
  would be read as a directive.
- Inactive text with no `#if` around it, or directive trivia that puts a typed node inside an inactive branch: the
  text would read back as code, or the node as inactive text.
- A value no C# text carries, such as a label with an empty name or a `Text` on a `return` statement.
