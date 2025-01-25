using FInterpreter.CodeAnalysis.Text;

namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxReturnStatement(SourceText text, SyntaxToken returnKeyword, SyntaxExpression? expression,
    SyntaxToken endOfLineToken) 
: SyntaxStatement(text)
{
    public override SyntaxKind Kind => SyntaxKind.ReturnStatement;

    public SyntaxToken ReturnKeyword { get; } = returnKeyword;
    public SyntaxExpression? Expression { get; } = expression;
    public SyntaxToken EndOfLineToken { get; } = endOfLineToken;
}