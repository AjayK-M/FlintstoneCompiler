using FInterpreter.CodeAnalysis.Symbols;

namespace FInterpreter.CodeAnalysis.Binding;

internal sealed class BoundClassComponent(ClassSymbol @class, BoundRootComponent root)
: BoundComponent
{
    public override BoundNodeKind Kind => BoundNodeKind.ClassComponent;

    public ClassSymbol Class { get; } = @class;
    public BoundRootComponent Root { get; } = root;
}
