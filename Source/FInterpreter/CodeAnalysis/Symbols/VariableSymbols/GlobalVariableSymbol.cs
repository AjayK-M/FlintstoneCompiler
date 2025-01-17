namespace FInterpreter.CodeAnalysis.Symbols;

internal sealed class GlobalVariableSymbol(string name, bool readOnly, TypeSymbol type)
: VariableSymbol(name, readOnly, type)
{
    public override SymbolKind Kind => SymbolKind.GlobalVariable;
}