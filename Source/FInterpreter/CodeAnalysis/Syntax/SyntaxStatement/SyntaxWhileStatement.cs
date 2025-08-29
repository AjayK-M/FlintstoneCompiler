using FInterpreter.CodeAnalysis.Text;

namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxWhileStatement(SourceText text, SyntaxToken whileKeyword, SyntaxToken openParenthesisToken,
    SyntaxExpression conditionExpression, SyntaxToken closeParenthesisToken, SyntaxStatement bodyStatement)
: SyntaxStatement(text)
{
    public override SyntaxKind Kind => SyntaxKind.WhileStatement;

    public SyntaxToken WhileKeyword { get; } = whileKeyword;
    public SyntaxToken OpenParenthesisToken { get; } = openParenthesisToken;
    public SyntaxExpression ConditionExpression { get; } = conditionExpression;
    public SyntaxToken CloseParenthesisToken { get; } = closeParenthesisToken;
    public SyntaxStatement BodyStatement { get; } = bodyStatement;

    protected override IEnumerable<SyntaxNode> GetChildren()
    {
        yield return WhileKeyword;
        yield return OpenParenthesisToken;
        yield return ConditionExpression;
        yield return CloseParenthesisToken;
        yield return BodyStatement;
    }
}