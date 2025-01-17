namespace FInterpreter.CodeAnalysis.Symbols;

internal sealed class ParameterVariableSymbol(string name, TypeSymbol type)
: VariableSymbol(name, readOnly: true, type)
{
    public override SymbolKind Kind => SymbolKind.ParameterVariable;
}