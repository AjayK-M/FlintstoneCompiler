using System.Collections.Immutable;
using FInterpreter.CodeAnalysis.Symbols;
using FInterpreter.CodeAnalysis.Syntax;

namespace FInterpreter.CodeAnalysis.Binding;

internal sealed class BoundBinaryOperator
{
    private BoundBinaryOperator(SyntaxKind syntaxKind, BoundBinaryOperatorKind operatorKind, TypeSymbol leftOperandType,
      TypeSymbol rightOperandType, TypeSymbol resultType)
    {
        SyntaxKind = syntaxKind;
        OperatorKind = operatorKind;
        LeftOperandType = leftOperandType;
        RightOperandType = rightOperandType;
        ResultType = resultType;
    }

    private BoundBinaryOperator(SyntaxKind syntaxKind, BoundBinaryOperatorKind operatorKind, TypeSymbol type)
    : this(syntaxKind, operatorKind, type, type, type)
    { }

    public SyntaxKind SyntaxKind { get; }
    public BoundBinaryOperatorKind OperatorKind { get; }
    private TypeSymbol LeftOperandType { get; }
    private TypeSymbol RightOperandType { get; }
    public TypeSymbol ResultType { get; }


    private static readonly ImmutableDictionary<(SyntaxKind, TypeSymbol, TypeSymbol), BoundBinaryOperator> _operators;

    static BoundBinaryOperator()
    {
        List<BoundBinaryOperator> operators = [
        new(SyntaxKind.AmpersandToken, BoundBinaryOperatorKind.BitwiseAnd, BuiltInTypes.Int),
        new(SyntaxKind.PipeToken, BoundBinaryOperatorKind.BitwiseOr, BuiltInTypes.Int),

        new(SyntaxKind.EqualsEqualsToken, BoundBinaryOperatorKind.Equality, BuiltInTypes.Bool),
        new(SyntaxKind.BangEqualsToken, BoundBinaryOperatorKind.InEquality, BuiltInTypes.Bool),
        new(SyntaxKind.AmpersandAmpersandToken, BoundBinaryOperatorKind.LogicalAnd, BuiltInTypes.Bool),
        new(SyntaxKind.PipePipeToken, BoundBinaryOperatorKind.LogicalOr, BuiltInTypes.Bool),
        new(SyntaxKind.AmpersandToken, BoundBinaryOperatorKind.BitwiseAnd, BuiltInTypes.Bool),
        new(SyntaxKind.PipeToken, BoundBinaryOperatorKind.BitwiseOr, BuiltInTypes.Bool),
        new(SyntaxKind.CaretToken, BoundBinaryOperatorKind.BitwiseXor, BuiltInTypes.Bool),

        new(SyntaxKind.PlusToken, BoundBinaryOperatorKind.Addition, BuiltInTypes.String),
        new(SyntaxKind.EqualsEqualsToken, BoundBinaryOperatorKind.Equality, BuiltInTypes.String, BuiltInTypes.String,
          BuiltInTypes.Bool),
        new(SyntaxKind.BangEqualsToken, BoundBinaryOperatorKind.InEquality, BuiltInTypes.String, BuiltInTypes.String,
          BuiltInTypes.Bool)
        ];

        DefineNumberBinaryOperators(operators, BuiltInTypes.Int);
        DefineNumberBinaryOperators(operators, BuiltInTypes.Double);
        DefineNumberBinaryOperators(operators, BuiltInTypes.Int, BuiltInTypes.Double);
        DefineNumberBinaryOperators(operators, BuiltInTypes.Double, BuiltInTypes.Int);

        _operators = operators.ToDictionary(static x => (x.SyntaxKind, x.LeftOperandType, x.RightOperandType))
                              .ToImmutableDictionary();
    }

    private static void DefineNumberBinaryOperators(List<BoundBinaryOperator> operators, TypeSymbol leftOperandType,
      TypeSymbol? rightOperandType = null)
    {
        rightOperandType ??= leftOperandType;
        TypeSymbol returnType = rightOperandType == BuiltInTypes.Double || leftOperandType == BuiltInTypes.Double
            ? BuiltInTypes.Double : BuiltInTypes.Int;

        operators.AddRange(
        [
            new(SyntaxKind.PlusToken, BoundBinaryOperatorKind.Addition, leftOperandType, rightOperandType, returnType),
            new(SyntaxKind.MinusToken, BoundBinaryOperatorKind.Subtraction, leftOperandType, rightOperandType,
              returnType),
            new(SyntaxKind.StarToken, BoundBinaryOperatorKind.Multiplication, leftOperandType, rightOperandType,
              returnType),
            new(SyntaxKind.ForwardSlashToken, BoundBinaryOperatorKind.Division, leftOperandType, rightOperandType,
              returnType),
            new(SyntaxKind.CaretToken, BoundBinaryOperatorKind.Exponential, leftOperandType, rightOperandType,
              returnType),

            new(SyntaxKind.EqualsEqualsToken, BoundBinaryOperatorKind.Equality, leftOperandType, rightOperandType,
              BuiltInTypes.Bool),
            new(SyntaxKind.BangEqualsToken, BoundBinaryOperatorKind.InEquality, leftOperandType, rightOperandType,
              BuiltInTypes.Bool),
            new(SyntaxKind.LessThanToken, BoundBinaryOperatorKind.LessThan, leftOperandType, rightOperandType, BuiltInTypes.Bool),
            new(SyntaxKind.LessThanOrEqualToToken, BoundBinaryOperatorKind.LessThanOrEqualTo, leftOperandType,
              rightOperandType, BuiltInTypes.Bool),
            new(SyntaxKind.GreaterThanToken, BoundBinaryOperatorKind.GreaterThan, leftOperandType, rightOperandType,
              BuiltInTypes.Bool),
            new(SyntaxKind.GreaterThanOrEqualToToken, BoundBinaryOperatorKind.GreaterThanOrEqualTo, leftOperandType,
              rightOperandType, BuiltInTypes.Bool)
        ]);
    }

    public static BoundBinaryOperator Bind(SyntaxKind syntaxKind, TypeSymbol leftOperandType,
        TypeSymbol rightOperandType)
    {
        if (_operators.TryGetValue((syntaxKind, leftOperandType, rightOperandType), out var binaryOperator))
            return binaryOperator;
        else
            return new BoundBinaryOperator(SyntaxKind.BadToken, BoundBinaryOperatorKind.Error, leftOperandType,
              rightOperandType, BuiltInTypes.Error);
    }
}