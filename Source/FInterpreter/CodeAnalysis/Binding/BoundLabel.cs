namespace FInterpreter.CodeAnalysis.Binding;

internal sealed class BoundLabel(string name)
{
    public string Name { get; } = name;

    public override string ToString()
    {
        return Name;
    }
}