namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxImportComponent(SyntaxTree tree, SyntaxToken importKeyword, SyntaxToken linkedSymbolToken,
    SyntaxToken fromKeyword, SyntaxToken relativePath, SyntaxToken? asKeyword, SyntaxToken? nameToken,
    SyntaxToken endOfLineToken) 
: SyntaxComponent(tree)
{
    public override SyntaxKind Kind => SyntaxKind.ImportComponent;

    public SyntaxToken ImportKeyword { get; } = importKeyword;
    public SyntaxToken LinkedSymbolToken { get; } = linkedSymbolToken;
    public SyntaxToken FromKeyword { get; } = fromKeyword;
    public SyntaxToken RelativePath { get; } = relativePath;
    public SyntaxToken? AsKeyword { get; } = asKeyword;
    public SyntaxToken? NameToken { get; } = nameToken;
    public SyntaxToken EndOfLineToken { get; } = endOfLineToken;
}