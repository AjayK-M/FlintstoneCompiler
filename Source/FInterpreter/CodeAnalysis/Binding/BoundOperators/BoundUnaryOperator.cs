using System.Collections.Immutable;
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

    private static readonly ImmutableDictionary<(SyntaxKind, TypeSymbol), BoundUnaryOperator> _operators;

    static BoundUnaryOperator()
    {
        var operators = new List<BoundUnaryOperator>
        {
            new(SyntaxKind.PlusToken, BoundUnaryOperatorKind.Identity, BuiltInTypes.Int),
            new(SyntaxKind.MinusToken, BoundUnaryOperatorKind.Negation, BuiltInTypes.Int),
            new(SyntaxKind.TildeToken, BoundUnaryOperatorKind.BitwiseNegation, BuiltInTypes.Int),

            new(SyntaxKind.PlusToken, BoundUnaryOperatorKind.Identity, BuiltInTypes.Double),
            new(SyntaxKind.MinusToken, BoundUnaryOperatorKind.Negation, BuiltInTypes.Double),
            new(SyntaxKind.TildeToken, BoundUnaryOperatorKind.BitwiseNegation, BuiltInTypes.Double),

            new(SyntaxKind.BangToken, BoundUnaryOperatorKind.LogicalNegation, BuiltInTypes.Bool)
        };

        _operators = operators.ToDictionary(x => (x.SyntaxKind, x.OperandType)).ToImmutableDictionary();
    }

    public static BoundUnaryOperator Bind(SyntaxKind syntaxKind, TypeSymbol operandType)
    {
        if (_operators.TryGetValue((syntaxKind, operandType), out var boundOperator))
            return boundOperator;
        else
            return new BoundUnaryOperator(SyntaxKind.BadToken, BoundUnaryOperatorKind.Error, BuiltInTypes.Error,
              operandType);
    }
}