using FInterpreter.CodeAnalysis.Text;

namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxIndexSet(SourceText text, SyntaxToken openSquareBracketToken,
    SyntaxExpression indexExpression, SyntaxToken closeSquareBracketToken)
: SyntaxSet(text)
{
    public override SyntaxKind Kind => SyntaxKind.IndexSet;

    public SyntaxToken OpenSquareBracketToken { get; } = openSquareBracketToken;
    public SyntaxExpression IndexExpression { get; } = indexExpression;
    public SyntaxToken CloseSquareBracketToken { get; } = closeSquareBracketToken;

    protected override IEnumerable<SyntaxNode> GetChildren()
    {
        yield return OpenSquareBracketToken;
        yield return IndexExpression;
        yield return CloseSquareBracketToken;
    }
}