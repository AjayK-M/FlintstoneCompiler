using FInterpreter.CodeAnalysis.Text;

namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxLiteralExpression(SourceText text, SyntaxToken literalToken, object value)
: SyntaxExpression(text)
{
    public override SyntaxKind Kind => SyntaxKind.LiteralExpression;

    public SyntaxToken LiteralToken { get; } = literalToken;
    public object Value { get; } = value;

    protected override IEnumerable<SyntaxNode> GetChildren()
    {
        yield return LiteralToken;
    }
}