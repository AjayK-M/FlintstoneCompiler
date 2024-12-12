namespace FInterpreter.CodeAnalysis.Symbols;

internal sealed class LocalVariableSymbol(string name, bool isReadOnly, TypeSymbol type) 
: VariableSymbol(name, isReadOnly, type)
{
    public override SymbolKind Kind => SymbolKind.LocalVariable;
}

