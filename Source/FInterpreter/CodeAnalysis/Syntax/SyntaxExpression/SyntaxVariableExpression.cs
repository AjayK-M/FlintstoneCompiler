using System.Collections.Immutable;
using FInterpreter.CodeAnalysis.Text;

namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxVariableExpression(SourceText text, SyntaxToken identifierToken,
    ImmutableArray<SyntaxIndexSet> indexSets)
: SyntaxExpression(text)
{
    public override SyntaxKind Kind => SyntaxKind.VariableExpression;

    public SyntaxToken IdentifierToken { get; } = identifierToken;
    public ImmutableArray<SyntaxIndexSet> IndexSets { get; } = indexSets;

    protected override IEnumerable<SyntaxNode> GetChildren()
    {
        yield return IdentifierToken;
        foreach (var indexSet in IndexSets)
            yield return indexSet;
    }
}