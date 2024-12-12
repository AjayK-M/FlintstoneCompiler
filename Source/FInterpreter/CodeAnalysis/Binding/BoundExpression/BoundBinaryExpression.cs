using FInterpreter.CodeAnalysis.Symbols;

namespace FInterpreter.CodeAnalysis.Binding;

internal sealed class BoundBinaryExpression(BoundExpression leftOperand, BoundBinaryOperator binaryOperator,
                                            BoundExpression rightOperand) 
: BoundExpression
{
    public override TypeSymbol Type => Operator.ResultType;
    public override BoundNodeKind Kind => BoundNodeKind.BinaryExpression;

    public BoundExpression LeftOperand { get; } = leftOperand;
    public BoundBinaryOperator Operator { get; } = binaryOperator;
    public BoundExpression RightOperand { get; } = rightOperand;
}