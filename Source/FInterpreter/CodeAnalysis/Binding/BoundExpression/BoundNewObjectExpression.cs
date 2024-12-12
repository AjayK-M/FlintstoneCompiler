using System.Collections.Immutable;
using FInterpreter.CodeAnalysis.Symbols;

namespace FInterpreter.CodeAnalysis.Binding;

internal sealed class BoundNewObjectExpression(ClassSymbol @class, ImportVariableSymbol? importVariable,
                                               ImmutableArray<BoundExpression> argumentExpressions) 
: BoundExpression
{
    public override BoundNodeKind Kind => BoundNodeKind.NewObjectExpression;
    public override TypeSymbol Type => Class.Type;

    public ClassSymbol Class { get; } = @class;
    public ImportVariableSymbol? ImportVariable { get; } = importVariable;
    public ImmutableArray<BoundExpression> ArgumentExpressions { get; } = argumentExpressions;
}
