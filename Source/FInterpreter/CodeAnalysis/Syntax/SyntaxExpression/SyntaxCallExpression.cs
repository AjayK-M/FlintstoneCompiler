using System.Collections.Immutable;
using FInterpreter.CodeAnalysis.Text;

namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxCallExpression(SourceText text, SyntaxToken identifierToken,
    SyntaxToken openParenthesisToken, ImmutableArray<SyntaxArgumentSet> argumentSets, SyntaxToken closeParenthesisToken,
    ImmutableArray<SyntaxIndexSet> indexSets)
: SyntaxExpression(text)
{
    public override SyntaxKind Kind => SyntaxKind.CallExpression;

    public SyntaxToken IdentifierToken { get; } = identifierToken;
    public SyntaxToken OpenParenthesisToken { get; } = openParenthesisToken;
    public ImmutableArray<SyntaxArgumentSet> ArgumentSets { get; } = argumentSets;
    public SyntaxToken CloseParenthesisToken { get; } = closeParenthesisToken;
    public ImmutableArray<SyntaxIndexSet> IndexSets { get; } = indexSets;

    protected override IEnumerable<SyntaxNode> GetChildren()
    {
        yield return IdentifierToken;
        yield return OpenParenthesisToken;
        foreach (var argumentSet in ArgumentSets)
            yield return argumentSet;
        yield return CloseParenthesisToken;
        foreach (var indexSet in IndexSets)
            yield return indexSet;
    }
}