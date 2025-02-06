namespace FInterpreter.CodeAnalysis.Symbols;

internal sealed class DoubleTypeSymbol() : TypeSymbol("double"), IConverter
{
    public static ConversionType ClassifyConversion(TypeSymbol type)
    {
        if (type == BuiltInTypes.Int)
        {
            return ConversionType.Implicit;
        }
        else if (type == BuiltInTypes.Bool
            || type == BuiltInTypes.Any
            || type == BuiltInTypes.String)
        {
            return ConversionType.Explicit;
        }

        return ConversionType.None;
    }
}