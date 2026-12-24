using Neemle.CSharpComposer.Model;
using Neemle.CSharpComposer.Validation;
using Xunit;

namespace Neemle.CSharpComposer.Tests;

// GENE-30: each short factory on Cs builds the same node as the record constructor and so renders the same C#.
[Trait("Category", "Unit")]
public sealed class ExpressionFactoryTests
{
    static readonly CsExpression X = Cs.Id("x");
    static readonly CsExpression Y = Cs.Id("y");

    static CsExpression Model(ExpressionKind kind, params CsExpression[] arguments) =>
        new(kind, "", new Values<CsExpression>(arguments));

    static string Render(CsExpression expression)
    {
        var source = Cs.Document().Class("C").Method(Cs.Type("object"), "M").Body(Cs.Return(expression)).End().End()
            .Render();
        return source.Split('\n').Single(line => line.TrimStart().StartsWith("return ", StringComparison.Ordinal)).Trim();
    }

    static void Same(CsExpression model, CsExpression factory, string text)
    {
        Assert.Equal(model, factory);
        Assert.Equal("return " + text + ";", Render(model));
        Assert.Equal("return " + text + ";", Render(factory));
    }

    [Fact]
    public void New_creates_an_object_with_arguments()
    {
        Same(Model(ExpressionKind.New) with { Type = "Foo" }, Cs.New("Foo"), "new Foo()");
        Same(Model(ExpressionKind.New, X, Y) with { Type = "Foo" }, Cs.New("Foo", X, Y), "new Foo(x, y)");
    }

    [Fact]
    public void New_refuses_a_null_type() =>
        Assert.Equal("type", Assert.Throws<ArgumentNullException>(() => Cs.New(null!)).ParamName);

    [Fact]
    public void NewArray_takes_one_length_per_dimension()
    {
        Same(Model(ExpressionKind.Array, X) with { Type = Cs.Int }, Cs.NewArray(Cs.Int, X), "new int[x]");
        Same(Model(ExpressionKind.Array, X, Y) with { Type = Cs.Int, ArrayRank = 2 }, Cs.NewArray(Cs.Int, X, Y), "new int[x, y]");
        Same(Model(ExpressionKind.Array, X) with { Type = Cs.Int.Array() }, Cs.NewArray(Cs.Int.Array(), X), "new int[x][]");
    }

    [Fact]
    public void NewArray_without_a_length_takes_an_initializer()
    {
        var initializer = Model(ExpressionKind.Initializer, X, Y);
        Same(Model(ExpressionKind.Array) with { Type = Cs.Int, Initializer = initializer },
            Cs.NewArray(Cs.Int) with { Initializer = initializer }, "new int[] { x, y }");
    }

    [Fact]
    public void NewArray_without_a_length_or_an_initializer_is_refused_by_validation()
    {
        var error = Assert.Throws<GenValidationException>(() => Render(Cs.NewArray(Cs.Int)));
        var diagnostic = Assert.Single(error.Diagnostics);
        Assert.Equal(("GEN092", "An array needs sizes or an initializer."), (diagnostic.Code, diagnostic.Message));
    }

    [Fact]
    public void Cast_converts_a_value() =>
        Same(Model(ExpressionKind.Cast, X) with { Type = Cs.Int }, Cs.Cast(Cs.Int, X), "(int)x");

    [Fact]
    public void As_converts_or_yields_null() =>
        Same(Model(ExpressionKind.As, X) with { Type = "Foo" }, Cs.As(X, "Foo"), "x as Foo");

    [Fact]
    public void Is_tests_a_pattern()
    {
        var pattern = Cs.DeclarationPattern("Foo", "foo");
        Same(Model(ExpressionKind.Is, X) with { Pattern = pattern }, Cs.Is(X, pattern), "x is Foo foo");
    }

    public static TheoryData<CsType, string> NamedTypes => new()
    {
        { "Foo", "Foo" },
        { "A.B.Foo", "A.B.Foo" },
        { "global::Foo", "global::Foo" },
        { Cs.Type<Uri>(), "global::System.Uri" },
        { Cs.TypeParameter("T"), "T" },
        { Cs.Type(typeof(Environment.SpecialFolder)), "global::System.Environment.SpecialFolder" }
    };

