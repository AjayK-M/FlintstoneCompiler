namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxUnaryExpression(SyntaxTree tree, SyntaxToken operatorToken, SyntaxExpression operand)
: SyntaxExpression(tree)
{
    public override SyntaxKind Kind => SyntaxKind.UnaryExpression;

    public SyntaxToken OperatorToken { get; } = operatorToken;
    public SyntaxExpression Operand { get; } = operand;
}