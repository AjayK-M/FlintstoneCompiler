using System.Collections.Immutable;
using FInterpreter.CodeAnalysis.Symbols;

namespace FInterpreter.CodeAnalysis.Binding;

internal sealed class BoundAccessExpression(ImmutableArray<BoundVariableExpression> variableExpressions,
                                            BoundExpression memberExpression) 
: BoundExpression
{
    public override BoundNodeKind Kind => BoundNodeKind.MemberExpression;
    public override TypeSymbol Type => MemberExpression.Type;

    public ImmutableArray<BoundVariableExpression> VariableExpressions { get; } = variableExpressions;
    public BoundExpression MemberExpression { get; } = memberExpression;
}