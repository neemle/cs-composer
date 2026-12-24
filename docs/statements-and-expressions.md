[← Documentation](README.md)

# Statements, expressions and Raw

Expressions cover identifiers, literals, member access, calls, await, assignment, arithmetic, comparisons,
Boolean operators, increment/decrement, switch expressions and lambdas. Statements include locals/var, return,
blocks, if/else, for/foreach/while/do-while, switch/case/default, break/continue, goto case/default,
try/catch/finally, throw/rethrow and using:

```csharp
var body = Cs.Body(
    Cs.Var("result", Cs.Binary(CsOperator.Multiply, Cs.Id("input"), Cs.Literal(2))),
    Cs.If(Cs.Binary(CsOperator.GreaterThan, Cs.Id("result"), Cs.Literal(0)),
        Cs.Body(Cs.Return(Cs.Id("result"))), Cs.Block(Cs.Return(Cs.Literal(0)))));

CsDocument logic = Cs.Document().Class("Logic").Public()
    .Method<int>("Compute").Public().Parameter<int>("input").Body(body).End().End();
```

Raw type/expression/statement/body/member escapes preserve caller syntax without inferring validity or availability.
Explicit `raw.Parse(new ParseContext(ParseKind.Expression))` attempts typed conversion; failed conversion preserves
the original Raw node. Ordinary rendering never executes Raw or implicitly converts it into a structured tree.

## Expression factories

| C# | Factory |
|---|---|
| `new T(a, b)` | `Cs.New(type, a, b)` |
| `new T[n]`, `new T[n, m]` | `Cs.NewArray(elementType, n)`, `Cs.NewArray(elementType, n, m)` |
| `new T[] { a, b }` | `Cs.NewArray(elementType) with { Initializer = ... }` |
| `(T)x` | `Cs.Cast(type, x)` |
| `x as T` | `Cs.As(x, type)` |
| `x is pattern`, `x is T` | `Cs.Is(x, pattern)`, `Cs.Is(x, type)` |
| `typeof(T)` | `Cs.TypeOf(type)` |
| `default`, `default(T)` | `Cs.DefaultExpression()`, `Cs.DefaultExpression(type)` |
| `checked(x)` | `Cs.Checked(x)` |
| `x!` | `Cs.NullForgiving(x)` |
| `x[i]`, `x[i, j]` | `Cs.Index(x, i)`, `Cs.Index(x, i, j)` |
| `this` | `Cs.This()` |
| `c ? a : b` | `Cs.Conditional(c, a, b)` |
| `ref x` as a value | `Cs.Ref(x)` |
| `ref x`, `out x` as arguments | `Cs.RefArgument(x)`, `Cs.OutArgument(x)` |
| a type used as an expression, `T.Member` | `Cs.TypeReference(type)` |
| `Name<T1, T2>` | `Cs.Id("Name").Generic(t1, t2)` |
| `target.Method<T>` | `target.Member("Method").Generic(t)` |
| `(x)` | `Cs.Parenthesized(x)` |

```csharp
// Factory.Create<int>(out error)
var create = Cs.Id("Factory").Member("Create").Generic(Cs.Int).Call(Cs.OutArgument(Cs.Id("error")));
// ((int[])value)[0]
var first = Cs.Index(Cs.Cast(Cs.Int.Array(), Cs.Id("value")), Cs.Literal(0));
```

A factory has the name of its `ExpressionKind`, with three exceptions. `Cs.Default()` is the switch label, so the
expression is `DefaultExpression`, as with `Switch` / `SwitchExpression` and `Throw` / `ThrowExpression`. `Cs.Array`
is the array type, so the expression is `NewArray`. An `Argument` with a modifier is `RefArgument` or `OutArgument`.

`Generic` puts type arguments on a name or on a member access and nowhere else (`GEN065`). It is a method of the
expression, like `Member`, `Call` and `Await`, and each of the four is also on `Cs`:
`Cs.Generic(expression, t)` is `expression.Generic(t)`. With a name as text, `Cs.Generic("List", Cs.Int)` is the
type `List<int>`.

The renderer adds the parentheses that precedence needs, as in the example above. `Cs.Parenthesized` is for the
places where it does not and a render without them is refused with `EMIT001`:

