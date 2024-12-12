namespace FInterpreter.CodeAnalysis.Symbols;

internal sealed class BuiltInTypes : BuiltInSymbols<BuiltInTypes, TypeSymbol>
{
    public static readonly TypeSymbol Error = new("?");
    public static readonly TypeSymbol Void = new("void");
    public static readonly TypeSymbol Object = new("object");
    public static readonly BoolTypeSymbol Bool = new();
    public static readonly IntTypeSymbol Int = new();
    public static readonly DoubleTypeSymbol Double = new();
    public static readonly StringTypeSymbol String = new();
}
