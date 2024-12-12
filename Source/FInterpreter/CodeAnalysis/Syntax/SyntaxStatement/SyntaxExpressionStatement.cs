namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxExpressionStatement(SyntaxTree tree, SyntaxExpression expression, SyntaxToken endOfLineToken) 
: SyntaxStatement(tree)
{
    public override SyntaxKind Kind => SyntaxKind.ExpressionStatement;

    public SyntaxExpression Expression { get; } = expression;
    public SyntaxToken EndOfLineToken { get; } = endOfLineToken;
}