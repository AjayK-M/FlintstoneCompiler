namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxDotSet(SyntaxTree tree, SyntaxExpression expression, SyntaxToken periodToken)
: SyntaxSet(tree)
{
    public override SyntaxKind Kind => SyntaxKind.DotSet;

    public SyntaxExpression Expression { get; } = expression;
    public SyntaxToken PeriodToken { get; } = periodToken;
}