using System.Collections.Immutable;

namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxVariableExpression(SyntaxTree tree, SyntaxToken identifierToken,
    ImmutableArray<SyntaxIndexSet> indexSets)
: SyntaxExpression(tree)
{
    public override SyntaxKind Kind => SyntaxKind.VariableExpression;

    public SyntaxToken IdentifierToken { get; } = identifierToken;
    public ImmutableArray<SyntaxIndexSet> IndexSets { get; } = indexSets;
}