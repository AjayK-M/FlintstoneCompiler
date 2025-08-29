using FInterpreter.CodeAnalysis.Text;

namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxDotSet(SourceText text, SyntaxExpression expression, SyntaxToken periodToken)
: SyntaxSet(text)
{
    public override SyntaxKind Kind => SyntaxKind.DotSet;

    public SyntaxExpression Expression { get; } = expression;
    public SyntaxToken PeriodToken { get; } = periodToken;

    protected override IEnumerable<SyntaxNode> GetChildren()
    {
        yield return Expression;
        yield return PeriodToken;
    }
}