    [Theory]
    [MemberData(nameof(NamedTypes))]
    public void Is_writes_a_named_type_as_a_constant_pattern(CsType type, string name)
    {
        var pattern = Cs.ConstantPattern(Cs.TypeReference(type));
        Same(Model(ExpressionKind.Is, X) with { Pattern = pattern }, Cs.Is(X, type), "x is " + name);
    }

    // `Outer.Inner<int>`: a nested type with type arguments of its own.
    static CsType NestedGeneric => new("Inner")
    {
        Form = TypeForm.Nested,
        Element = "Outer",
        Arguments = new Values<CsType>(Cs.Int)
    };

    public static TheoryData<CsType, string> OtherTypes => new()
    {
        { NestedGeneric, "Outer.Inner<int>" },
        { Cs.Int, "int" },
        { Cs.Type<string>(), "string" },
        { "object", "object" },
        { "nint", "nint" },
        { "nuint", "nuint" },
        { Cs.Generic("List", Cs.Int), "List<int>" },
        { Cs.Type(typeof(List<int>.Enumerator)), "global::System.Collections.Generic.List<int>.Enumerator" },
        { Cs.Array("Foo"), "Foo[]" },
        { Cs.Nullable("Foo"), "Foo?" },
        { Cs.Int.Nullable(), "int?" }
    };

    [Theory]
    [MemberData(nameof(OtherTypes))]
    public void Is_writes_a_keyword_or_constructed_type_as_a_type(CsType type, string name) =>
        Same(Model(ExpressionKind.Is, X) with { Type = type }, Cs.Is(X, type), "x is " + name);

    [Fact]
    public void Is_refuses_a_null_type() =>
        Assert.Equal("type", Assert.Throws<ArgumentNullException>(() => Cs.Is(X, (CsType)null!)).ParamName);

    [Fact]
    public void TypeOf_names_a_type() =>
        Same(Model(ExpressionKind.TypeOf) with { Type = Cs.Int }, Cs.TypeOf(Cs.Int), "typeof(int)");

    [Fact]
    public void DefaultExpression_is_the_literal_or_names_a_type()
    {
        Same(Model(ExpressionKind.Default), Cs.DefaultExpression(), "default");
        Same(Model(ExpressionKind.Default) with { Type = Cs.Int }, Cs.DefaultExpression(Cs.Int), "default(int)");
    }

    [Fact]
    public void Checked_wraps_a_value() =>
        Same(Model(ExpressionKind.Checked, Cs.Binary(CsOperator.Add, X, Y)),
            Cs.Checked(Cs.Binary(CsOperator.Add, X, Y)), "checked(x + y)");

    [Fact]
    public void NullForgiving_follows_its_value() =>
        Same(Model(ExpressionKind.NullForgiving, X), Cs.NullForgiving(X), "x!");

    [Fact]
    public void Index_takes_the_expression_and_the_indexes()
    {
        Same(Model(ExpressionKind.Index, X, Y), Cs.Index(X, Y), "x[y]");
        Same(Model(ExpressionKind.Index, X, Y, Cs.Literal(0)), Cs.Index(X, Y, Cs.Literal(0)), "x[y, 0]");
    }

    [Fact]
    public void This_is_the_current_instance() => Same(Model(ExpressionKind.This), Cs.This(), "this");

    [Fact]
    public void Conditional_picks_one_of_two_values() =>
        Same(Model(ExpressionKind.Conditional, X, Y, Cs.Literal(0)), Cs.Conditional(X, Y, Cs.Literal(0)), "x ? y : 0");

    [Fact]
    public void Ref_is_a_ref_value() => Same(Model(ExpressionKind.Ref, X), Cs.Ref(X), "ref x");

    [Fact]
    public void RefArgument_passes_by_reference() =>
        Same(Cs.Call(Y, Model(ExpressionKind.Argument, X) with { ArgumentModifier = ArgumentModifier.Ref }),
            Cs.Call(Y, Cs.RefArgument(X)), "y(ref x)");

    [Fact]
    public void OutArgument_passes_an_output() =>
        Same(Cs.Call(Y, Model(ExpressionKind.Argument, X) with { ArgumentModifier = ArgumentModifier.Out }),
            Cs.Call(Y, Cs.OutArgument(X)), "y(out x)");

    [Fact]
    public void TypeReference_uses_a_type_as_an_expression()
    {
        var type = Cs.Type(typeof(Math));
        Same(Model(ExpressionKind.TypeReference) with { Type = type }, Cs.TypeReference(type), "global::System.Math");
        Assert.Equal("return int.MaxValue;", Render(Cs.TypeReference(Cs.Int).Member("MaxValue")));
    }

