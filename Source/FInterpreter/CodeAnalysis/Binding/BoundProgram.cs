using FInterpreter.CodeAnalysis.Diagnostics;
using FInterpreter.CodeAnalysis.Files;

namespace FInterpreter.CodeAnalysis.Binding;

internal sealed class BoundProgram
{
    private BoundProgram(
        BoundProgram? parent, BoundScope boundScope, BoundRootComponent root, DiagnosticBag diagnostics)
    {
        Parent = parent;
        BoundScope = boundScope;
        Root = root;
        Diagnostics = diagnostics;
    }

    public BoundProgram? Parent { get; }
    public BoundScope BoundScope { get; }
    public BoundRootComponent Root { get; }
    public DiagnosticBag Diagnostics { get; }

    public static BoundProgram Bind(FileManager fileManager, string path)
    {
        var parent = fileManager.IsScript && path == fileManager.RootPath 
            ? fileManager.GetParentProgram() : null;
        var boundScope = BoundScope.Create(fileManager, path);
        
        if (fileManager.GetDiagnostics().Any())
        {
            return new BoundProgram(parent, boundScope, new([]), []);
        }

        var tree = fileManager.GetTree(path);
        var binder = new Binder(boundScope, new BinderData(fileManager, path));
        var root = binder.Bind(tree.Root);

        return new BoundProgram(parent, boundScope, root, binder.Diagnostics);
    }
}