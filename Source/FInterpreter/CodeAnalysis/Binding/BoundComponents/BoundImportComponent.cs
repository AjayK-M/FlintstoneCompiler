using FInterpreter.CodeAnalysis.Symbols;

namespace FInterpreter.CodeAnalysis.Binding;

internal sealed class BoundImportComponent(ImportVariableSymbol importVariable)
: BoundComponent
{
    public override BoundNodeKind Kind => BoundNodeKind.ImportComponent;

    public ImportVariableSymbol ImportVariable { get; } = importVariable;
}