    [Fact]
    public void Generic_puts_type_arguments_on_a_name() =>
        Same(Cs.Id("Make") with { TypeArguments = new Values<CsType>(Cs.Int, "Foo") },
            Cs.Id("Make").Generic(Cs.Int, "Foo"), "Make<int, Foo>");

    [Fact]
    public void Generic_puts_type_arguments_on_a_member() =>
        Same(X.Member("Get") with { TypeArguments = new Values<CsType>(Cs.Int) },
            X.Member("Get").Generic(Cs.Int), "x.Get<int>");

    [Fact]
    public void Generic_puts_type_arguments_on_a_member_of_a_type()
    {
        var model = (Model(ExpressionKind.TypeReference) with { Type = Cs.Int }).Member("Create") with
        {
            TypeArguments = new Values<CsType>(Cs.String)
        };
        Same(model, Cs.TypeReference(Cs.Int).Member("Create").Generic(Cs.String), "int.Create<string>");
    }

    [Fact]
    public void Generic_on_Cs_is_the_instance_form()
    {
        Assert.Equal(X.Member("Get").Generic(Cs.Int), Cs.Generic(X.Member("Get"), Cs.Int));
        Same(Cs.Id("Make") with { TypeArguments = new Values<CsType>(Cs.Int) }, Cs.Generic(Cs.Id("Make"), Cs.Int), "Make<int>");
    }

    [Fact]
    public void Generic_replaces_earlier_type_arguments()
    {
        Assert.Equal(Cs.Id("Make").Generic("Foo"), Cs.Id("Make").Generic(Cs.Int).Generic("Foo"));
        Assert.Equal(Cs.Id("Make"), Cs.Id("Make").Generic(Cs.Int).Generic());
    }

    [Fact]
    public void Generic_is_refused_by_validation_on_anything_but_a_name_or_a_member()
    {
        var error = Assert.Throws<GenValidationException>(() => Render(Cs.Call(X).Generic(Cs.Int)));
        var diagnostic = Assert.Single(error.Diagnostics);
        Assert.Equal(("GEN065", "Generic type arguments require a name reference."), (diagnostic.Code, diagnostic.Message));
    }

    [Fact]
    public void String_is_the_string_type()
    {
        Assert.Equal(Cs.Type<string>(), Cs.String);
        Same(Model(ExpressionKind.TypeOf) with { Type = Cs.Type<string>() }, Cs.TypeOf(Cs.String), "typeof(string)");
    }

    [Fact]
    public void Precedence_parentheses_need_no_factory()
    {
        Assert.Equal("return (int)(x + y);", Render(Cs.Cast(Cs.Int, Cs.Binary(CsOperator.Add, X, Y))));
        Assert.Equal("return ((Foo)x).Name;", Render(Cs.Cast("Foo", X).Member("Name")));
        Assert.Equal("return (x + y)!;", Render(Cs.NullForgiving(Cs.Binary(CsOperator.Add, X, Y))));
        Assert.Equal("return !(x is int);", Render(Cs.Unary(CsOperator.Not, Cs.Is(X, Cs.TypePattern(Cs.Int)))));
        Assert.Equal("return (x ? y : x)[0];", Render(Cs.Index(Cs.Conditional(X, Y, X), Cs.Literal(0))));
    }

    static void Refused(CsExpression expression) => Assert.Equal("EMIT001",
        Assert.Single(Assert.Throws<GenValidationException>(() => Render(expression)).Diagnostics).Code);

    static void NeedsParentheses(Func<CsExpression, CsExpression> around, CsExpression operand, string text)
    {
        Refused(around(operand));
        Assert.Equal("return " + text + ";", Render(around(Cs.Parenthesized(operand))));
    }

