using System.Collections.Immutable;
using FInterpreter.CodeAnalysis.Text;

namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxIfStatement(SourceText text, ImmutableArray<SyntaxConditionSet> conditionSets,
    ImmutableArray<SyntaxStatement> bodyStatements)
: SyntaxStatement(text)
{
    public override SyntaxKind Kind => SyntaxKind.IfStatement;

    public ImmutableArray<SyntaxConditionSet> ConditionSets { get; } = conditionSets;
    public ImmutableArray<SyntaxStatement> BodyStatements { get; } = bodyStatements;

    protected override IEnumerable<SyntaxNode> GetChildren()
    {
        foreach (var conditionSet in ConditionSets)
            yield return conditionSet;
        foreach (var bodyStatement in BodyStatements)
            yield return bodyStatement;
    }
}