namespace FInterpreter.CodeAnalysis.Symbols;

internal abstract class VariableSymbol(string name, bool readOnly, TypeSymbol type)
: Symbol(name), ITypeableSymbol
{
    public bool ReadOnly { get; } = readOnly;

    public TypeSymbol Type { get; set; } = type;
}