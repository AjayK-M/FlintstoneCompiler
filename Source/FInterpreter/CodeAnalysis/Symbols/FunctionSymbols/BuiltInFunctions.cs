namespace FInterpreter.CodeAnalysis.Symbols;

internal sealed class BuiltInFunctions : BuiltInSymbols<BuiltInFunctions, FunctionSymbol>
{
    public static readonly PrintFunction Print = new();
    public static readonly InputFunction Input = new();
    public static readonly RandomFunction Random = new();
    public static readonly AssertFunction Assert = new();
}