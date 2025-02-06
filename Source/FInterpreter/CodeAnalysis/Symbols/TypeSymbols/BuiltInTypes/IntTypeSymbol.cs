using System.Reflection.Metadata;

namespace FInterpreter.CodeAnalysis.Symbols;

internal sealed class IntTypeSymbol() : TypeSymbol("int"), IConverter
{
    public static ConversionType ClassifyConversion(TypeSymbol type)
    {
        return type == BuiltInTypes.Bool
           || type == BuiltInTypes.Double
           || type == BuiltInTypes.Any
           || type == BuiltInTypes.String
            ? ConversionType.Explicit
            : ConversionType.None;
    }
}