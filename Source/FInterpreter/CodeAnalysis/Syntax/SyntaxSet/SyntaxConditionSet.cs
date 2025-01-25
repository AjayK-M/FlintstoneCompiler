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
}