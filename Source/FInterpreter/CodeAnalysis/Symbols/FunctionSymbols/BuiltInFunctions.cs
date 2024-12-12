namespace FInterpreter.CodeAnalysis.Symbols;

internal sealed class BuiltInFunctions : BuiltInSymbols<BuiltInFunctions, FunctionSymbol>
{
    public static readonly PrintFunctionSymbol Print = new();
    public static readonly InputFunctionSymbol Input = new();
    public static readonly RandomFunctionSymbol Random = new();
    public static readonly AssertFunctionSymbol Assert = new();
}
