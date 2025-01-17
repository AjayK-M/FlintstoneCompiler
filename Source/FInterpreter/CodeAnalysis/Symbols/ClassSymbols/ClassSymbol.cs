using System.Collections.Immutable;

namespace FInterpreter.CodeAnalysis.Symbols;

internal sealed class ClassSymbol(string name, bool exported, ImmutableArray<ParameterVariableSymbol> parameters,
    TypeSymbol type)
: Symbol(name), IExportableSymbol, IParameterizableSymbol, ITypeableSymbol
{
    public override SymbolKind Kind => SymbolKind.Class;

    public bool Exported { get; } = exported;
    public ImmutableArray<ParameterVariableSymbol> Parameters { get; set; } = parameters;
    public TypeSymbol Type { get; } = type;
}