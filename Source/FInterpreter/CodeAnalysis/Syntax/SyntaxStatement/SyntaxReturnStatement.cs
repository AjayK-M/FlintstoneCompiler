namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxReturnStatement(SyntaxTree tree, SyntaxToken returnKeyword, SyntaxExpression? expression,
    SyntaxToken endOfLineToken) 
: SyntaxStatement(tree)
{
    public override SyntaxKind Kind => SyntaxKind.ReturnStatement;

    public SyntaxToken ReturnKeyword { get; } = returnKeyword;
    public SyntaxExpression? Expression { get; } = expression;
    public SyntaxToken EndOfLineToken { get; } = endOfLineToken;
}