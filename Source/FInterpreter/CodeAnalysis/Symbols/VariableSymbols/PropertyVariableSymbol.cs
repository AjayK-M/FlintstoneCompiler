namespace FInterpreter.CodeAnalysis.Symbols;

internal sealed class PropertyVariableSymbol(string name, TypeSymbol type)
: VariableSymbol(name, readOnly: true, type), IExportableSymbol
{
    public override SymbolKind Kind => SymbolKind.PropertyVariable;

    public bool Exported => true;
}