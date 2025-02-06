namespace FInterpreter.CodeAnalysis.Symbols;

internal sealed class ImportSymbol(string? name, string linkedSymbolName, string relativePath, string path)
: Symbol(name ?? linkedSymbolName)
{
    public override SymbolKind Kind => SymbolKind.Import;

    public string LinkedSymbolName { get; } = linkedSymbolName;
    public string RelativePath { get; } = relativePath;
    public string Path { get; } = path;
}