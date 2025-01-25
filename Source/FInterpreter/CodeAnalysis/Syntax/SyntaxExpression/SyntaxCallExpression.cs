using System.Collections.Immutable;
using FInterpreter.CodeAnalysis.Text;

namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxCallExpression(SourceText text, SyntaxExpression functionExpression,
    SyntaxToken openParenthesisToken, ImmutableArray<SyntaxArgumentSet> argumentSets, SyntaxToken closeParenthesisToken,
    ImmutableArray<SyntaxIndexSet> indexSets) 
: SyntaxExpression(text)
{
    public override SyntaxKind Kind => SyntaxKind.CallExpression;

    public SyntaxExpression FunctionExpression { get; } = functionExpression;
    public SyntaxToken OpenParenthesisToken { get; } = openParenthesisToken;
    public ImmutableArray<SyntaxArgumentSet> ArgumentSets { get; } = argumentSets;
    public SyntaxToken CloseParenthesisToken { get; } = closeParenthesisToken;
    public ImmutableArray<SyntaxIndexSet> IndexSets { get; } = indexSets;
}