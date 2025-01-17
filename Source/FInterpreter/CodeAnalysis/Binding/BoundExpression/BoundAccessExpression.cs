using System.Collections.Immutable;
using FInterpreter.CodeAnalysis.Symbols;

namespace FInterpreter.CodeAnalysis.Binding;

internal sealed class BoundAccessExpression(
    ImmutableArray<BoundExpression> accessExpressions, BoundExpression memberExpression) 
: BoundExpression
{
    public override BoundNodeKind Kind => BoundNodeKind.AccessExpression;
    public override TypeSymbol Type => MemberExpression.Type;

    public ImmutableArray<BoundExpression> AccessExpressions { get; } = accessExpressions;
    public BoundExpression MemberExpression { get; } = memberExpression;
}