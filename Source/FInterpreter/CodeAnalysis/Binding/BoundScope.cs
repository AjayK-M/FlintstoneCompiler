using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using FInterpreter.CodeAnalysis.Files;
using FInterpreter.CodeAnalysis.Scoping;
using FInterpreter.CodeAnalysis.Symbols;

namespace FInterpreter.CodeAnalysis.Binding;

/// <summary>
/// Represents the bound scope for a file during binding.
/// Wraps a <see cref="Scope"/> from the parser, links scopes together for scripts,
/// and provides lookup/management for declared symbols and child bound scopes.
/// Also exposes built-in types and functions available to all scopes.
/// </summary>
internal sealed class BoundScope
{
    /// <summary>
    /// Read-only map of built-in type symbols by name.
    /// </summary>
    public static readonly ReadOnlyDictionary<string, TypeSymbol> BuiltInTypes;

    /// <summary>
    /// Read-only map of built-in function symbols by name.
    /// </summary>
    public static readonly ReadOnlyDictionary<string, FunctionSymbol> BuiltInFunctions;

    static BoundScope()
    {
        var builtInFunctions = new Dictionary<string, FunctionSymbol>();
        foreach (var builtInFunction in Symbols.BuiltInFunctions.GetAll())
            builtInFunctions.Add(builtInFunction.Name, builtInFunction);
        BuiltInFunctions = new ReadOnlyDictionary<string, FunctionSymbol>(builtInFunctions);

        var builtInTypes = new Dictionary<string, TypeSymbol>();
        foreach (var builtInType in Symbols.BuiltInTypes.GetAll())
            builtInTypes.Add(builtInType.Name, builtInType);
        BuiltInTypes = new ReadOnlyDictionary<string, TypeSymbol>(builtInTypes);
    }

    private readonly BoundScope? _parent;
    private readonly Scope _scope;
    private readonly FileManager _fileManager;
    private readonly Dictionary<string, Symbol> _declaredSymbols = [];
    private readonly Dictionary<string, BoundScope> _children = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="BoundScope"/> class.
    /// </summary>
    /// <param name="parent">The parent bound scope, or <c>null</c> if none.</param>
    /// <param name="root">The root bound scope for the program, or <c>null</c> if none.</param>
    /// <param name="fileManager">The file manager used to resolve imports and program references.</param>
    /// <param name="scope">The underlying parsed <see cref="Scope"/> to wrap.</param>
    private BoundScope(BoundScope? parent, BoundScope? root, FileManager fileManager, Scope scope)
    {
        _parent = parent;
        _scope = scope;
        _fileManager = fileManager;

        Root = root;

        foreach (Scope childScope in scope.Children.Values)
            _children[childScope.Key] = new BoundScope(parent: this, root ?? this, fileManager, childScope);
    }

    /// <summary>
    /// Gets the root bound scope for the program this scope belongs to.
    /// Root is non-null for scopes that belong to a top-level program; child scopes
    /// may reference the same root to determine access rules for classes and symbols.
    /// </summary>
    public BoundScope? Root { get; }

    /// <summary>
    /// Creates a <see cref="BoundScope"/> for the file at <paramref name="path"/> using the provided <paramref name="fileManager"/>.
    /// If the file belongs to a script that has a parent program, the parent's bound scope will be used as the parent.
    /// </summary>
    /// <param name="fileManager">The file manager that provides scopes and program information.</param>
    /// <param name="path">The path of the file to create the bound scope for.</param>
    /// <returns>A new <see cref="BoundScope"/> instance for the file.</returns>
    public static BoundScope Create(FileManager fileManager, string path)
    {
        var parent = fileManager.IsScript && path == fileManager.RootPath
            ? fileManager.GetParentProgram()?.BoundScope : null;
        var scope = fileManager.GetScope(path);

        return new BoundScope(parent, null, fileManager, scope);
    }

