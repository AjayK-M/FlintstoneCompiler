namespace FInterpreter.CodeAnalysis.Symbols;

public abstract class Symbol
{
    private protected Symbol(string name)
    {
        Name = name;
    }

    public abstract SymbolKind Kind { get; }
    public string Name { get; }

    public void WriteTo(TextWriter textWriter)
    {
        SymbolWriter.WriteTo(this, textWriter);
    }
    
    public override string ToString()
    {
        using var textWriter = new StringWriter();
        WriteTo(textWriter);
        return textWriter.ToString() ?? Name;
    }
}
