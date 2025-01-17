namespace FInterpreter.CodeAnalysis.Symbols;

internal sealed class LocalVariableSymbol(string name, bool readOnly, TypeSymbol type) 
: VariableSymbol(name, readOnly, type)
{
    public override SymbolKind Kind => SymbolKind.LocalVariable;
}