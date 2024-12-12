namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxAssignmentExpression(SyntaxTree tree, SyntaxExpression variableExpression,
    SyntaxToken equalsToken, SyntaxExpression sourceExpression)
: SyntaxExpression(tree)
{
    public override SyntaxKind Kind => SyntaxKind.AssignmentExpression;

    public SyntaxExpression VariableExpression { get; } = variableExpression;
    public SyntaxToken EqualsToken { get; } = equalsToken;
    public SyntaxExpression SourceExpression { get; } = sourceExpression;
}