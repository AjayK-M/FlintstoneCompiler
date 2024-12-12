namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxBreakStatement(SyntaxTree tree, SyntaxToken breakKeyword, SyntaxToken endOfLineToken) 
: SyntaxStatement(tree)
{
    public override SyntaxKind Kind => SyntaxKind.BreakStatement;

    public SyntaxToken BreakKeyword { get; } = breakKeyword;
    public SyntaxToken EndOfLineToken { get; } = endOfLineToken;
}