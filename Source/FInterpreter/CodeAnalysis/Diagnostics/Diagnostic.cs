using FInterpreter.CodeAnalysis.Text;

namespace FInterpreter.CodeAnalysis.Diagnostics;

public sealed class Diagnostic(TextLocation location, string message)
{
    public TextLocation Location { get; } = location;
    public string Message { get; } = message;

    public override string ToString()
    {
        return Message;
    }
}