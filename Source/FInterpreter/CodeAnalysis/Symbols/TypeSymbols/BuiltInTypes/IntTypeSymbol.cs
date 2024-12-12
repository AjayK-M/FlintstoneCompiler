namespace FInterpreter.CodeAnalysis.Symbols;

internal sealed class IntTypeSymbol() : TypeSymbol("int"), IConverter
{
    public static ConversionType ClassifyConversion(TypeSymbol type)
    {
        if (type == BuiltInTypes.Bool)
        {
            return ConversionType.Implicit;
        }
        else if (type == BuiltInTypes.Double
                 || type == BuiltInTypes.Object
                 || type == BuiltInTypes.String)
        {
            return ConversionType.Explicit;
        }

        return ConversionType.None;
    }
}
