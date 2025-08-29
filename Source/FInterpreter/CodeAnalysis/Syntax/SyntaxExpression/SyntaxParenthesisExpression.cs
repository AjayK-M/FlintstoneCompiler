using FInterpreter.CodeAnalysis.Text;

namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxParenthesisExpression(SourceText text, SyntaxToken openParenthesisToken,
    SyntaxExpression enclosedExpression, SyntaxToken closeParenthesisToken)
: SyntaxExpression(text)
{
    public override SyntaxKind Kind => SyntaxKind.ParenthesisExpression;

    public SyntaxToken OpenParenthesisToken { get; } = openParenthesisToken;
    public SyntaxExpression EnclosedExpression { get; } = enclosedExpression;
    public SyntaxToken CloseParenthesisToken { get; } = closeParenthesisToken;

    protected override IEnumerable<SyntaxNode> GetChildren()
    {
        yield return OpenParenthesisToken;
        yield return EnclosedExpression;
        yield return CloseParenthesisToken;
    }
}