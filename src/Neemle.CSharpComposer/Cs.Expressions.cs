using Neemle.CSharpComposer.Model;

namespace Neemle.CSharpComposer;

public static partial class Cs
{
    public static CsExpression New(CsType type, params CsExpression[] arguments) =>
        new(ExpressionKind.New, "", arguments) { Type = type };

    // One length per dimension; the array's rank is the number of lengths.
    public static CsExpression NewArray(CsType elementType, params CsExpression[] lengths) =>
        new(ExpressionKind.Array, "", lengths) { Type = elementType, ArrayRank = lengths.Length };

    public static CsExpression Cast(CsType type, CsExpression value) =>
        new(ExpressionKind.Cast, "", new[] { value }) { Type = type };

    public static CsExpression As(CsExpression value, CsType type) =>
        new(ExpressionKind.As, "", new[] { value }) { Type = type };

    public static CsExpression Is(CsExpression value, CsPattern pattern) =>
        new(ExpressionKind.Is, "", new[] { value }) { Pattern = pattern };

    public static CsExpression TypeOf(CsType type) =>
        new(ExpressionKind.TypeOf, "", Values<CsExpression>.Empty) { Type = type };

    // `default`, or `default(T)` with a type. `Default()` is the switch label.
    public static CsExpression DefaultExpression(CsType? type = null) =>
        new(ExpressionKind.Default, "", Values<CsExpression>.Empty) { Type = type };

    public static CsExpression Checked(CsExpression value) => new(ExpressionKind.Checked, "", new[] { value });

    public static CsExpression NullForgiving(CsExpression value) =>
        new(ExpressionKind.NullForgiving, "", new[] { value });

    public static CsExpression Index(CsExpression receiver, params CsExpression[] indexes) =>
        new(ExpressionKind.Index, "", new Values<CsExpression>(indexes.Prepend(receiver)));

    public static CsExpression This() => new(ExpressionKind.This, "", Values<CsExpression>.Empty);

    public static CsExpression Conditional(CsExpression condition, CsExpression whenTrue, CsExpression whenFalse) =>
        new(ExpressionKind.Conditional, "", new[] { condition, whenTrue, whenFalse });

    // A `ref` value, as in `return ref x` or `ref var y = ref x`. For a `ref` argument use RefArgument.
    public static CsExpression Ref(CsExpression value) => new(ExpressionKind.Ref, "", new[] { value });

    public static CsExpression RefArgument(CsExpression value) => ModifiedArgument(ArgumentModifier.Ref, value);

    public static CsExpression OutArgument(CsExpression value) => ModifiedArgument(ArgumentModifier.Out, value);

    static CsExpression ModifiedArgument(ArgumentModifier modifier, CsExpression value) =>
        new(ExpressionKind.Argument, "", new[] { value }) { ArgumentModifier = modifier };

    public static CsExpression TypeReference(CsType type) =>
        new(ExpressionKind.TypeReference, "", Values<CsExpression>.Empty) { Type = type };

    public static CsExpression GenericName(string name, params CsType[] typeArguments) =>
        Id(name) with { TypeArguments = typeArguments };

    public static CsExpression GenericMember(CsExpression expression, string name, params CsType[] typeArguments) =>
        expression.Member(name) with { TypeArguments = typeArguments };

    public static CsExpression GenericMember(CsType type, string name, params CsType[] typeArguments) =>
        GenericMember(TypeReference(type), name, typeArguments);

    // The renderer adds the parentheses that precedence needs. This is for the places where it does not, such as
    // indexing a new array, `(new int[3])[0]`, or casting a negative literal to a named type, `(Color)(-1)`.
    public static CsExpression Parenthesized(CsExpression value) =>
        new(ExpressionKind.Parenthesized, "", new[] { value });
}
