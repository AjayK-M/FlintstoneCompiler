using FInterpreter.CodeAnalysis.Text;

namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxConditionSet(SourceText text, SyntaxToken keywordToken, SyntaxToken? openParenthesisToken,
    SyntaxExpression? conditionExpression, SyntaxToken? closeParenthesisToken)
: SyntaxSet(text)
{
    public override SyntaxKind Kind => SyntaxKind.ConditionSet;

    public SyntaxToken KeywordToken { get; } = keywordToken;
    public SyntaxToken? OpenParenthesisToken { get; } = openParenthesisToken;
    public SyntaxExpression? ConditionExpression { get; } = conditionExpression;
    public SyntaxToken? CloseParenthesisToken { get; } = closeParenthesisToken;

    protected override IEnumerable<SyntaxNode> GetChildren()
    {
        yield return KeywordToken;
        if (OpenParenthesisToken is not null)
            yield return OpenParenthesisToken;
        if (ConditionExpression is not null)
            yield return ConditionExpression;
        if (CloseParenthesisToken is not null)
            yield return CloseParenthesisToken;
    }
}