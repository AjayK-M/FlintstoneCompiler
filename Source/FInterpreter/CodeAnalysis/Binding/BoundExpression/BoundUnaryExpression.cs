using FInterpreter.CodeAnalysis.Symbols;

namespace FInterpreter.CodeAnalysis.Binding;

internal sealed class BoundUnaryExpression(BoundUnaryOperator unaryOperator, BoundExpression operand) 
: BoundExpression
{
    public override TypeSymbol Type => Operator.ResultType;
    public override BoundNodeKind Kind => BoundNodeKind.UnaryExpression;

    public BoundUnaryOperator Operator { get; } = unaryOperator;
    public BoundExpression Operand { get; } = operand;
}