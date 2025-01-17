namespace FInterpreter.CodeAnalysis.Symbols;

internal abstract class VariableSymbol(string name, bool readOnly, TypeSymbol type) 
: Symbol(name), ITypeableSymbol
{
    private TypeSymbol _type = type;

    public bool ReadOnly { get; } = readOnly;

    public TypeSymbol Type
    {
        get => _type;

        set
        {
            if (_type == BuiltInTypes.Object)
            {
                _type = value;
            }
        }
    }
}