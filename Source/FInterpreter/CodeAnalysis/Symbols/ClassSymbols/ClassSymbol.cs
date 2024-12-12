using System.Collections.Immutable;

namespace FInterpreter.CodeAnalysis.Symbols;

internal sealed class ClassSymbol(string name, ImmutableArray<ParameterSymbol> parameters, TypeSymbol type)
: Symbol(name), IParameterizedSymbol, ITypedSymbol
{
    public override SymbolKind Kind => SymbolKind.Class;

    public TypeSymbol Type { get; } = type;
    public ImmutableArray<ParameterSymbol> Parameters { get; set; } = parameters;
}