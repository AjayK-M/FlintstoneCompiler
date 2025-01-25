using FInterpreter.CodeAnalysis.Text;

namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxStatementComponent(SourceText text, SyntaxStatement statement)
: SyntaxComponent(text)
{
    public override SyntaxKind Kind => SyntaxKind.StatementComponent;

    public SyntaxStatement Statement { get; } = statement;
}