using System.Collections.Immutable;

namespace FInterpreter.CodeAnalysis.Symbols;

class RandomFunctionSymbol : FunctionSymbol, IBuiltInFunction
{
    private static readonly ImmutableArray<ParameterSymbol> _parameters =
    [
        new ParameterSymbol("max", BuiltInTypes.Int)
    ];

    private readonly Random _random = new();

    public RandomFunctionSymbol() : base("Random", _parameters, BuiltInTypes.Int) { }

    public dynamic? Invoke(ImmutableArray<object> arguments)
    {
        var parameterCountError = 
            @$"Function '{Name}' requires [{_parameters.Length}] 
            parameter(s) but was called with [{arguments.Length}] argument(s).";

        var parameterTypeError = 
            $"Parameter 'max' expects an argument of type <{BuiltInTypes.Int}>." ;

        return arguments.Length != _parameters.Length
            ? throw new Exception(parameterCountError)
            : arguments.First() is not int max 
            ? throw new Exception(parameterTypeError) 
            : (dynamic)_random.Next(max);
    }
}