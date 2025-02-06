using System.Collections.Immutable;

namespace FInterpreter.CodeAnalysis.Symbols;

internal class PrintFunction : FunctionSymbol, IBuiltInFunction
{
    private static readonly ImmutableArray<ParameterVariableSymbol> _parameters =
    [
        new("object", BuiltInTypes.Any)
    ];

    public PrintFunction() : base("Print", exported: true, _parameters, BuiltInTypes.Void) { }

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