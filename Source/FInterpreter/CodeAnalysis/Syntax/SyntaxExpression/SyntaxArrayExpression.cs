using System.Collections.Immutable;
using FInterpreter.CodeAnalysis.Text;

namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxArrayExpression(SourceText text, SyntaxToken openSquareBracketToken,
    ImmutableArray<SyntaxArraySet> arraySets, SyntaxToken closeSquareBracketToken) 
: SyntaxExpression(text)
{
    public override SyntaxKind Kind => SyntaxKind.ArrayExpression;

    public SyntaxToken OpenSquareBracketToken { get; } = openSquareBracketToken;
    public ImmutableArray<SyntaxArraySet> ArraySets { get; } = arraySets;
    public SyntaxToken CloseSquareBracketToken { get; } = closeSquareBracketToken;
}