    /// <summary>
    /// Looks up an available exported symbol of type <typeparamref name="T"/> by <paramref name="name"/>.
    /// If found, returns the symbol and sets <paramref name="import"/> when the symbol resolves through an import.
    /// </summary>
    /// <typeparam name="T">The symbol type to look for. Must implement <see cref="IExportableSymbol"/>.</typeparam>
    /// <param name="name">The name of the symbol to find.</param>
    /// <param name="import">When the symbol is found via an import, the corresponding <see cref="ImportSymbol"/>; otherwise <c>null</c>.</param>
    /// <returns>The found symbol of type <typeparamref name="T"/>, or <c>null</c> if not found.</returns>
    public T? GetAvailableSymbol<T>(string name, out ImportSymbol? import) where T : Symbol, IExportableSymbol =>
        GetAvailableSymbolInternal<T>(name, out _, out import);

    /// <summary>
    /// Gets the bound scope corresponding to a class with the given <paramref name="name"/>.
    /// Also indicates whether access checks should be performed for the caller via <paramref name="checkAccess"/>.
    /// </summary>
    /// <param name="name">The class name / scope key to locate.</param>
    /// <param name="checkAccess">
    /// Output flag set to <c>true</c> when callers should enforce access restrictions, or <c>false</c>
    /// when the caller is within the same scope hierarchy and access checks can be skipped.
    /// </param>
    /// <param name="import">If the class is resolved via an import, this will be set to the corresponding <see cref="ImportSymbol"/>; otherwise <c>null</c>.</param>
    /// <returns>The <see cref="BoundScope"/> that represents the class scope.</returns>
    /// <exception cref="Exception">Thrown when a class scope with the specified <paramref name="name"/> cannot be found.</exception>
    public BoundScope GetClassScope(string name, out bool checkAccess, out ImportSymbol? import)
    {
        _ = GetAvailableSymbolInternal<ClassSymbol>(name, out var classScope, out import);
        if (classScope == null)
            throw new Exception($"Could not get the class with the name '{name}'.");

        checkAccess = true;

        var current = this;
        while (current?.Root != null)
        {
            if (current._scope.Key == name)
            {
                checkAccess = false;
                break;
            }

            current = current._parent;
        }

        return classScope;
    }

    /// <summary>
    /// Gets a symbol of type <typeparamref name="T"/> from the underlying scope by <paramref name="name"/>.
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="name"></param>
    /// <returns></returns>
    /// <exception cref="Exception"></exception>
    public T GetScopeSymbol<T>(string name) where T : Symbol
    {
        if (!_scope.Symbols.TryGetValue(name, out var symbol))
            throw new Exception($"Symbol '{name}' not found in the underlying scope.");

        if (symbol is T tSymbol)
            return tSymbol;

        throw new Exception($"Symbol '{name}' is not of expected type '{typeof(T).Name}'.");
    }

    /// <summary>
    /// Tries to get a symbol of type <typeparamref name="T"/> from the underlying scope by <paramref name="name"/>.
    /// </summary>
    /// <typeparam name="T">The expected symbol type.</typeparam>
    /// <param name="name">The name of the symbol in the scope.</param>
    /// <param name="t">When successful, the symbol cast to <typeparamref name="T"/>; otherwise <c>null</c>.</param>
    /// <returns><c>true</c> if the symbol exists and is of type <typeparamref name="T"/>; otherwise <c>false</c>.</returns>
    public bool TryGetScopeSymbol<T>(string name, [NotNullWhen(true)] out T? t) where T : Symbol
    {
        t = _scope.Symbols.TryGetValue(name, out var symbol) && symbol is T tSymbol ? tSymbol : null;
        return t != null;
    }

