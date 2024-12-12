namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxDotSet(SyntaxTree tree, SyntaxToken? periodToken,
    SyntaxVariableExpression variableExpression)
: SyntaxSet(tree)
{
    public override SyntaxKind Kind => SyntaxKind.DotSet;

    public SyntaxToken? PeriodToken { get; } = periodToken;
    public SyntaxVariableExpression VariableExpression { get; } = variableExpression;
}