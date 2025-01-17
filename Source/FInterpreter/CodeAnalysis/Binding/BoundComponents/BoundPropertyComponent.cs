using FInterpreter.CodeAnalysis.Symbols;

namespace FInterpreter.CodeAnalysis.Binding;

internal sealed class BoundPropertyComponent(PropertyVariableSymbol property, BoundExpression sourceExpression)
: BoundComponent()
{
    public override BoundNodeKind Kind => BoundNodeKind.PropertyComponent;

    public PropertyVariableSymbol Property { get; } = property;
    public BoundExpression SourceExpression { get; } = sourceExpression;
}