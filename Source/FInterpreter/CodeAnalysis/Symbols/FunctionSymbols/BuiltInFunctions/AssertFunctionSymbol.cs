using System.Collections.Immutable;

namespace FInterpreter.CodeAnalysis.Symbols;

class AssertFunctionSymbol : FunctionSymbol, IBuiltInFunction
{
    private static readonly ImmutableArray<ParameterSymbol> _parameters =
    [
        new ParameterSymbol("expected", BuiltInTypes.Object),
        new ParameterSymbol("actual", BuiltInTypes.Object)
    ];

    public AssertFunctionSymbol() : base("Assert", _parameters, BuiltInTypes.Void) { }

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