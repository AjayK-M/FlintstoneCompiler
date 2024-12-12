namespace FInterpreter.CodeAnalysis.Binding;

internal sealed class BoundStatementComponent(BoundStatement statement)
: BoundComponent
{
    public override BoundNodeKind Kind => BoundNodeKind.StatementComponent;

    public BoundStatement Statement { get; } = statement;
}