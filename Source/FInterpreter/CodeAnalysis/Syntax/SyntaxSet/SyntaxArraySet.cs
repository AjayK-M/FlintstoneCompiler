using FInterpreter.CodeAnalysis.Text;

namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxArraySet(SourceText text, SyntaxExpression elementExpression, SyntaxToken? commaToken) 
: SyntaxSet(text)
{
    public override SyntaxKind Kind => SyntaxKind.ArraySet;
    
    public SyntaxExpression ElementExpression { get; } = elementExpression;
    public SyntaxToken? CommaToken { get; } = commaToken;
}