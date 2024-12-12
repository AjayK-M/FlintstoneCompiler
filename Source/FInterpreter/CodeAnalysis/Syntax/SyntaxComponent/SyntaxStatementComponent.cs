namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxStatementComponent(SyntaxTree tree, SyntaxStatement statement)
: SyntaxComponent(tree)
{
    public override SyntaxKind Kind => SyntaxKind.StatementComponent;

    public SyntaxStatement Statement { get; } = statement;
}

