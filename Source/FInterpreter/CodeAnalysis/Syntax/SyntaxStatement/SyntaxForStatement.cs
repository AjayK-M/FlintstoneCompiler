using FInterpreter.CodeAnalysis.Text;

namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxForStatement(SourceText text, SyntaxToken forKeyword, SyntaxToken identifierToken,
    SyntaxToken equalsToken, SyntaxExpression startExpression, SyntaxToken toKeyword, SyntaxExpression endExpression,
    SyntaxStatement bodyStatement)
: SyntaxStatement(text)
{
    public override SyntaxKind Kind => SyntaxKind.ForStatement;

    public SyntaxToken ForKeyword { get; } = forKeyword;
    public SyntaxToken IdentifierToken { get; } = identifierToken;
    public SyntaxToken EqualsToken { get; } = equalsToken;
    public SyntaxExpression StartExpression { get; } = startExpression;
    public SyntaxToken ToKeyword { get; } = toKeyword;
    public SyntaxExpression EndExpression { get; } = endExpression;
    public SyntaxStatement BodyStatement { get; } = bodyStatement;

    protected override IEnumerable<SyntaxNode> GetChildren()
    {
        yield return ForKeyword;
        yield return IdentifierToken;
        yield return EqualsToken;
        yield return StartExpression;
        yield return ToKeyword;
        yield return EndExpression;
        yield return BodyStatement;
    }
}