using System.Collections.Immutable;

namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxCallExpression(SyntaxTree tree, SyntaxExpression functionExpression,
    SyntaxToken openParenthesisToken, ImmutableArray<SyntaxArgumentSet> argumentSets, SyntaxToken closeParenthesisToken) 
: SyntaxExpression(tree)
{
    public override SyntaxKind Kind => SyntaxKind.CallExpression;

    public SyntaxExpression FunctionExpression { get; } = functionExpression;
    public SyntaxToken OpenParenthesisToken { get; } = openParenthesisToken;
    public ImmutableArray<SyntaxArgumentSet> ArgumentSets { get; } = argumentSets;
    public SyntaxToken CloseParenthesisToken { get; } = closeParenthesisToken;
}