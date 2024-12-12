using FInterpreter.CodeAnalysis.Text;

namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxToken(SyntaxTree tree, SyntaxKind kind, int position, string text, object? value,
    bool isMissing = false) 
: SyntaxNode (tree)
{
    public override SyntaxKind Kind { get; } = kind;
    public override TextSpan Span => new(Position, Text.Length);

    public int Position { get; } = position;
    public string Text { get; } = text;
    public object? Value { get; } = value;
    public bool IsMissing { get; } = isMissing;
}