using System.Collections.Immutable;

namespace FInterpreter.CodeAnalysis.Symbols;

internal class AssertFunction : FunctionSymbol, IBuiltInFunction
{
    private static readonly ImmutableArray<ParameterVariableSymbol> _parameters =
    [
        new ParameterVariableSymbol("expected", BuiltInTypes.Any),
        new ParameterVariableSymbol("actual", BuiltInTypes.Any)
    ];

    public AssertFunction() : base("Assert", exported: true, _parameters, BuiltInTypes.Void) { }

    public dynamic? Invoke(ImmutableArray<object> arguments)
    {
        if (arguments.Length != _parameters.Length)
        {
            var parameterCountError =
                @$"Function '{Name}' requires [{_parameters.Length}] 
                parameter(s) but was called with [{arguments.Length}] argument(s).";
            throw new Exception(parameterCountError);
        }

        var expected = arguments.First();
        var actual = arguments.Last();

        return expected?.Equals(actual) ?? false;
    }
}