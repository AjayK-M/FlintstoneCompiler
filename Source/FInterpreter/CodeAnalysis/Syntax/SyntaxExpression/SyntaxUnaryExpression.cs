using FInterpreter.CodeAnalysis.Text;

namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxUnaryExpression(SourceText text, SyntaxToken operatorToken, SyntaxExpression operand)
: SyntaxExpression(text)
{
    public override SyntaxKind Kind => SyntaxKind.UnaryExpression;

    public SyntaxToken OperatorToken { get; } = operatorToken;
    public SyntaxExpression Operand { get; } = operand;

    protected override IEnumerable<SyntaxNode> GetChildren()
    {
        yield return OperatorToken;
        yield return Operand;
    }
}