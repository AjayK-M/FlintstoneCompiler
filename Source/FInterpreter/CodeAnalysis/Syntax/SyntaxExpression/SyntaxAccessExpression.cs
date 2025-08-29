using System.Collections.Immutable;
using FInterpreter.CodeAnalysis.Text;

namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxAccessExpression(SourceText text, ImmutableArray<SyntaxDotSet> dotSets,
    SyntaxExpression memberExpression)
: SyntaxExpression(text)
{
    public override SyntaxKind Kind => SyntaxKind.AccessExpression;

    public ImmutableArray<SyntaxDotSet> DotSets { get; } = dotSets;
    public SyntaxExpression MemberExpression { get; set; } = memberExpression;

    protected override IEnumerable<SyntaxNode> GetChildren()
    {
        foreach (var dotSet in DotSets)
            yield return dotSet;
        yield return MemberExpression;
    }
}