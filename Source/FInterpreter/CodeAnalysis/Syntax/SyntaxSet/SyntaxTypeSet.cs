using System.Collections.Immutable;

namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxTypeSet(SyntaxTree tree, SyntaxToken identifierToken,
    ImmutableArray<SyntaxToken> openSquareBracketTokens, ImmutableArray<SyntaxToken> closeSquareBracketTokens)
: SyntaxSet(tree)
{
    public override SyntaxKind Kind => SyntaxKind.TypeSet;

    public SyntaxToken IdentifierToken { get; } = identifierToken;
    public ImmutableArray<SyntaxToken> OpenSquareBracketTokens { get; } = openSquareBracketTokens;
    public ImmutableArray<SyntaxToken> CloseSquareBracketTokens { get; } = closeSquareBracketTokens;
}