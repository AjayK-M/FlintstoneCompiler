using FInterpreter.CodeAnalysis.Diagnostics;
using FInterpreter.CodeAnalysis.Files;

namespace FInterpreter.CodeAnalysis.Binding;

/// <summary>
/// Represents a bound program produced by the binder for a single file.
/// Contains the binding scope, the bound root component and any diagnostics
/// produced during binding. May reference a parent bound program for scripts.
/// </summary>
internal sealed class BoundProgram
{
    /// <summary>
    /// Initializes a new instance of the <see cref="BoundProgram"/> class.
    /// </summary>
    /// <param name="parent">Optional parent program when binding a script that references a root script.</param>
    /// <param name="boundScope">The bound scope produced for the file.</param>
    /// <param name="root">The bound root component for the file.</param>
    /// <param name="diagnostics">Diagnostics produced during binding.</param>
    private BoundProgram(
      BoundProgram? parent, BoundScope boundScope, BoundRootComponent root, DiagnosticBag diagnostics)
    {
        Parent = parent;
        BoundScope = boundScope;
        Root = root;
        Diagnostics = diagnostics;
    }

    /// <summary>
    /// Gets the parent bound program when this file is a script that depends on another root script;
    /// otherwise <c>null</c>.
    /// </summary>
    public BoundProgram? Parent { get; }

    /// <summary>
    /// Gets the scope that was used for binding this file.
    /// </summary>
    public BoundScope BoundScope { get; }

    /// <summary>
    /// Gets the bound root component produced for this file.
    /// </summary>
    public BoundRootComponent Root { get; }

    /// <summary>
    /// Gets the diagnostic bag containing diagnostics produced while binding this file.
    /// </summary>
    public DiagnosticBag Diagnostics { get; }

    /// <summary>
    /// Binds the file at the specified <paramref name="path"/> using the provided <paramref name="fileManager"/>.
    /// </summary>
    /// <param name="fileManager">The file manager that provides parse trees, scope information and diagnostics.</param>
    /// <param name="path">The path of the file to bind.</param>
    /// <returns>A <see cref="BoundProgram"/> representing the result of binding the file.</returns>
    public static BoundProgram Bind(FileManager fileManager, string path)
    {
        ArgumentNullException.ThrowIfNull(fileManager);
        if (string.IsNullOrWhiteSpace(path))
            throw new ArgumentException("Path cannot be null or whitespace.", nameof(path));

        var parent = fileManager.IsScript && path == fileManager.RootPath
            ? fileManager.GetParentProgram() : null;

        var boundScope = BoundScope.Create(fileManager, path);

        if (fileManager.GetDiagnostics().Count != 0)
            return new BoundProgram(parent, boundScope, new([]), []);

        var tree = fileManager.GetTree(path);
        var binder = new Binder(boundScope, new BinderData(fileManager, path));
        var root = binder.Bind(tree.Root);

        return new BoundProgram(parent, boundScope, root, binder.Diagnostics);
    }
}