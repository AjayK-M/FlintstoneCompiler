using FInterpreter.CodeAnalysis.Text;

namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxPropertyComponent(SourceText text, SyntaxToken exportToken, SyntaxToken identifierToken,
    SyntaxToken? colonToken, SyntaxTypeSet? typeSet, SyntaxToken equalsToken, SyntaxExpression sourceExpression,
    SyntaxToken endOfLineToken)
: SyntaxComponent(text)
{
    public override SyntaxKind Kind => SyntaxKind.PropertyComponent;

    public SyntaxToken ExportToken { get; } = exportToken;
    public SyntaxToken IdentifierToken { get; } = identifierToken;
    public SyntaxToken? ColonToken { get; } = colonToken;
    public SyntaxTypeSet? TypeSet { get; } = typeSet;
    public SyntaxToken EqualsToken { get; } = equalsToken;
    public SyntaxExpression SourceExpression { get; } = sourceExpression;
    public SyntaxToken EndOfLineToken { get; } = endOfLineToken;

    protected override IEnumerable<SyntaxNode> GetChildren()
    {
        yield return ExportToken;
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