using System.Collections.Immutable;

namespace FInterpreter.CodeAnalysis.Symbols;

internal interface IParameterizableSymbol
{
    ImmutableArray<ParameterVariableSymbol> Parameters { get; }
}