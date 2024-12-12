using System.Collections.Immutable;

namespace FInterpreter.CodeAnalysis.Symbols;

interface IParameterizedSymbol
{
    ImmutableArray<ParameterSymbol> Parameters { get; }
}