using FInterpreter.CodeAnalysis.Symbols;

namespace FInterpreter.CodeAnalysis.Binding;

internal sealed class BoundConversionExpression(TypeSymbol type, BoundExpression expression) 
: BoundExpression
{
    public override BoundNodeKind Kind => BoundNodeKind.ConversionExpression;
    public override TypeSymbol Type { get; } = type;

    public BoundExpression Expression { get; } = expression;
}