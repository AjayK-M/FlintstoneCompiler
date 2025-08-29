using System.Collections.Immutable;
using FInterpreter.CodeAnalysis.Text;

namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxNewObjectExpression(SourceText text, SyntaxToken newKeyword, SyntaxToken identifierToken,
    SyntaxToken openParenthesisToken, ImmutableArray<SyntaxArgumentSet> argumentSets, SyntaxToken closeParenthesisToken)
: SyntaxExpression(text)
{
    public override SyntaxKind Kind => SyntaxKind.NewObjectExpression;

    public SyntaxToken NewKeyword { get; } = newKeyword;
    public SyntaxToken IdentifierToken { get; } = identifierToken;
    public SyntaxToken OpenParenthesisToken { get; } = openParenthesisToken;
    public ImmutableArray<SyntaxArgumentSet> ArgumentSets { get; } = argumentSets;
    public SyntaxToken CloseParenthesisToken { get; } = closeParenthesisToken;

    protected override IEnumerable<SyntaxNode> GetChildren()
    {
        yield return NewKeyword;
        yield return IdentifierToken;
        yield return OpenParenthesisToken;
        foreach (var argumentSet in ArgumentSets)
            yield return argumentSet;
        yield return CloseParenthesisToken;
    }
}