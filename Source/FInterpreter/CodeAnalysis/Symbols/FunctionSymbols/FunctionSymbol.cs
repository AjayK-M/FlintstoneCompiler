using System.Collections.Immutable;

namespace FInterpreter.CodeAnalysis.Symbols;

internal class FunctionSymbol(string name, bool exported, ImmutableArray<ParameterVariableSymbol> parameters,
    TypeSymbol type)
: Symbol(name), IExportableSymbol, IParameterizableSymbol, ITypeableSymbol
{
    public override SymbolKind Kind => SymbolKind.Function;

    public bool Exported { get; } = exported;
    public ImmutableArray<ParameterVariableSymbol> Parameters { get; set; } = parameters;
    public TypeSymbol Type { get; set; } = type;
}