    /// <summary>
    /// Finds a declared variable with the specified <paramref name="name"/> searching the current scope and
    /// parent scopes according to declaration rules for scripts and nested scopes.
    /// </summary>
    /// <param name="name">The variable name to find.</param>
    /// <returns>The <see cref="VariableSymbol"/> when found; otherwise <c>null</c>.</returns>
    public VariableSymbol? GetDeclaredVariable(string name)
    {
        var checkDeclared = true;

        var current = this;
        while (current != null)
        {
            if (checkDeclared)
            {
                if (current._declaredSymbols.TryGetValue(name, out var symbol) && symbol is VariableSymbol variable)
                    return variable;
            }
            else
            {
                if (current._scope.Symbols.TryGetValue(name, out var symbol) && symbol is VariableSymbol variable)
                    return variable;
            }

            checkDeclared = !checkDeclared || current.Root != null;
            current = current._parent;
        }

        return null;
    }

    /// <summary>
    /// Attempts to declare a variable in the current scope. Throws if the variable cannot be declared
    /// because a conflicting scope symbol already exists or the variable was already declared.
    /// </summary>
    /// <param name="variable">The variable symbol to declare.</param>
    /// <exception cref="Exception">Thrown when the variable cannot be declared in this scope.</exception>
    public void TryDeclareVariable(VariableSymbol variable)
    {
        if (!_scope.Symbols.ContainsKey(variable.Name))
            throw new Exception($"Could not declare scope symbol '{variable.Name}': not present in underlying scope.");

        if (_declaredSymbols.ContainsKey(variable.Name))
            throw new Exception($"Could not declare scope symbol '{variable.Name}': already declared.");

        if (!_declaredSymbols.TryAdd(variable.Name, variable))
            throw new Exception($"Could not declare scope symbol '{variable.Name}'.");
    }

    /// <summary>
    /// Gets a child bound scope by its scope key.
    /// </summary>
    /// <param name="key">The child scope key.</param>
    /// <returns>The corresponding child <see cref="BoundScope"/>.</returns>
    /// <exception cref="Exception">Thrown when no child scope with the specified <paramref name="key"/> exists.</exception>
    public BoundScope GetChildScope(string key) =>
        _children.TryGetValue(key, out var boundScope)
            ? boundScope : throw new Exception($"Could not get the child scope with the key '{key}'.");

    /// <summary>
    /// Internal helper that searches for an available exported symbol of type <typeparamref name="T"/>.
    /// This method will traverse parents and resolve imports as necessary.
    /// </summary>
    /// <typeparam name="T">The symbol type to search for. Must implement <see cref="IExportableSymbol"/>.</typeparam>
    /// <param name="name">The name of the symbol to find.</param>
    /// <param name="boundScope">When found, the <see cref="BoundScope"/> that contains the symbol; otherwise the scope where search ended.</param>
    /// <param name="import">When the symbol resolves through an import, the corresponding <see cref="ImportSymbol"/>; otherwise <c>null</c>.</param>
    /// <returns>The found symbol of type <typeparamref name="T"/>, or <c>null</c> if not found.</returns>
    /// <exception cref="Exception">Thrown when an import refers to a program or bound scope that cannot be resolved.</exception>
    private T? GetAvailableSymbolInternal<T>(string name, out BoundScope? boundScope, out ImportSymbol? import)
      where T : Symbol, IExportableSymbol
    {
        import = null;
        boundScope = this;

        var current = this;
        while (current != null)
        {
            if (current.TryGetScopeSymbol<T>(name, out var t))
            {
                current._children.TryGetValue(name, out boundScope);
                return t;
            }

            if (current.Root == null && current.TryGetScopeSymbol(name, out import))
            {
                var program = _fileManager.GetProgram(import.Path)
                    ?? throw new Exception($"Program for import path '{import.Path}' not found.");
                var importScope = program.BoundScope
                    ?? throw new Exception($"Bound scope for program at '{import.Path}' not available.");

                importScope._children.TryGetValue(import.LinkedSymbolName, out boundScope);
                return importScope.GetScopeSymbol<T>(import.LinkedSymbolName);
            }

            current = current._parent;
        }

        return null;
    }
}