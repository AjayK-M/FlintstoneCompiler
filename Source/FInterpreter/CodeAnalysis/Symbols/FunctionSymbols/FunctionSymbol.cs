using System.Collections.Immutable;

namespace FInterpreter.CodeAnalysis.Symbols;

internal class FunctionSymbol(string name, ImmutableArray<ParameterSymbol> parameters, TypeSymbol type)
: Symbol(name), IParameterizedSymbol, ITypedSymbol
{
    public override SymbolKind Kind => SymbolKind.Function;

    public TypeSymbol Type { get; set; } = type;
    public ImmutableArray<ParameterSymbol> Parameters { get; set; } = parameters;
}
