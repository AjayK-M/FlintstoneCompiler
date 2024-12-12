using System.Collections.Immutable;

namespace FInterpreter.CodeAnalysis.Symbols;

class InputFunctionSymbol : FunctionSymbol, IBuiltInFunction
{
    private static readonly ImmutableArray<ParameterSymbol> _parameters = [];

    public InputFunctionSymbol() : base("Input", _parameters, BuiltInTypes.String) { }

    public dynamic? Invoke(ImmutableArray<object> arguments)
    {
        var parameterCountError =
                @$"Function '{Name}' requires [{_parameters.Length}] 
                parameter(s) but was called with [{arguments.Length}] argument(s).";

        var noConsoleError = "Could not access a console to read input from.";

        return arguments.Length == _parameters.Length
            ? (dynamic)(Console.ReadLine() ?? throw new Exception(noConsoleError))
            : throw new Exception(parameterCountError);
    }
}