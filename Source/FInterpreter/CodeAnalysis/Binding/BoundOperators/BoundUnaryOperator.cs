using FInterpreter.CodeAnalysis.Symbols;
using FInterpreter.CodeAnalysis.Syntax;

namespace FInterpreter.CodeAnalysis.Binding;

internal sealed class BoundUnaryOperator
{
    private BoundUnaryOperator(SyntaxKind syntaxKind, BoundUnaryOperatorKind operatorKind, TypeSymbol operandType,
                               TypeSymbol resultType)
    {
        SyntaxKind = syntaxKind;
        OperatorKind = operatorKind;
        OperandType = operandType;
        ResultType = resultType;
    }

    private BoundUnaryOperator(SyntaxKind syntaxKind, BoundUnaryOperatorKind operatorKind, TypeSymbol operandType)
    : this(syntaxKind, operatorKind, operandType, operandType)
    { }

    public SyntaxKind SyntaxKind { get; }
    public BoundUnaryOperatorKind OperatorKind { get; }
    public TypeSymbol OperandType { get; }
    public TypeSymbol ResultType { get; }

    private static readonly BoundUnaryOperator[] _operators =
    [
        new(SyntaxKind.PlusToken, BoundUnaryOperatorKind.Identity, BuiltInTypes.Int),
        new(SyntaxKind.MinusToken, BoundUnaryOperatorKind.Negation, BuiltInTypes.Int),
        new(SyntaxKind.TildeToken, BoundUnaryOperatorKind.BitwiseNegation, BuiltInTypes.Int),

        new(SyntaxKind.PlusToken, BoundUnaryOperatorKind.Identity, BuiltInTypes.Double),
        new(SyntaxKind.MinusToken, BoundUnaryOperatorKind.Negation, BuiltInTypes.Double),
        new(SyntaxKind.TildeToken, BoundUnaryOperatorKind.BitwiseNegation, BuiltInTypes.Double),

        new(SyntaxKind.BangToken, BoundUnaryOperatorKind.LogicalNegation, BuiltInTypes.Bool),
    ];

    public static BoundUnaryOperator Bind(SyntaxKind syntaxKind, TypeSymbol operandType)
    {
        foreach (var unaryOperator in _operators)
        {
            if (unaryOperator.SyntaxKind == syntaxKind && unaryOperator.OperandType == operandType)
            {
                return unaryOperator;
            }
        }

        return new BoundUnaryOperator(SyntaxKind.BadToken, BoundUnaryOperatorKind.Error, BuiltInTypes.Error, operandType);
    }
}