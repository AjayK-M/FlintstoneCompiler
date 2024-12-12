using FInterpreter.CodeAnalysis.Symbols;

namespace FInterpreter.CodeAnalysis.Binding;

internal sealed class BoundVariableStatement(VariableSymbol variable, BoundExpression sourceExpression) 
: BoundStatement
{
    public override BoundNodeKind Kind => BoundNodeKind.VariableStatement;

    public VariableSymbol Variable { get; } = variable;
    public BoundExpression SourceExpression { get; } = sourceExpression;
}
