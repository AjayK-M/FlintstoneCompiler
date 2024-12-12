using System.Collections.Immutable;

namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxIfStatement(SyntaxTree tree, ImmutableArray<SyntaxConditionSet> conditionSets,
    ImmutableArray<SyntaxStatement> bodyStatements)
: SyntaxStatement(tree)
{
    public override SyntaxKind Kind => SyntaxKind.IfStatement;

    public ImmutableArray<SyntaxConditionSet> ConditionSets { get; } = conditionSets;
    public ImmutableArray<SyntaxStatement> BodyStatements { get; } = bodyStatements;
}