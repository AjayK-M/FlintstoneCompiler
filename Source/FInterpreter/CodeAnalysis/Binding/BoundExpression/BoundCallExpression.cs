using System.Collections.Immutable;
using FInterpreter.CodeAnalysis.Symbols;

namespace FInterpreter.CodeAnalysis.Binding;

internal sealed class BoundCallExpression(FunctionSymbol function, ImportVariableSymbol? importVariable,
                                          ImmutableArray<BoundExpression> argumentExpressions) 
: BoundExpression
{
    public override BoundNodeKind Kind => BoundNodeKind.CallExpression;
    public override TypeSymbol Type => Function.Type;

    public FunctionSymbol Function { get; } = function;
    public ImportVariableSymbol? ImportVariable { get; } = importVariable;
    public ImmutableArray<BoundExpression> ArgumentExpressions { get; } = argumentExpressions;
}
