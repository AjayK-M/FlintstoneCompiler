namespace FInterpreter.CodeAnalysis.Binding;

internal sealed class BoundWhileStatement(BoundLabel continueLabel, BoundLabel breakLabel,
                                          BoundExpression conditionExpression, BoundStatement bodyStatement) 
: BoundLoopBaseStatement(continueLabel, breakLabel, bodyStatement)
{
    public override BoundNodeKind Kind => BoundNodeKind.WhileStatement;

    public BoundExpression ConditionExpression { get; } = conditionExpression;
}