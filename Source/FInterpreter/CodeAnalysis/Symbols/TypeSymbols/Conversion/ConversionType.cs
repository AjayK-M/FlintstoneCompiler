namespace FInterpreter.CodeAnalysis.Symbols;

[Flags]
internal enum ConversionType
{
    None = 1,
    Implicit = 2,
    Explicit = 4,
    Identity = Implicit | Explicit,
}
