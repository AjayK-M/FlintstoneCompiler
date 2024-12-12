namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxBinaryExpression(SyntaxTree tree, SyntaxExpression leftOperand, SyntaxToken operatorToken,
    SyntaxExpression rightOperand) 
: SyntaxExpression(tree)
{
    public override SyntaxKind Kind => SyntaxKind.BinaryExpression;

    public SyntaxExpression LeftOperand { get; } = leftOperand;
    public SyntaxToken OperatorToken { get; } = operatorToken;
    public SyntaxExpression RightOperand { get; } = rightOperand;
}