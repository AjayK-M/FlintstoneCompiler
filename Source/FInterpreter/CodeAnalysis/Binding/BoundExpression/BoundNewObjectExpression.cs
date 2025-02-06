using System.Collections.Immutable;
using FInterpreter.CodeAnalysis.Symbols;

namespace FInterpreter.CodeAnalysis.Binding;

internal sealed class BoundNewObjectExpression(ClassSymbol @class, ImportSymbol? import,
    ImmutableArray<BoundExpression> argumentExpressions) 
: BoundExpression
{
    public override BoundNodeKind Kind => BoundNodeKind.NewObjectExpression;
    public override TypeSymbol Type => Class.Type;

    public ClassSymbol Class { get; } = @class;
    public ImportSymbol? Import { get; } = import;
    public ImmutableArray<BoundExpression> ArgumentExpressions { get; } = argumentExpressions;
}