    [Fact]
    public void Parenthesized_covers_what_precedence_does_not()
    {
        var array = Cs.NewArray(Cs.Int, Cs.Literal(3));
        Same(Model(ExpressionKind.Parenthesized, array), Cs.Parenthesized(array), "(new int[3])");
        NeedsParentheses(e => Cs.Index(e, Cs.Literal(0)), array, "(new int[3])[0]");
        NeedsParentheses(e => Cs.Cast("Sign", e), Cs.Literal(-1), "(Sign)(-1)");
        NeedsParentheses(e => Cs.Cast("Sign", e), Cs.Literal(-1.5), "(Sign)(-1.5D)");
        NeedsParentheses(e => Cs.Cast(Cs.Type<DayOfWeek>(), e), Cs.Literal(-1), "(global::System.DayOfWeek)(-1)");
        NeedsParentheses(e => Cs.Conditional(e, X, Y), Cs.Is(X, Cs.Int.Nullable()), "(x is int?) ? x : y");
        NeedsParentheses(e => Cs.Conditional(e, X, Y), Cs.As(X, Cs.Int.Nullable()), "(x as int?) ? x : y");
        NeedsParentheses(e => Cs.Conditional(X, e, Y), Cs.Lambda(Cs.Literal(1)), "x ? (() => 1) : y");
        NeedsParentheses(e => Cs.Binary(CsOperator.LessThan, e, Y), Cs.Id("F").Generic(Cs.Int), "(F<int>) < y");
    }

    [Fact]
    public void Ref_is_not_an_argument_form()
    {
        Refused(Cs.Call(Y, Cs.Ref(X)));
        Assert.Equal("return y(ref x);", Render(Cs.Call(Y, Cs.RefArgument(X))));
    }

    [Fact]
    public void ExplicitInterface_sets_the_interface_of_a_built_method()
    {
        var document = Cs.Document().Class("Shape").Base("IShape")
            .Method<int>("Sides").ExplicitInterface("IShape").Expression(Cs.Literal(4)).End()
            .End().Build();
        var model = new CsMethod(Cs.Int, "Sides")
        {
            ExplicitInterface = "IShape",
            Body = CsBody.FromExpression(Cs.Literal(4))
        };
        var method = Assert.Single(Assert.Single(document.Types).Members);
        Assert.Equal(model, method);
        var same = document with { Types = new[] { document.Types[0] with { Members = new CsMember[] { model } } } };
        Assert.Equal(same.Render(), document.Render());
        Assert.Contains("int IShape.Sides()", document.Render());
    }

    // Integration: the factories compose into a program that the real compiler builds and runs.
    [Trait("Category", "Integration")]
    public sealed class Compiler
    {
        static CsExpression Number(int value) => Cs.Literal(value);

        static CsType Inner => new("Inner")
        {
            Form = TypeForm.Nested,
            Element = "Outer",
            Arguments = new Values<CsType>(Cs.Int)
        };

        static CsStatement Expect(CsExpression condition) => Cs.If(
            Cs.Unary(CsOperator.Not, condition),
            Cs.Body(Cs.Throw(Cs.New(Cs.Type<InvalidOperationException>()))));

        static CsStatement ExpectEqual(CsExpression left, int right) =>
            Expect(Cs.Binary(CsOperator.Equal, left, Number(right)));

        static CsStatement[] Values() => new[]
        {
            Cs.Var("items", Cs.NewArray(Cs.Int, Number(3))),
            Cs.Var("grid", Cs.NewArray(Cs.Int, Number(2), Number(2))),
            Cs.Statement(Cs.Assign(Cs.Index(Cs.Id("grid"), Number(1), Number(1)), Number(5))),
            ExpectEqual(Cs.Index(Cs.Id("grid"), Number(1), Number(1)), 5),
            ExpectEqual(Cs.Index(Cs.Parenthesized(Cs.NewArray(Cs.Int, Number(1))), Number(0)), 0),
            Cs.Local(Cs.Int, "slot", Cs.Ref(Cs.Index(Cs.Id("items"), Number(0)))) with
            {
                VariableModifiers = CsVariableModifiers.Ref
            },
            Cs.Statement(Cs.Call(Cs.Id("Bump"), Cs.RefArgument(Cs.Id("slot")))),
            ExpectEqual(Cs.Index(Cs.Id("items"), Number(0)), 1),
            Cs.Local(Cs.Int, "given"),
            Cs.Statement(Cs.Call(Cs.Id("Give"), Cs.OutArgument(Cs.Id("given")))),
            ExpectEqual(Cs.Checked(Cs.Binary(CsOperator.Add, Cs.Id("given"), Cs.DefaultExpression(Cs.Int))), 7),
            Cs.Local(Cs.Int, "zero", Cs.DefaultExpression()),
            ExpectEqual(Cs.Conditional(Expression(), Cs.Id("zero"), Number(1)), 0),
            Cs.Var("listed", Cs.NewArray(Cs.Int) with
            {
                Initializer = new(ExpressionKind.Initializer, "", new[] { Number(9) })
            }),
            ExpectEqual(Cs.Index(Cs.Id("listed"), Number(0)), 9)
        };

