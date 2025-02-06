namespace FInterpreter.CodeAnalysis.Symbols;

internal sealed class BoolTypeSymbol() : TypeSymbol("bool"), IConverter
{
    public static ConversionType ClassifyConversion(TypeSymbol type)
    {
        return type == BuiltInTypes.Double
            || type == BuiltInTypes.Int
            || type == BuiltInTypes.Any
            || type == BuiltInTypes.String
            ? ConversionType.Explicit
            : ConversionType.None;
    }
}