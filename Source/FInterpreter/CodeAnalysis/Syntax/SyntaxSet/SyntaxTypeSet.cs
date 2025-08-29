using System.Collections.Immutable;
using FInterpreter.CodeAnalysis.Text;

namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxTypeSet(SourceText text, SyntaxToken identifierToken,
    ImmutableArray<SyntaxToken> openSquareBracketTokens, ImmutableArray<SyntaxToken> closeSquareBracketTokens)
: SyntaxSet(text)
{
    public override SyntaxKind Kind => SyntaxKind.TypeSet;

    public SyntaxToken IdentifierToken { get; } = identifierToken;
    public ImmutableArray<SyntaxToken> OpenSquareBracketTokens { get; } = openSquareBracketTokens;
    public ImmutableArray<SyntaxToken> CloseSquareBracketTokens { get; } = closeSquareBracketTokens;

    protected override IEnumerable<SyntaxNode> GetChildren()
    {
        yield return IdentifierToken;
        foreach (var openSquareBracketToken in OpenSquareBracketTokens)
            yield return openSquareBracketToken;
        foreach (var closeSquareBracketToken in CloseSquareBracketTokens)
            yield return closeSquareBracketToken;
    }
}