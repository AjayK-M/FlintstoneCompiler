namespace FInterpreter.CodeAnalysis.Symbols;

internal abstract class VariableSymbol(string name, bool isReadOnly, TypeSymbol type) 
: Symbol(name), ITypedSymbol
{
    private TypeSymbol _type = type;

    public bool IsReadOnly { get; } = isReadOnly;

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
