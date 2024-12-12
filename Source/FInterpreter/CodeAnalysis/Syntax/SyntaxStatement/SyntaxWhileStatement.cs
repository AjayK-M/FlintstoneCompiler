namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxWhileStatement(SyntaxTree tree, SyntaxToken whileKeyword, SyntaxToken openParenthesisToken,
    SyntaxExpression conditionExpression, SyntaxToken closeParenthesisToken, SyntaxStatement bodyStatement) 
: SyntaxStatement(tree)
{
    public override SyntaxKind Kind => SyntaxKind.WhileStatement;

    public SyntaxToken WhileKeyword { get; } = whileKeyword;
    public SyntaxToken OpenParenthesisToken { get; } = openParenthesisToken;
    public SyntaxExpression ConditionExpression { get; } = conditionExpression;
    public SyntaxToken CloseParenthesisToken { get; } = closeParenthesisToken;
    public SyntaxStatement BodyStatement { get; } = bodyStatement;
}