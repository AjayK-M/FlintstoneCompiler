using FInterpreter.CodeAnalysis.Symbols;

namespace FInterpreter.CodeAnalysis.Binding;

internal sealed class BoundLiteralExpression(object value) 
: BoundExpression
{
    public override TypeSymbol Type { get; } = TypeSymbol.GetType(value);
    public override BoundNodeKind Kind => BoundNodeKind.LiteralExpression;

    public object Value { get; } = value;
}