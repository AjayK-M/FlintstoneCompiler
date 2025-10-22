using System.Collections.Immutable;

namespace FInterpreter.CodeAnalysis.Symbols;

internal interface IBuiltInFunction
{
    public dynamic? Invoke(ImmutableArray<object?> arguments);
}