- indexing a new array: `(new int[3])[0]`;
- casting a negative number literal to a named type, `global::` types included: `(Color)(-1)`, `(Scale)(-1.5D)`;
- a test against a nullable type as the condition of `?:`: `(x is int?) ? a : b`;
- a lambda as the first branch of `?:`: `c ? (() => 1) : other`.

It also renders `(x as int?) ? a : b` and a generic name before `<`, `(F<int>) < y`, but neither compiles as C#.

`Cs.Ref` is a value, not an argument: `Cs.Call(f, Cs.Ref(x))` is refused with `EMIT001`; use `Cs.RefArgument(x)`.

`Cs.Is(x, type)` writes a named type, such as `Foo` or `global::System.Uri`, as a constant pattern, which is how
`x is Foo` reads. Keyword, generic, array and nullable types are written as a type test.

A method that implements an interface member explicitly takes `ExplicitInterface` on its builder and no access
modifier:

```csharp
var shape = Cs.Document().Class("Square").Base("IShape")
    .Method<int>("Sides").ExplicitInterface("IShape").Expression(Cs.Literal(4)).End() // int IShape.Sides() => 4;
    .End().Build();
```

## Switch statements and expressions

Switches have typed, immutable sections, labels, patterns and arms. Multiple labels share one statement list;
the renderer does not add block scopes or implicit breaks. Add `Cs.Block(...)` explicitly when a section needs
its own local-variable scope:

```csharp
var statement = Cs.Switch(Cs.Id("input"),
    Cs.Section(Cs.Body(Cs.Return(Cs.Literal(10))), Cs.Case(Cs.Literal(1)), Cs.Case(Cs.Literal(2))),
    Cs.Section(Cs.Body(Cs.Break()), Cs.Default()));

var expression = Cs.SwitchExpression(Cs.Id("input"),
    Cs.Arm(Cs.AndPattern(
        Cs.RelationalPattern(CsOperator.GreaterThanOrEqual, Cs.Literal(0)),
        Cs.RelationalPattern(CsOperator.LessThan, Cs.Literal(10))), Cs.Literal(1)),
    Cs.Arm(Cs.DiscardPattern(), Cs.Literal(0)));
```

`Cs.Case(pattern, when: guard)` and `Cs.Arm(pattern, value, when: guard)` model guards. Factories cover
constant, declaration (`int n`), var, discard, type, relational, not/and/or and parenthesized patterns.
Use `Cs.GotoCase(value)` / `Cs.GotoDefault()` for explicit transfers and `Cs.ThrowExpression(error)` for an
arm that throws. Switch expressions require C# 8; type-only, relational, logical and parenthesized patterns
require C# 9. Constant/declaration/var case labels work on the minimum target, C# 7.3.

These nodes participate in traversal, equality, detachment, comments, edits and formatting.
Validation rejects malformed payloads, repeated default labels, syntactically identical subsumed patterns,
obvious nonconstant case values, non-Boolean literal guards, known section fallthrough, and switch jumps
outside their enclosing switch (including jumps out of finally). A default label can appear before cases.
Raw or symbol-dependent control flow is left to the compiler. No exhaustive matching, constant folding,
symbol binding, type compatibility, definite assignment, full pattern subsumption, or goto-case target binding
is performed. Ambiguous bare pattern names retain constant-name syntax; their type/constant meaning is resolved
by the compiler. Compiler execution tests cover generated switches under C# 7.3, 8 and 9.

## Loops

`Cs.For`, `Cs.ForEach`, `Cs.While` and `Cs.DoWhile` model ordinary synchronous iteration on every supported
language target. Loop bodies use `CsBody`; parsed single-statement and empty bodies retain their original source,
while canonical formatting uses braces. `Cs.Empty()` represents an explicit empty statement.

```csharp
var loop = Cs.For(
    Cs.ForVar("i", Cs.Literal(0)),
    Cs.Binary(CsOperator.LessThan, Cs.Id("i"), Cs.Id("limit")),
    new[] { Cs.PostIncrement(Cs.Id("i")) },
    Cs.Body(Cs.If(Cs.Id("skip"), Cs.Body(Cs.Continue())),
        Cs.Statement(Cs.Id("Process").Call(Cs.Id("i")))));

var each = Cs.ForEach("item", Cs.Id("items"), // var item
    Cs.Body(Cs.Statement(Cs.Id("Process").Call(Cs.Id("item")))));
var typedEach = Cs.ForEach(Cs.Int, "item", Cs.Id("items"), Cs.Body(Cs.Break()));
var repeat = Cs.DoWhile(Cs.Body(Cs.Statement(Cs.Id("Tick").Call())), Cs.Id("ready"));
```

