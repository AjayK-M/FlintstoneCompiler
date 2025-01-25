using System.Collections.Immutable;
using FInterpreter.CodeAnalysis.Text;

namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxNewObjectExpression(SourceText text, SyntaxToken newKeyword,
    SyntaxExpression classExpression, SyntaxToken openParenthesisToken, ImmutableArray<SyntaxArgumentSet> argumentSets,
    SyntaxToken closeParenthesisToken)
: SyntaxExpression(text)
{
    public override SyntaxKind Kind => SyntaxKind.NewObjectExpression;

    public SyntaxToken NewKeyword { get; } = newKeyword;
    public SyntaxExpression ClassExpression { get; } = classExpression;
    public SyntaxToken OpenParenthesisToken { get; } = openParenthesisToken;
    public ImmutableArray<SyntaxArgumentSet> ArgumentSets { get; } = argumentSets;
    public SyntaxToken CloseParenthesisToken { get; } = closeParenthesisToken;
}