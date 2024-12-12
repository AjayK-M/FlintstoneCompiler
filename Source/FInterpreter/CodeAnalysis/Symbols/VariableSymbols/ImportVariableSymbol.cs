namespace FInterpreter.CodeAnalysis.Symbols;

internal sealed class ImportVariableSymbol(string? name, string linkedSymbolName, string relativePath, string path)
: VariableSymbol(name ?? linkedSymbolName, isReadOnly: true, type: BuiltInTypes.Object)
{
    public override SymbolKind Kind => SymbolKind.ImportVariable;

    public string LinkedSymbolName { get; } = linkedSymbolName;
    public string RelativePath { get; } = relativePath;
    public string Path { get; } = path;
}