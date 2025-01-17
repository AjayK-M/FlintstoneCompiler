namespace FInterpreter.CodeAnalysis.Binding;

internal abstract class BoundLoopBaseStatement(BoundLabel continueLabel, BoundLabel breakLabel,
    BoundStatement bodyStatement) 
: BoundStatement
{
    public override BoundNodeKind Kind => BoundNodeKind.LoopStatement;

    public BoundLabel ContinueLabel { get; } = continueLabel;
    public BoundLabel BreakLabel { get; } = breakLabel;
    public BoundStatement BodyStatement { get; } = bodyStatement;
}