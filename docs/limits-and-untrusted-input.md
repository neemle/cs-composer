[← Documentation](README.md)

# Limits and untrusted input

Composer has one nesting limit, **128**. A node's depth is the number of `Children` edges from the root of the
result (the document, or the node a fragment parse returns), and every node, comments and trivia included, must be
at most 128 deep. Nothing resets the count at a statement, member or lambda. Constructed documents deeper than the
limit are rejected with `GEN001` when rendered.

Chains are the one exception: a chain spine counts as **one level however long it is**. A spine is a run of
left-deep links, each a binary operator, member access (`.`, `?.`, `->`, `::`), invocation or element access whose
first operand (`Arguments[0]`) is again such a link; in the symbol model (`CsTree`, top-level statements) the same link
is `CsSymbol` → `Options` → receiver. So `a + b + ... + z`, `a.b.c...` and fluent builders of any length stay typed,
whether parsed or constructed. The chain's head and every other operand or argument sit one level below their link,
and other postfix forms (`!`, `++`/`--`, `as`, `is`, `with`, `switch`, ranges), parentheses, lambdas, blocks and
right-nested operators (`?:`, assignment, `??`) still count one level each. Every pass (parsing, validation,
rendering, edits, `Descendants`, `Detach`, equality and hashing) walks a spine in a loop, so a chain of
N links costs time and memory in proportion to N and no stack per link. Directives (`#if`, `#region`) inside a long
chain are an exception: each one anchors to the tokens of its owning link, so their cost grows with chain length.

Paths keep their formats with two compressions for long chains:

- In a validation diagnostic (`GenDiagnostic.Path`), a run of more than 128 consecutive spine steps is written once
  as `.Arguments[0]×k` (multiplication sign, U+00D7), for example `...Expression.Arguments[0]×100000.Text`. Runs of
  up to 128 steps are written step by step as before.
- `NodePath.Segments` always lists every child index. Its 128-segment cap counts a run of consecutive spine steps as
  one segment, so nodes deep inside a long chain stay addressable with `At`, `Replace`, `Remove`, `Insert` and `Move`.

`Cs.Parse` enforces the same limit while parsing and never returns a typed tree that rendering would reject:

- A construct that is too deep keeps its nearest recovery unit as raw source: the statement in a statement list,
  otherwise the member (for expression bodies, initializers, parameter defaults and attribute arguments), otherwise
  the namespace or top-level item. Siblings stay typed and editable, and the raw unit is written verbatim.
- Each such unit reports `PARSE002` (Warning, `Nesting exceeds 128.`) positioned on the raw unit, and coverage is
  `Partial`. `PARSE001` (Error) is reserved for malformed input.
- A parsed statement, member or top-level item that validation rejects (for example `N()++`, `((int)x) = 1` or a
  `file` member nested in a type, `GEN034`) is also kept as raw source with `PARSE002` and the validation message.
- `CsNode.Parse(ParseContext)` and `Cs.ParseTree` have no smaller unit: a fragment that is too deep returns its
  source as raw with `PARSE002` and `Opaque` coverage. If a parsed document ever still failed these checks, the
  whole source would be returned as one raw item with `Opaque` coverage rather than as a typed tree.
- A `Cs.ParseTree` input that parses but that validation rejects is returned the same way, as one raw item with
  `Opaque` coverage. Its diagnostics are the validation errors (`GEN` codes, or `SYM001`), each with severity
  `Error`.
- Rendering an `Opaque` tree (`CsTree.Render`) returns its source verbatim. Render options are still checked, so an
  invalid `Indent` is rejected exactly as for a typed tree, with the `ArgumentException` that `CsDocument.Render`
  throws for it.

Parsing has no size or time limit of its own, and its cost grows with input size. Before parsing untrusted input,
bound its size, and pass a `CancellationToken` (for example from `CancellationTokenSource.CancelAfter`) to bound
time. Every parse entry point has an overload that takes one: `Cs.Parse(byte[] | string | Stream, ParseOptions?,
CancellationToken)`, `Cs.ParseTree(string, ParseOptions, CancellationToken)` and
`CsNode.Parse(ParseContext, CancellationToken)`. Cancellation is checked between items, members and statements,
along chains and token scans, and before each post-parse pass; it throws `OperationCanceledException` and returns
no partial result. A cancelled stream parse leaves the caller's stream open.
