namespace FInterpreter.CodeAnalysis.Binding;

internal sealed class BoundLoopStatement(BoundLabel continueLabel, BoundLabel breakLabel,
                                         BoundStatement? initializationStatement, BoundExpression conditionExpression,
                                         BoundStatement? incrementStatement, BoundStatement bodyStatement) 
: BoundLoopBaseStatement(continueLabel, breakLabel, bodyStatement)
{
    public override BoundNodeKind Kind => BoundNodeKind.LoopStatement;

    public BoundStatement? InitializationStatement { get; } = initializationStatement;
    public BoundExpression ConditionExpression { get; } = conditionExpression;
    public BoundStatement? IncrementStatement { get; } = incrementStatement;
}