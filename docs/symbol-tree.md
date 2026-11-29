[← Documentation](README.md)

# Symbols and instructions in one tree

The common tree holds semantic nodes directly: a symbol has a name and immutable options; its options may
contain nested symbols. A compound symbol owns an ordered collection of other symbols/expressions. Instructions
share the same `CsNode` tree. No token concatenation or manual expression/statement casts are required.

```csharp
var ms = Cs.Symbol("ms", new()
{
    AsVar = true,
    Using = true,
    Value = Cs.Symbol(new()
    {
        Type = Cs.Type<System.IO.MemoryStream>(),
        AsNew = true,
        Arguments = Cs.Compound()
    })
});

var tree = Cs.Tree(ms,
    Cs.Symbol("WriteByte", new()
    {
        Target = Cs.Symbol("ms"),
        AsCall = true,
        Arguments = Cs.Compound(Cs.Value(42))
    }),
    Cs.Instruction(InstructionKind.Return, new()
    {
        Value = Cs.Symbol("Length", new() { Target = Cs.Symbol("ms") })
    }));

string bodySource = tree.Render();
// using var ms = new global::System.IO.MemoryStream();
// ms.WriteByte(42);
// return ms.Length;
```

`Using` and `AsVar` belong to the declared symbol, and `AsNew` belongs to its initializer. `Arguments` is a
compound symbol, even when empty; `Symbol` supplies an empty compound automatically for calls/constructions.
Compound parts are copied into immutable snapshots. `Value`, `Target` and `Parts` accept semantic nodes;
`Type` is a structured `CsType`. `Cs.Value(data)` encodes a literal as a symbol. Calls, construction, member
access, unary/binary operators and assignments are symbol options. For example, `Cs.Symbol("i", new()
{ AsAssignment = true, Operator = CsOperator.Add, Value = Cs.Value(2) })` represents `i += 2` in any valid context.

`Instruction` takes a closed `InstructionKind` and typed `CsInstructionOptions`. Block, if, return/throw,
break/continue, for, foreach, while and do/while use the same model. Bodies are `CsTree`; operands, bindings and
conditions are nested nodes. Foreach uses `Symbol` for its binding, `Value` for the collection and `Await` as a
modifier. Await disposal is `Using = true, Await = true` on the declaration symbol. For initializers accept a
declaration symbol or compound expression list; iterators are compound symbols. Existing typed statements and
expressions remain interoperable, including switch/try/lambda nodes. `MethodBuilder.Body(tree)` keeps the common
tree in the document DOM rather than requiring callers to convert nodes individually.

`Cs.ParseTree(source, version)` projects statement sequences into symbols and instructions, including
lambda parameters and query clauses as nested symbols. `SymbolOperation` identifies additional semantic
operations; `ParameterSymbols` and query `Parts` are compounds, so callers do not assemble lexical tokens.
`Cs.Parse(source, options)` covers compilation units, declarations, directives and structured XML documentation.
The checked-in [syntax matrix](syntax-coverage.json) maps 250 reference grammar forms to their model and
exercised corpus fixture; three entries describe malformed-input recovery rather than valid language constructs.

The tree supports `Children`, `Descendants`, `At`, `Replace`, `Insert`, `Remove`, `Move`, `Detach`, `Reformat`,
`Validate` and `Render` (`Reformat` is obsolete and returns its input). Paths belong to immutable snapshots. Options
and compound symbols participate in traversal, structural equality and rewriting. Every render formats the whole
document and honors `RenderOptions.Indent`. Validation rejects contradictory or unused options, invalid identifiers, instruction
slots, malformed arguments, invalid transfer contexts, null/deep graphs, a parsed comment owned twice and version violations.
Rendering uses the existing typed backend; type resolution, conversions and overload selection remain compiler
responsibilities. Compilation/execution tests cover every stable target from C# 7.3 through 15 and explicitly opted-in preview syntax.
