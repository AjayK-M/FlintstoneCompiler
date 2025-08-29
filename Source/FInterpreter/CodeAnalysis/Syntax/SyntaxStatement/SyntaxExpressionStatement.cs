using FInterpreter.CodeAnalysis.Text;

namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxExpressionStatement(SourceText text, SyntaxExpression expression, SyntaxToken endOfLineToken)
: SyntaxStatement(text)
{
    public override SyntaxKind Kind => SyntaxKind.ExpressionStatement;

    public SyntaxExpression Expression { get; } = expression;
    public SyntaxToken EndOfLineToken { get; } = endOfLineToken;

    protected override IEnumerable<SyntaxNode> GetChildren()
    {
        yield return Expression;
        yield return EndOfLineToken;
    }
}