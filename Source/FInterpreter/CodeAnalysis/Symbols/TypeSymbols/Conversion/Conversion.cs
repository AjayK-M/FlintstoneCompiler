namespace FInterpreter.CodeAnalysis.Symbols;

internal sealed class Conversion(ConversionType type)
{
    public ConversionType Type { get; } = type;

    public static ConversionType Classify(TypeSymbol from, TypeSymbol to)
    {
        if (from == to || (from != BuiltInTypes.Void && to == BuiltInTypes.Any))
        {
            return ConversionType.Identity;
        }

        if (to is IConverter converter)
        {
            var classifyConversion = to.GetType().GetMethod(nameof(IConverter.ClassifyConversion));
            var conversionType = classifyConversion?.Invoke(to, [from]);
            return conversionType != null ? (ConversionType)conversionType : ConversionType.None;
        }

        return ConversionType.None;
    }
}