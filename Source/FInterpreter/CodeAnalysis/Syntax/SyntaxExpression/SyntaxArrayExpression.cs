using System.Collections.Immutable;

namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxArrayExpression(SyntaxTree tree, SyntaxToken openSquareBracketToken,
    ImmutableArray<SyntaxArraySet> arraySets, SyntaxToken closeSquareBracketToken) 
: SyntaxExpression(tree)
{
    public override SyntaxKind Kind => SyntaxKind.ArrayExpression;

    public SyntaxToken OpenSquareBracketToken { get; } = openSquareBracketToken;
    public ImmutableArray<SyntaxArraySet> ArraySets { get; } = arraySets;
    public SyntaxToken CloseSquareBracketToken { get; } = closeSquareBracketToken;
}