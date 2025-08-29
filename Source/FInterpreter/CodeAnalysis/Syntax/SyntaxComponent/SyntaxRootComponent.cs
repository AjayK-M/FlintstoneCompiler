using System.Collections.Immutable;
using FInterpreter.CodeAnalysis.Text;

namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxRootComponent(SourceText text, ImmutableArray<SyntaxComponent> components)
: SyntaxComponent(text)
{
    public override SyntaxKind Kind => SyntaxKind.RootComponent;

    public ImmutableArray<SyntaxComponent> Components { get; } = components;

    public ImmutableArray<SyntaxPropertyComponent> GetPropertyComponents()
    {
        return [.. Components.OfType<SyntaxPropertyComponent>()];
    }

    public ImmutableArray<SyntaxFunctionComponent> GetFunctionComponents()
    {
        return [.. Components.OfType<SyntaxFunctionComponent>()];
    }

    public ImmutableArray<SyntaxClassComponent> GetClassComponents()
    {
        return [.. Components.OfType<SyntaxClassComponent>()];
    }

    public ImmutableArray<SyntaxImportComponent> GetImportComponents()
    {
        return [.. Components.OfType<SyntaxImportComponent>()];
    }

    protected override IEnumerable<SyntaxNode> GetChildren()
    {
        foreach (var component in Components)
            yield return component;
    }
}