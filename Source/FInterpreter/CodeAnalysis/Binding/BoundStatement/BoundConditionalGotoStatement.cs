namespace FInterpreter.CodeAnalysis.Binding;

internal sealed class BoundConditionalGotoStatement(BoundExpression conditionExpression, BoundLabel label) 
: BoundStatement
{
    public override BoundNodeKind Kind => BoundNodeKind.ConditionalGotoStatement;

    public BoundExpression ConditionExpression { get; } = conditionExpression;
    public BoundLabel Label { get; } = label;
}
