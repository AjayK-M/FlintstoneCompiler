using System.Collections.Immutable;
using FInterpreter.CodeAnalysis.Text;

namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxRootComponent(SourceText text, ImmutableArray<SyntaxComponent> components)
: SyntaxComponent(text)
{
    public override SyntaxKind Kind => SyntaxKind.RootComponent;

    public ImmutableArray<SyntaxComponent> Components { get; } = components;
    public string Path { get; } = text.Path;

    public ImmutableArray<SyntaxPropertyComponent> GetPropertyComponents()
    {
        return Components.Where(x => x is SyntaxPropertyComponent).Cast<SyntaxPropertyComponent>().ToImmutableArray();
    }

    public ImmutableArray<SyntaxFunctionComponent> GetFunctionComponents()
    {
        return Components.Where(x => x is SyntaxFunctionComponent).Cast<SyntaxFunctionComponent>().ToImmutableArray();
    }

    public ImmutableArray<SyntaxClassComponent> GetClassComponents()
    {
        return Components.Where(x => x is SyntaxClassComponent).Cast<SyntaxClassComponent>().ToImmutableArray();
    }
    
    public ImmutableArray<SyntaxImportComponent> GetImportComponents()
    {
        return Components.Where(x => x is SyntaxImportComponent).Cast<SyntaxImportComponent>().ToImmutableArray();
    }
}