namespace FInterpreter.CodeAnalysis.Symbols;

internal class TypeSymbol(string name) : Symbol(name)
{
    private readonly Dictionary<int, ArrayTypeSymbol> _arrayTypes = [];

    public override SymbolKind Kind => SymbolKind.Type;

    public static TypeSymbol GetType(object value)
    {
        var type = value.GetType();
        return type == typeof(bool)
            ? BuiltInTypes.Bool
            : type == typeof(int) 
            ? BuiltInTypes.Int
            : type == typeof(double)
            ? BuiltInTypes.Double
            : type == typeof(string) 
            ? BuiltInTypes.String 
            : BuiltInTypes.Object;
    }

    public virtual ArrayTypeSymbol GetArrayType(int dimension)
    {
        if (!_arrayTypes.TryGetValue(dimension, out var arrayType))
        {
            arrayType = new ArrayTypeSymbol(this, dimension);
            _arrayTypes[dimension] = arrayType;
        }

        return arrayType;
    }
}
