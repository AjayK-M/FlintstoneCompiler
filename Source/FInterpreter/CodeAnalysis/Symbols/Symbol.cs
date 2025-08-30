namespace FInterpreter.CodeAnalysis.Symbols;

/// <summary>
/// Represents a base symbol in the Flintstone compiler.
/// </summary>
public abstract class Symbol
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Symbol"/> class with the specified name.
    /// </summary>
    /// <param name="name">The name of the symbol.</param>
    private protected Symbol(string name)
    {
        Name = name;
    }

    /// <summary>
    /// Gets the kind of the symbol.
    /// </summary>
    public abstract SymbolKind Kind { get; }

    /// <summary>
    /// Gets the name of the symbol.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Writes the symbol to the specified <see cref="TextWriter"/>.
    /// </summary>
    /// <param name="textWriter">The text writer to write to.</param>
    public void WriteTo(TextWriter textWriter)
    {
        SymbolWriter.WriteTo(this, textWriter);
    }
    
    /// <summary>
    /// Returns a string representation of the symbol.
    /// </summary>
    /// <returns>A string that represents the symbol.</returns>
    public override string ToString()
    {
        using var textWriter = new StringWriter();
        WriteTo(textWriter);
        return textWriter.ToString() ?? Name;
    }
}