using FInterpreter.CodeAnalysis.Text;

namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxImportComponent(SourceText text, SyntaxToken importKeyword, SyntaxToken linkedSymbolToken,
    SyntaxToken fromKeyword, SyntaxToken relativePath, SyntaxToken? asKeyword, SyntaxToken? nameToken,
    SyntaxToken endOfLineToken)
: SyntaxComponent(text)
{
    public override SyntaxKind Kind => SyntaxKind.ImportComponent;

    public SyntaxToken ImportKeyword { get; } = importKeyword;
    public SyntaxToken LinkedSymbolToken { get; } = linkedSymbolToken;
    public SyntaxToken FromKeyword { get; } = fromKeyword;
    public SyntaxToken RelativePath { get; } = relativePath;
    public SyntaxToken? AsKeyword { get; } = asKeyword;
    public SyntaxToken? NameToken { get; } = nameToken;
    public SyntaxToken EndOfLineToken { get; } = endOfLineToken;

    protected override IEnumerable<SyntaxNode> GetChildren()
    {
        yield return ImportKeyword;
        yield return LinkedSymbolToken;
        yield return FromKeyword;
        yield return RelativePath;
        if (AsKeyword is not null)
            yield return AsKeyword;
        if (NameToken is not null)
            yield return NameToken;
        yield return EndOfLineToken;
    }
}