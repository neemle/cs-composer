<p align="center">
  <img src="https://raw.githubusercontent.com/neemle/cs-composer/main/assets/icon.svg" alt="CSharpComposer icon" width="128" height="128">
</p>

# Neemle.CSharpComposer

[![Build and test](https://github.com/neemle/cs-composer/actions/workflows/build.yml/badge.svg?branch=main)](https://github.com/neemle/cs-composer/actions/workflows/build.yml)
[![NuGet](https://img.shields.io/nuget/v/Neemle.CSharpComposer?logo=nuget)](https://www.nuget.org/packages/Neemle.CSharpComposer)
[![NuGet downloads](https://img.shields.io/nuget/dt/Neemle.CSharpComposer?logo=nuget&label=downloads)](https://www.nuget.org/packages/Neemle.CSharpComposer)
[![Coverage](https://img.shields.io/badge/coverage-100%25-brightgreen)](https://github.com/neemle/cs-composer/blob/main/docs/contributing/coverage-gate.md)
[![.NET](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![License: MIT](https://img.shields.io/github/license/neemle/cs-composer)](https://github.com/neemle/cs-composer/blob/main/LICENSE)
[![GitHub stars](https://img.shields.io/github/stars/neemle/cs-composer?style=flat&logo=github)](https://github.com/neemle/cs-composer/stargazers)
[![Last commit](https://img.shields.io/github/last-commit/neemle/cs-composer)](https://github.com/neemle/cs-composer/commits/main)
[![Buy me a coffee](https://img.shields.io/badge/Buy%20me%20a%20coffee-ratushnyi-FFDD00?logo=buymeacoffee&logoColor=black)](https://buymeacoffee.com/ratushnyi)

Compose, parse and edit C# source code as an immutable tree, from .NET 10.

- **No Roslyn.** No dependency on Roslyn or source generators.
- **Safe with untrusted input.** It never executes source, does no file IO by path, and parsing has a nesting limit
  and supports cancellation.
- **C# 7.3 to 15.** Pick the target language version; features are checked against it.
- **Always formatted.** Every render formats the whole document, keeps comments with their nodes and checks that the
  output means exactly what the model says.

## Install

```bash
dotnet add package Neemle.CSharpComposer
```

## Create code

```csharp
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

CsDocument document = Cs.Document().Namespace("Example")
    .Class("User").Public().Partial()
    .Property<int>("Id").Public().Get().Init().End()
    .Property<string>("Name").Public().Required().Get().Init().End()
    .End();

string source = document.Render();
```

## Parse and edit code

```csharp
var parsed = Cs.Parse("class C { int Compute() { return 1; } }");
var location = parsed.Root.Descendants().Single(x => x.Node is CsMethod { Name: "Compute" });
var method = (CsMethod)location.Node;

var edited = parsed.Root.Replace(location.Path, method with { Name = "Calculate" });
string output = edited.Render();
```

Edits return a new document; the original never changes.

## Documentation

Full user documentation is in [docs](https://github.com/neemle/cs-composer/tree/main/docs):

- [Create, parse and edit documents](https://github.com/neemle/cs-composer/blob/main/docs/documents.md)
- [Symbols and instructions in one tree](https://github.com/neemle/cs-composer/blob/main/docs/symbol-tree.md)
- [Statements, expressions and Raw](https://github.com/neemle/cs-composer/blob/main/docs/statements-and-expressions.md)
- [Comments and formatting](https://github.com/neemle/cs-composer/blob/main/docs/comments-and-formatting.md)
- [Limits and untrusted input](https://github.com/neemle/cs-composer/blob/main/docs/limits-and-untrusted-input.md)
- [Known limitations](https://github.com/neemle/cs-composer/blob/main/docs/known-limitations.md)
- [Changelog](https://github.com/neemle/cs-composer/blob/main/docs/changelog.md): 0.7.0 and 0.8.0 are breaking
  releases, so read it before upgrading.
- [Migration guide](https://github.com/neemle/cs-composer/blob/main/docs/migration.md): the code to change for 0.8.0.

## Contributing

Want to fix or improve something? See the [contributing guide](https://github.com/neemle/cs-composer/blob/main/docs/contributing/README.md).

## Support

If Composer saves you time, you can support its development:

[![Buy me a coffee](https://img.shields.io/badge/Buy%20me%20a%20coffee-ratushnyi-FFDD00?style=for-the-badge&logo=buymeacoffee&logoColor=black)](https://buymeacoffee.com/ratushnyi)

## License

MIT. See [LICENSE](https://github.com/neemle/cs-composer/blob/main/LICENSE).
