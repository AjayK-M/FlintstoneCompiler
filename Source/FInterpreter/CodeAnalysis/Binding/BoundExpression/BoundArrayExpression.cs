using System.Collections.Immutable;
using FInterpreter.CodeAnalysis.Symbols;

namespace FInterpreter.CodeAnalysis.Binding;

internal sealed class BoundArrayExpression(TypeSymbol type, ImmutableArray<BoundExpression> ElementExpressions)
: BoundExpression
{
    public override BoundNodeKind Kind => BoundNodeKind.ArrayExpression;
    public override TypeSymbol Type { get; } = type;

    public ImmutableArray<BoundExpression> ElementExpressions { get; } = ElementExpressions;
}
