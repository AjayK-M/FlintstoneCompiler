using FInterpreter.CodeAnalysis.Symbols;

namespace FInterpreter.CodeAnalysis.Binding;

internal sealed class BoundErrorExpression : BoundExpression
{
    public override TypeSymbol Type => BuiltInTypes.Error;
    public override BoundNodeKind Kind => BoundNodeKind.ErrorExpression;
}
