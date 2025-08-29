using FInterpreter.CodeAnalysis.Text;

namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxVariableStatement(SourceText text, SyntaxToken keyword, SyntaxToken identifierToken,
    SyntaxToken? colonToken, SyntaxTypeSet? typeSet, SyntaxToken equalsToken, SyntaxExpression sourceExpression,
    SyntaxToken endOfLineToken)
: SyntaxStatement(text)
{
    public override SyntaxKind Kind => SyntaxKind.VariableStatement;

    public SyntaxToken Keyword { get; } = keyword;
    public SyntaxToken IdentifierToken { get; } = identifierToken;
    public SyntaxToken? ColonToken { get; } = colonToken;
    public SyntaxTypeSet? TypeSet { get; } = typeSet;
    public SyntaxToken EqualsToken { get; } = equalsToken;
    public SyntaxExpression SourceExpression { get; } = sourceExpression;
    public SyntaxToken EndOfLineToken { get; } = endOfLineToken;

    protected override IEnumerable<SyntaxNode> GetChildren()
    {
        yield return Keyword;
        yield return IdentifierToken;
        if (ColonToken is not null)
            yield return ColonToken;
        if (TypeSet is not null)
            yield return TypeSet;
        yield return EqualsToken;
        yield return SourceExpression;
        yield return EndOfLineToken;
    }
}