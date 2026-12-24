[← Documentation](README.md)

# Migration guide

## 0.7.1 → 0.8.0

Rendered output and parsing do not change. Three things stop compiling:

| 0.7.1 | 0.8.0 | Compiler error until changed |
|---|---|---|
| `Cs.String("text")` | `Cs.Literal("text")` | `CS1955` |
| `Cs.Arg(value, name)` | `Cs.AttributeArgument(value, name)` | `CS0117` |
| `.Reformat(...)` on a node, document or tree | remove the call | `CS1061` |

One refusal comes earlier: [two text parts in a row](#text-parts-of-an-interpolated-string) in an interpolated
string. Everything else is new API: [expression factories](#replace-your-own-expression-helpers) that replace record
constructors, and `MethodBuilder.ExplicitInterface`.

### `Cs.String(value)` is `Cs.Literal(value)`

`Cs.String` stood between `Cs.Int`, `Cs.Bool` and `Cs.Void`, which are types, but built a string literal, which
`Cs.Literal` also does. `Cs.String` is now the `string` type.

```csharp
// 0.7.1
var greeting = Cs.Var("greeting", Cs.String("hello"));
// 0.8.0: var greeting = "hello";
var greeting = Cs.Var("greeting", Cs.Literal("hello"));
// 0.8.0: string name = "Ann";
var name = Cs.Local(Cs.String, "name", Cs.Literal("Ann"));
```

### `Cs.Arg` is `Cs.AttributeArgument`

Call arguments now have factories of their own (`Cs.RefArgument`, `Cs.OutArgument`), and `Arg` built only the
argument of an attribute. The name now says so, and is the name of the record it returns.

```csharp
// 0.7.1
var obsolete = Cs.Attribute("System.Obsolete", Cs.Arg(Cs.Literal("Use Rate")),
    Cs.Arg(Cs.Literal("GEN001"), "DiagnosticId"));
// 0.8.0: [System.Obsolete("Use Rate", DiagnosticId = "GEN001")]
var obsolete = Cs.Attribute("System.Obsolete", Cs.AttributeArgument(Cs.Literal("Use Rate")),
    Cs.AttributeArgument(Cs.Literal("GEN001"), "DiagnosticId"));
```

### `Reformat` is removed

Since 0.7.0 every render formats the whole document and `Reformat` returned its input. `CsNode.Reformat`,
`CsDocument.Reformat` and `CsTree.Reformat`, with or without a path or options, are gone: remove the call.

```csharp
// 0.7.1
string text = document.Reformat().Render();
string tabs = document.Reformat(new RenderOptions { Indent = "\t" }).Render();
CsDocument same = document.Reformat(path);
// 0.8.0
string text = document.Render();
string tabs = document.Render(new RenderOptions { Indent = "\t" });
CsDocument same = document;
```

Two things to know:

- Options given to `Reformat` were ignored: `tabs` above was indented with spaces in 0.7.1. Give them to `Render`.
- `Reformat(path)` threw `ArgumentOutOfRangeException` for a path that names no node. `document.At(path)` still
  does, if your code relied on that check.

### Replace your own expression helpers

In 0.7.1 these expressions needed the `CsExpression` record constructor, usually behind a helper of your own. Each
has a factory now. Nothing forces the change: the constructor form still compiles and builds the same node.

Each group below is the C# that both forms render, the 0.7.1 form, then the 0.8.0 form. `x`, `y`, `z` and `f` are
expressions such as `Cs.Id("x")`.

```csharp
// new Foo(x, y)
new CsExpression(ExpressionKind.New, "", new Values<CsExpression>(x, y)) { Type = "Foo" }
Cs.New("Foo", x, y)

// new int[x]
new CsExpression(ExpressionKind.Array, "", new Values<CsExpression>(x)) { Type = Cs.Int }
Cs.NewArray(Cs.Int, x)

// new int[x, y]
new CsExpression(ExpressionKind.Array, "", new Values<CsExpression>(x, y)) { Type = Cs.Int, ArrayRank = 2 }
Cs.NewArray(Cs.Int, x, y)

// (int)x
new CsExpression(ExpressionKind.Cast, "", new Values<CsExpression>(x)) { Type = Cs.Int }
Cs.Cast(Cs.Int, x)

// x as Foo
new CsExpression(ExpressionKind.As, "", new Values<CsExpression>(x)) { Type = "Foo" }
Cs.As(x, "Foo")

// x is Foo foo
new CsExpression(ExpressionKind.Is, "", new Values<CsExpression>(x)) { Pattern = Cs.DeclarationPattern("Foo", "foo") }
Cs.Is(x, Cs.DeclarationPattern("Foo", "foo"))

// x is int
new CsExpression(ExpressionKind.Is, "", new Values<CsExpression>(x)) { Type = Cs.Int }
Cs.Is(x, Cs.Int)

// typeof(int)
new CsExpression(ExpressionKind.TypeOf, "", Values<CsExpression>.Empty) { Type = Cs.Int }
Cs.TypeOf(Cs.Int)

// default
new CsExpression(ExpressionKind.Default, "", Values<CsExpression>.Empty)
Cs.DefaultExpression()

// default(int)
new CsExpression(ExpressionKind.Default, "", Values<CsExpression>.Empty) { Type = Cs.Int }
Cs.DefaultExpression(Cs.Int)

// checked(x + y)
new CsExpression(ExpressionKind.Checked, "", new Values<CsExpression>(Cs.Binary(CsOperator.Add, x, y)))
Cs.Checked(Cs.Binary(CsOperator.Add, x, y))

// x!
new CsExpression(ExpressionKind.NullForgiving, "", new Values<CsExpression>(x))
Cs.NullForgiving(x)

// x[y]
new CsExpression(ExpressionKind.Index, "", new Values<CsExpression>(x, y))
Cs.Index(x, y)

// this
new CsExpression(ExpressionKind.This, "", Values<CsExpression>.Empty)
Cs.This()

// x ? y : z
new CsExpression(ExpressionKind.Conditional, "", new Values<CsExpression>(x, y, z))
Cs.Conditional(x, y, z)

// ref x
new CsExpression(ExpressionKind.Ref, "", new Values<CsExpression>(x))
Cs.Ref(x)

// f(ref x)
Cs.Call(f, new CsExpression(ExpressionKind.Argument, "", new Values<CsExpression>(x))
{
    ArgumentModifier = ArgumentModifier.Ref
})
Cs.Call(f, Cs.RefArgument(x))

// f(out x)
Cs.Call(f, new CsExpression(ExpressionKind.Argument, "", new Values<CsExpression>(x))
{
    ArgumentModifier = ArgumentModifier.Out
})
Cs.Call(f, Cs.OutArgument(x))

// int.MaxValue
new CsExpression(ExpressionKind.TypeReference, "", Values<CsExpression>.Empty) { Type = Cs.Int }.Member("MaxValue")
Cs.TypeReference(Cs.Int).Member("MaxValue")

// Make<int, Foo>()
(Cs.Id("Make") with { TypeArguments = new Values<CsType>(Cs.Int, "Foo") }).Call()
Cs.Id("Make").Generic(Cs.Int, "Foo").Call()

// x.Get<int>()
(x.Member("Get") with { TypeArguments = new Values<CsType>(Cs.Int) }).Call()
x.Member("Get").Generic(Cs.Int).Call()

// (x)
new CsExpression(ExpressionKind.Parenthesized, "", new Values<CsExpression>(x))
Cs.Parenthesized(x)
```

Three cases differ from a plain replacement:

- **`x is Foo`.** For a named type, `Cs.Is(x, "Foo")` builds a constant pattern, which is how `x is Foo` reads back
  from source. In 0.7.1 that was:

  ```csharp
  // x is Foo
  new CsExpression(ExpressionKind.Is, "", new Values<CsExpression>(x))
  {
      Pattern = Cs.ConstantPattern(
          new CsExpression(ExpressionKind.TypeReference, "", Values<CsExpression>.Empty) { Type = "Foo" })
  }
  Cs.Is(x, "Foo")
  ```

- **`new int[] { x, y }`.** The initializer has no factory; it stays a record constructor:

  ```csharp
  // new int[] { x, y }
  new CsExpression(ExpressionKind.Array, "", Values<CsExpression>.Empty)
  {
      Type = Cs.Int,
      Initializer = new CsExpression(ExpressionKind.Initializer, "", new Values<CsExpression>(x, y))
  }
  Cs.NewArray(Cs.Int) with { Initializer = new(ExpressionKind.Initializer, "", new Values<CsExpression>(x, y)) }
  ```

- **Parentheses.** The renderer adds the parentheses that precedence needs, so a helper that added them everywhere
  can go. `Cs.Parenthesized` is for the [few places](statements-and-expressions.md#expression-factories) where it
  does not.

### Explicit interface implementation

A method that implements an interface member explicitly had to be a record added to the builder. The method builder
now takes the interface.

```csharp
// 0.7.1
var sides = new CsMethod(Cs.Int, "Sides")
{
    ExplicitInterface = "IShape",
    Body = CsBody.FromExpression(Cs.Literal(4))
};
var shape = Cs.Document().Class("Square").Base("IShape").Add(sides).End().Build();
// 0.8.0: int IShape.Sides() => 4;
var shape = Cs.Document().Class("Square").Base("IShape")
    .Method<int>("Sides").ExplicitInterface("IShape").Expression(Cs.Literal(4)).End()
    .End().Build();
```

### Text parts of an interpolated string

Two `StringText` parts in a row read back as one part. In 0.7.1 an edit that left them side by side, such as
removing the hole between them, succeeded; a checked render then failed with `EMIT001`, while a render with
`Validate = false` wrote the joined text. In 0.8.0 validation refuses the model with `GEN092`, so the edit itself
throws `GenValidationException`. This also stops an edit that removes a hole and inserts another in a second step.
Use `Replace` to write the whole interpolated string in one edit, with one text part where the texts would touch.

```csharp
// 0.7.1: for $"a{x}b", Remove returns and a checked Render throws EMIT001
var edited = document.Remove(hole);
string text = edited.Render();
// 0.8.0: Remove throws GEN092; replace the string with one that has a single text part, $"ab"
var joined = new CsExpression(ExpressionKind.StringText, "ab", Values<CsExpression>.Empty);
var edited = document.Replace(interpolated,
    new CsExpression(ExpressionKind.InterpolatedString, "", new Values<CsExpression>(joined)));
string text = edited.Render();
```

### Names that can now collide with yours

- An extension method of your own named `Generic` on `CsExpression`, or `ExplicitInterface` on a method builder, is
  no longer called where the new method fits the arguments: the library's method wins. Delete yours.
- With `using static Neemle.CSharpComposer.Cs;`, a helper of your own with the name and parameters of a new factory,
  imported the same way from another class, becomes ambiguous (`CS0121`). Delete the helper.
- With both `using System;` and `using static Neemle.CSharpComposer.Cs;`, `Index.FromStart(1)` and `Index.End` no
  longer compile (`CS0119`, because of `Cs.Index`): write `System.Index`. `String.Empty` and `nameof(String)` are
  ambiguous (`CS0229`, because of `Cs.String`): write `string`.