Use `Cs.ForDeclaration(type, Cs.Variable(...), ...)` for multiple variables sharing an explicit type,
`Cs.ForExpressions(...)` for a statement-expression initializer list, or `null` for no initializer. Conditions
can be omitted only on `for`; iterators are an immutable list and may be empty. `Cs.For(body)` models `for (;;)`. A
`var` initializer declares exactly one initialized variable. Mutation factories are `PreIncrement`,
`PostIncrement`, `PreDecrement` and `PostDecrement`; plain assignments and calls also work in headers.

Validation checks header/body shapes, identifiers, duplicate declaration names, obvious non-Boolean literal
conditions, writable mutation target shapes, and statement-expression forms in for initializers/iterators.
`break` requires an enclosing loop or switch; `continue` requires a loop, including through a nested switch.
Both are forbidden when they would leave a finally block, but loops nested inside that finally can use them.
Switch fallthrough analysis distinguishes loop exits, continue paths, and constant-true/false conditions;
Raw and symbol-dependent control flow remains conservative. No loop lowering or implicit control transfers occur.
A comment in a loop header belongs to the header part next to it. Compiler execution tests cover initialization/iterator order, zero/one/many iterations,
nested switch transfers, finally execution and foreach enumerator disposal under C# 7.3 and 14.

## Lambdas

Lambdas are general expression nodes: use them as arguments, initializers, assignments and return values.
Both expression and block bodies are typed. They can capture their surrounding scope; the C# compiler handles
capture analysis and delegate/expression-tree conversions.

```csharp
var add = Cs.Lambda(
    Cs.Binary(CsOperator.Add, Cs.Id("x"), Cs.Id("offset")), Cs.LambdaParameter("x"));

var callback = Cs.Lambda(Cs.Body(Cs.Statement(Cs.Id("Run").Call())));
var asyncCallback = Cs.AsyncLambda(Cs.Await(Cs.Id("Fetch").Call()));

var query = Cs.Id("items").Member("Where").Call(
    Cs.Lambda(Cs.Binary(CsOperator.GreaterThan, Cs.Id("x"), Cs.Literal(0)), Cs.LambdaParameter("x")));
```

`Cs.LambdaParameter(name, type: ..., modifier: ...)` supports inferred parameters or explicit types with
`ref`/`out`/`in`. Parameter types must be all inferred or all explicit. `IsAsync` and `IsStatic` are immutable
expression properties; `Cs.AsyncLambda` is a convenience factory. Static lambdas and repeated `_` discard
parameters require C# 9; direct `var` initialization with a lambda requires C# 10. Earlier targets need an
explicit delegate or expression-tree target type. C# 14 also permits modifiers on inferred parameters. Async lambdas cannot have ref/out/in parameters.

Lambda bodies establish a new function boundary: outer loops, switches and catches do not authorize a break,
continue, goto-case/default or rethrow inside them. Loops and catches within the lambda establish their own
contexts. `Cs.ThrowExpression` also works as a lambda expression body. Parameters and block bodies participate
in traversal, detachment and edits. Execution tests cover closures, callbacks, nested lambdas,
async/ref functions and LINQ method calls under C# 7.3, 9 and 14. These nodes do not perform full signature,
overload, capture or return-type analysis; the compiler remains authoritative for those checks.

## Syntax coverage

The semantic primitives cover indexing, casts and type operations; every operator family; conditional access,
coalescing and assignments; array/object/collection creation and initializers; tuples and deconstruction; ranges;
queries; structured interpolation; anonymous functions; recursive/list patterns; executable instructions;
member/type declarations; compilation items; directives and XML documentation with structured crefs.

C# 15 includes unions, closed hierarchies, extension indexers, collection constructor arguments and labeled
break/continue. See the [implementation plan and acceptance checks](syntax-support.md) and the
[executable grammar corpus](../tests/Neemle.CSharpComposer.Tests/SyntaxCorpus.json). Existing `Raw` escapes remain
explicit opt-ins and malformed-input recovery. The [follow-up audit](syntax-gaps.md)
covers the corrected parser/formatter counterexamples and combination tests.
`CsNode.SyntaxTrivia` attaches typed directives and inactive text directly to semantic
nodes, including placements inside expressions, parameter lists and attributes.
