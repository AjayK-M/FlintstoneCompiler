using FInterpreter.CodeAnalysis.Text;

namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxBinaryExpression(SourceText text, SyntaxExpression leftOperand, SyntaxToken operatorToken,
    SyntaxExpression rightOperand) 
: SyntaxExpression(text)
{
    public override SyntaxKind Kind => SyntaxKind.BinaryExpression;

    public SyntaxExpression LeftOperand { get; } = leftOperand;
    public SyntaxToken OperatorToken { get; } = operatorToken;
    public SyntaxExpression RightOperand { get; } = rightOperand;
}