using System.Collections.Immutable;

namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxAccessExpression(SyntaxTree tree, ImmutableArray<SyntaxDotSet> dotSets,
    SyntaxExpression memberExpression)
: SyntaxExpression(tree)
{
    public override SyntaxKind Kind => SyntaxKind.AccessExpression;

    public ImmutableArray<SyntaxDotSet> DotSets { get; } = dotSets;
    public SyntaxExpression MemberExpression { get; set; } = memberExpression;
}