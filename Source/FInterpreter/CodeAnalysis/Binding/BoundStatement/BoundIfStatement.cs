using System.Collections.Immutable;

namespace FInterpreter.CodeAnalysis.Binding;

internal sealed class BoundIfStatement(ImmutableArray<BoundExpression?> conditionExpressions,
                                       ImmutableArray<BoundStatement> bodyStatements)
: BoundStatement
{
    public override BoundNodeKind Kind => BoundNodeKind.IfStatement;

    public ImmutableArray<BoundExpression?> ConditionExpressions { get; } = conditionExpressions;
    public ImmutableArray<BoundStatement> BodyStatements { get; } = bodyStatements;
}
