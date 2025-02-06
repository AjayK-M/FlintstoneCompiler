using FInterpreter.CodeAnalysis.Symbols;

namespace FInterpreter.CodeAnalysis.Binding;

internal sealed class BoundImportComponent(ImportSymbol import)
: BoundComponent
{
    public override BoundNodeKind Kind => BoundNodeKind.ImportComponent;

    public ImportSymbol Import { get; } = import;
}