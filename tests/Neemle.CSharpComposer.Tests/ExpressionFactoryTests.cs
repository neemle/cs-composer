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
    public void NewArray_takes_one_length_per_dimension()
    {
        Same(Model(ExpressionKind.Array, X) with { Type = Cs.Int }, Cs.NewArray(Cs.Int, X), "new int[x]");
        Same(Model(ExpressionKind.Array, X, Y) with { Type = Cs.Int, ArrayRank = 2 }, Cs.NewArray(Cs.Int, X, Y), "new int[x, y]");
        Same(Model(ExpressionKind.Array, X) with { Type = Cs.Int.Array() }, Cs.NewArray(Cs.Int.Array(), X), "new int[x][]");
    }

    [Fact]
    public void NewArray_without_a_length_is_refused_by_validation()
    {
        var error = Assert.Throws<GenValidationException>(() => Render(Cs.NewArray(Cs.Int)));
        Assert.Contains(error.Diagnostics, d => d.Code == "GEN092");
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
        Assert.Equal("return x is int;", Render(Cs.Is(X, Cs.TypePattern(Cs.Int))));
        // A named type with no designation reads back as a constant pattern, so it is written as one.
        var uri = Cs.ConstantPattern(Cs.TypeReference(Cs.Type<Uri>()));
        Assert.Equal("return x is global::System.Uri;", Render(Cs.Is(X, uri)));
    }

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
    public void Index_takes_the_receiver_and_the_indexes()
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
    public void GenericName_is_a_name_with_type_arguments() =>
        Same(Cs.Id("Make") with { TypeArguments = new Values<CsType>(Cs.Int, "Foo") },
            Cs.GenericName("Make", Cs.Int, "Foo"), "Make<int, Foo>");

    [Fact]
    public void GenericMember_is_a_member_with_type_arguments() =>
        Same(X.Member("Get") with { TypeArguments = new Values<CsType>(Cs.Int) },
            Cs.GenericMember(X, "Get", Cs.Int), "x.Get<int>");

    [Fact]
    public void GenericMember_on_a_type_references_the_type()
    {
        CsType type = "Factory";
        var model = (Model(ExpressionKind.TypeReference) with { Type = type }).Member("Create") with
        {
            TypeArguments = new Values<CsType>(Cs.Int)
        };
        Same(model, Cs.GenericMember(type, "Create", Cs.Int), "Factory.Create<int>");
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

    [Fact]
    public void Parenthesized_covers_what_precedence_does_not()
    {
        var array = Cs.NewArray(Cs.Int, Cs.Literal(3));
        var negative = Cs.Literal(-1);
        Assert.Throws<GenValidationException>(() => Render(Cs.Index(array, Cs.Literal(0))));
        Assert.Throws<GenValidationException>(() => Render(Cs.Cast("Sign", negative)));
        Same(Model(ExpressionKind.Parenthesized, array), Cs.Parenthesized(array), "(new int[3])");
        Assert.Equal("return (new int[3])[0];", Render(Cs.Index(Cs.Parenthesized(array), Cs.Literal(0))));
        Assert.Equal("return (Sign)(-1);", Render(Cs.Cast("Sign", Cs.Parenthesized(negative))));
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
            ExpectEqual(Cs.Conditional(Expression(), Cs.Id("zero"), Number(1)), 0)
        };

        static CsExpression Expression() => Cs.Binary(CsOperator.Equal, Cs.Id("zero"), Number(0));

        static CsStatement[] Types() => new[]
        {
            Cs.Local("object", "value", Cs.New("Shape")),
            Expect(Cs.Is(Cs.Id("value"), Cs.ConstantPattern(Cs.TypeReference("IShape")))),
            ExpectEqual(Cs.Cast("IShape", Cs.Id("value")).Member("Sides").Call(), 4),
            Cs.Var("shape", Cs.As(Cs.Id("value"), "Shape")),
            Expect(Cs.Is(Cs.Id("shape"), Cs.NotPattern(Cs.ConstantPattern(Cs.Literal(null))))),
            Expect(Cs.Binary(CsOperator.Equal, Cs.NullForgiving(Cs.Id("shape")).Member("Self").Call(), Cs.Id("shape"))),
            Expect(Cs.Binary(CsOperator.Equal, Cs.TypeOf("Shape").Member("Name"), Cs.Literal("Shape"))),
            ExpectEqual(Cs.Cast("Sign", Cs.Parenthesized(Number(-1))).Member("GetHashCode").Call(), -1),
            ExpectEqual(Cs.TypeReference(Cs.Type(typeof(Math))).Member("Abs").Call(Number(-2)), 2),
            ExpectEqual(Cs.GenericName("Echo", Cs.Int).Call(Number(3)), 3),
            ExpectEqual(Cs.GenericMember("Tools", "Zero", Cs.Int).Call(), 0),
            ExpectEqual(Cs.GenericMember(Cs.New("Tools"), "Pass", Cs.Int).Call(Number(8)), 8)
        };

        const string Helpers = """

            interface IShape { int Sides(); }
            enum Sign { Minus = -1 }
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
                .Class("Program").Partial()
                    .Method(Cs.Void, "Run").Static().Body(Values().Concat(Types()).ToArray()).End()
                    .End()
                .Build();
            await CompilerFixture.Run(document.Render() + Helpers, "14.0");
        }
    }
}
