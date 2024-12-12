using FInterpreter.CodeAnalysis.Symbols;

namespace FInterpreter.CodeAnalysis.Binding;

internal sealed class BoundFunctionComponent(FunctionSymbol function, BoundBlockStatement statement)
: BoundComponent
{
    public override BoundNodeKind Kind => BoundNodeKind.FunctionComponent;

    public FunctionSymbol Function { get; } = function;
    public BoundBlockStatement Statement { get; } = statement;
}
