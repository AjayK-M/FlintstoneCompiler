using FInterpreter.CodeAnalysis.Text;

namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxAssignmentExpression(SourceText text, SyntaxExpression variableExpression,
    SyntaxToken equalsToken, SyntaxExpression sourceExpression)
: SyntaxExpression(text)
{
    public override SyntaxKind Kind => SyntaxKind.AssignmentExpression;

    public SyntaxExpression VariableExpression { get; } = variableExpression;
    public SyntaxToken EqualsToken { get; } = equalsToken;
    public SyntaxExpression SourceExpression { get; } = sourceExpression;
}