        static CsExpression Expression() => Cs.Binary(CsOperator.Equal, Cs.Id("zero"), Number(0));

        static CsStatement[] Types() => new[]
        {
            Cs.Local("object", "value", Cs.New("Shape")),
            Expect(Cs.Is(Cs.Id("value"), "IShape")),
            Expect(Cs.Is(Cs.Id("value"), Cs.Type<object>())),
            Expect(Cs.Unary(CsOperator.Not, Cs.Is(Cs.Id("value"), Cs.Type(typeof(Environment.SpecialFolder))))),
            Expect(Cs.Unary(CsOperator.Not, Cs.Is(Cs.Id("value"), Cs.Type(typeof(List<int>.Enumerator))))),
            Expect(Cs.Unary(CsOperator.Not, Cs.Is(Cs.Id("value"), Cs.Generic("System.Collections.Generic.List", Cs.Int)))),
            Expect(Cs.Unary(CsOperator.Not, Cs.Is(Cs.Id("value"), Inner))),
            Cs.Local("object", "native", Cs.Cast("nint", Number(1))),
            Expect(Cs.Is(Cs.Id("native"), "nint")),
            Expect(Cs.Unary(CsOperator.Not, Cs.Is(Cs.Id("native"), "nuint"))),
            Expect(Cs.Id("IsA").Member("Check").Generic("IShape").Call(Cs.Id("value"))),
            ExpectEqual(Cs.Cast("IShape", Cs.Id("value")).Member("Sides").Call(), 4),
            Cs.Var("shape", Cs.As(Cs.Id("value"), "Shape")),
            Expect(Cs.Is(Cs.Id("shape"), Cs.NotPattern(Cs.ConstantPattern(Cs.Literal(null))))),
            Expect(Cs.Binary(CsOperator.Equal, Cs.NullForgiving(Cs.Id("shape")).Member("Self").Call(), Cs.Id("shape"))),
            Expect(Cs.Binary(CsOperator.Equal, Cs.TypeOf("Shape").Member("Name"), Cs.Literal("Shape"))),
            ExpectEqual(Cs.Cast("Sign", Cs.Parenthesized(Number(-1))).Member("GetHashCode").Call(), -1),
            ExpectEqual(Cs.TypeReference(Cs.Type(typeof(Math))).Member("Abs").Call(Number(-2)), 2),
            ExpectEqual(Cs.Id("Echo").Generic(Cs.Int).Call(Number(3)), 3),
            ExpectEqual(Cs.Generic(Cs.TypeReference("Tools").Member("Zero"), Cs.Int).Call(), 0),
            ExpectEqual(Cs.New("Tools").Member("Pass").Generic(Cs.Int).Call(Number(8)), 8),
            Expect(Cs.Binary(CsOperator.Equal, Cs.Id("Echo").Generic(Cs.String).Call(Cs.Literal("a")), Cs.Literal("a")))
        };

        const string Helpers = """

            interface IShape { int Sides(); }
            enum Sign { Minus = -1 }
            class Outer { public class Inner<T> { } }
            class Tools
            {
                public static T Zero<T>() where T : struct => default;
                public T Pass<T>(T value) => value;
            }
            partial class Program
            {
                static void Bump(ref int value) => value++;
                static void Give(out int value) => value = 7;
                static T Echo<T>(T value) => value;
                static void Main() => Run();
            }
            """;

        [Fact]
        public async Task Factory_built_code_compiles_and_runs()
        {
            var document = Cs.Document()
                .Class("Shape").Base("IShape")
                    .Method<int>("Sides").ExplicitInterface("IShape").Expression(Number(4)).End()
                    .Method("Shape", "Self").Public().Expression(Cs.This()).End()
                    .End()
                .Class("IsA").Static()
                    .Method(Cs.Bool, "Check").Public().Static().Generic("T").Parameter(Cs.Type<object>(), "value")
                        .Expression(Cs.Is(Cs.Id("value"), Cs.TypeParameter("T"))).End()
                    .End()
                .Class("Program").Partial()
                    .Method(Cs.Void, "Run").Static().Body(Values().Concat(Types()).ToArray()).End()
                    .End()
                .Build();
            await CompilerFixture.Run(document.Render() + Helpers, "14.0");
        }
    }
}
