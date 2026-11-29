[← Documentation](README.md)

# Create, parse and edit documents

## Create a document

Documents have no filename. Use fluent builders or construct the same model records directly:

```csharp
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

CsDocument document = Cs.Document().Namespace("Example")
    .Class("User").Public().Partial()
    .Property<int>("Id").Public().Get().Init().End()
    .Property<string>("Name").Public().Required().Get().Init().End()
    .End();

string source = document.Render();
byte[] bytes = document.ToBytes();
```

`CsNode.Children` exposes ordered children from the typed properties. Collections copy their inputs; builders
produce immutable snapshots. Structural equality compares model content, excluding the source positions a parse
records. Declarations include classes, structs, records, interfaces, enums, fields, properties, methods,
constructors, events and nested types, with attributes, generics and constraints.

The namespaces follow the folders: `Model`, `Builders`, `Parsing`, `Rendering`, `Validation` and `IO`.
`Cs` remains the root factory in `Neemle.CSharpComposer`.

## Parse, inspect and edit

`Cs.Parse` accepts a string, byte array or readable stream and returns a root, diagnostics and typed/partial/opaque
coverage. Parsed nodes use the same DOM as newly constructed nodes:

```csharp
using System.Text;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

var parsed = Cs.Parse(Encoding.UTF8.GetBytes("class C { int Compute() { return 1; } }"));
var location = parsed.Root.Descendants().Single(x => x.Node is CsMethod { Name: "Compute" });
var method = (CsMethod)location.Node;
var edited = parsed.Root.Replace(location.Path, method with { Name = "Calculate" });
byte[] output = edited.ToBytes();
```

Inspect diagnostics before relying on typed coverage. Malformed regions retain source in explicit recovery nodes
with positioned diagnostics. Inactive conditional source is `CsDisabledText`; preprocessor symbols are supplied
through `ParseOptions.PreprocessorSymbols`. Composer validates syntax structure and feature versions; the C#
compiler remains responsible for type binding, overload selection, conversions and definite assignment.
Rendering a parsed document, edited or not, formats all of it (see [Comments and formatting](comments-and-formatting.md)).
Untouched output is therefore not byte-identical to the source: its encoding, BOM, comments, literals and inactive
text survive, but its whitespace, indentation, blank lines and mixed newlines come from the formatter, never from the
source. Rendering the parse of that output gives the same text again.

`Replace`, `Remove`, `Insert` and `Move` return new document snapshots. Traversal paths belong to their snapshot;
`Detach()` makes an explicit reusable copy. The original document remains unchanged.
