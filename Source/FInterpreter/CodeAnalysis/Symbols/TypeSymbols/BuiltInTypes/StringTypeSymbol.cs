namespace FInterpreter.CodeAnalysis.Symbols;

internal sealed class StringTypeSymbol() : TypeSymbol("string"), IConverter
{
    public static ConversionType ClassifyConversion(TypeSymbol type)
    {
        return type == BuiltInTypes.Any
               || type == BuiltInTypes.Bool
               || type == BuiltInTypes.Double
               || type == BuiltInTypes.Int
            ? ConversionType.Explicit
            : ConversionType.None;
    }
}