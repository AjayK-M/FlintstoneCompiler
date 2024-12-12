namespace FInterpreter.CodeAnalysis.Symbols;

internal sealed class ArrayTypeSymbol(TypeSymbol type, int dimension) : TypeSymbol(type.Name)
{
    public TypeSymbol Type { get; } = type;
    public int Dimension { get; } = dimension;

    public override ArrayTypeSymbol GetArrayType(int dimension)
    {
        throw new Exception("Array of an array is not supported.");
    }
}
