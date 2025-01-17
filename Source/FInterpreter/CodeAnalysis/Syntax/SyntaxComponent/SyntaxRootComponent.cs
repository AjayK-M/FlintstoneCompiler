using System.Collections.Immutable;

namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxRootComponent(SyntaxTree tree, ImmutableArray<SyntaxComponent> components, string path)
: SyntaxComponent(tree)
{
    public override SyntaxKind Kind => SyntaxKind.RootComponent;

    public ImmutableArray<SyntaxComponent> Components { get; } = components;
    public string Path { get; } = path;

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