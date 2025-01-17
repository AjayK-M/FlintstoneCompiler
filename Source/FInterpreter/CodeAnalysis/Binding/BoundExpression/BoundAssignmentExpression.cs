using FInterpreter.CodeAnalysis.Symbols;

namespace FInterpreter.CodeAnalysis.Binding;

internal sealed class BoundAssignmentExpression(
    BoundVariableExpression variableExpression, BoundExpression sourceExpression) 
: BoundExpression
{
    public override TypeSymbol Type => SourceExpression.Type;
    public override BoundNodeKind Kind => BoundNodeKind.AssignmentExpression;

    public BoundVariableExpression VariableExpression { get; } = variableExpression;
    public BoundExpression SourceExpression { get; } = sourceExpression;
}