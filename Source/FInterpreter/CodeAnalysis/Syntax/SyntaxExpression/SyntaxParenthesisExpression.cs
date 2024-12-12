namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxParenthesisExpression(SyntaxTree tree, SyntaxToken openParenthesisToken,
    SyntaxExpression enclosedExpression, SyntaxToken closeParenthesisToken) 
: SyntaxExpression(tree)
{
    public override SyntaxKind Kind => SyntaxKind.ParenthesisExpression;

    public SyntaxToken OpenParenthesisToken { get; } = openParenthesisToken;
    public SyntaxExpression EnclosedExpression { get; } = enclosedExpression;
    public SyntaxToken CloseParenthesisToken { get; } = closeParenthesisToken;
}