namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxContinueStatement(SyntaxTree tree, SyntaxToken continueKeyword, SyntaxToken endOfLineToken)
: SyntaxStatement(tree)
{
    public override SyntaxKind Kind => SyntaxKind.ContinueStatement;

    public SyntaxToken ContinueKeyword { get; } = continueKeyword;
    public SyntaxToken EndOfLineToken { get; } = endOfLineToken;
}