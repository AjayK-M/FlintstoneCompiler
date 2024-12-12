namespace FInterpreter.CodeAnalysis.Symbols;

internal interface IConverter
{
    public static abstract ConversionType ClassifyConversion(TypeSymbol type);
}
