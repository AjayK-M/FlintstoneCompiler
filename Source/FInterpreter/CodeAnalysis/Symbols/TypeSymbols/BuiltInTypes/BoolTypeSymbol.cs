namespace FInterpreter.CodeAnalysis.Symbols;

internal sealed class BoolTypeSymbol() : TypeSymbol("bool"), IConverter
{
    public static ConversionType ClassifyConversion(TypeSymbol type)
    {
        if (type == BuiltInTypes.Double || type == BuiltInTypes.Int)
        {
            return ConversionType.Implicit;
        }
        else if (type == BuiltInTypes.Object || type == BuiltInTypes.String)
        {
            return ConversionType.Explicit;
        }

        return ConversionType.None;
    }
}
