using System.Collections.Immutable;

namespace FInterpreter.CodeAnalysis.Symbols;

class PrintFunctionSymbol : FunctionSymbol, IBuiltInFunction
{
    private static readonly ImmutableArray<ParameterSymbol> _parameters =
    [
        new("text", BuiltInTypes.String)
    ];

    public PrintFunctionSymbol() : base("Print", _parameters, BuiltInTypes.Void) { }

    public dynamic? Invoke(ImmutableArray<object> arguments)
    {
        if (arguments.Length != _parameters.Length)
        {
            var parameterCountError = 
                @$"Function '{Name}' requires [{_parameters.Length}] 
                parameter(s) but was called with [{arguments.Length}] argument(s).";
            throw new Exception(parameterCountError);
        }

        Console.WriteLine(arguments.First());
        Console.WriteLine();

        return null;
    }
}
