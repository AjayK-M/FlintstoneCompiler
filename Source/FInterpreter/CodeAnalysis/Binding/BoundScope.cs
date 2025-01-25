using System.Diagnostics.CodeAnalysis;
using FInterpreter.CodeAnalysis.Files;
using FInterpreter.CodeAnalysis.Scoping;
using FInterpreter.CodeAnalysis.Symbols;
using FInterpreter.CodeAnalysis.Syntax;

namespace FInterpreter.CodeAnalysis.Binding;

internal sealed class BoundScope
{
    public static readonly Dictionary<string, TypeSymbol> BuiltInTypes = [];
    public static readonly Dictionary<string, FunctionSymbol> BuiltInFunctions = [];

    static BoundScope()
    {
        foreach (var builtInFunction in Symbols.BuiltInFunctions.GetAll())
        {
            BuiltInFunctions.Add(builtInFunction.Name, builtInFunction);
        }

        foreach (var builtInType in Symbols.BuiltInTypes.GetAll())
        {
            BuiltInTypes.Add(builtInType.Name, builtInType);
        }
    }

    private readonly bool _isRoot;
    private readonly BoundScope? _parent;
    private readonly FileManager _fileManager;
    private readonly Dictionary<string, Symbol> _declaredSymbols = [];
    private readonly Dictionary<string, BoundScope> _children = [];

    private BoundScope(bool isRoot, BoundScope? parent, FileManager fileManager, Scope scope)
    {
        _isRoot = isRoot;
        _parent = parent;
        _fileManager = fileManager;

        Scope = scope;

        foreach (Scope childScope in scope.Children.Values)
        {
            _children[childScope.Key] = new BoundScope(isRoot: false, parent: this, fileManager, childScope);
        }
    }

    public Scope Scope { get; }

    public static BoundScope CreateBoundScope(FileManager fileManager, SyntaxTree tree, Scope scope)
    {
        var parent = fileManager.RootPath == tree.Root.Path ? fileManager.GetParentBoundScope() : null;
        return new BoundScope(isRoot: true, parent, fileManager, scope);
    }

    public T? GetAvailableSymbol<T>(string name, out ImportVariableSymbol? importVariable)
    where T : Symbol, IExportableSymbol
    {
        if (TryGetImportVariable(name, out importVariable))
        {
            var boundScope = _fileManager.GetBoundScope(importVariable.Path);
            return boundScope.GetScopeSymbol<T>(importVariable.LinkedSymbolName);
        }

        importVariable = null;
        return CheckScopeTreeForSymbol<T>(name, this);
    }

    public BoundScope FindClassScope(string name, out bool checkAccess, out ImportVariableSymbol? importVariable)
    {
        var root = this;
        while (!root._isRoot)
        {
            if (root.Scope.Key == name)
            {
                checkAccess = false;
                importVariable = null;
                return root;
            }

            root = root._parent ?? throw new Exception("Could not get the root bound scope parent.");
        }

        var boundScopes = new Queue<BoundScope>();
        boundScopes.Enqueue(root);

        while (boundScopes.Count != 0)
        {
            var current = boundScopes.Dequeue();
            if (current._isRoot && current._parent != null)
            {
                boundScopes.Enqueue(current._parent);
            }

            var symbols = current.Scope.Symbols;
            if (symbols.TryGetValue(name, out var symbol) && symbol is ClassSymbol @class)
            {
                checkAccess = true;
                importVariable = null;
                return current._children[@class.Name];
            }

            symbols.Values.OfType<ClassSymbol>().ForEach(@class => AddScopeToQueue(@class, boundScopes, current));
        }

        var importVariables = root.Scope.ImportVariables;
        foreach (var current in importVariables)
        {
            var boundScope = _fileManager.GetBoundScope(current.Path);

            try
            {
                boundScope = boundScope.FindClassScope(name, out checkAccess, out importVariable);
                
                checkAccess = true;
                importVariable ??= current;
                return boundScope;
            }
            catch { }
        }

        throw new Exception($"Could not fetch the class the variable '{name}' was initialized with.");

        static void AddScopeToQueue(ClassSymbol @class, Queue<BoundScope> BoundScopes, BoundScope boundScope)
        {
            BoundScopes.Enqueue(boundScope._children[@class.Name]);
        }
    }

    public T GetScopeSymbol<T>(string name) where T : Symbol
    {
        return Scope.Symbols.TryGetValue(name, out var symbol) && symbol is T tSymbol
            ? tSymbol
            : throw new Exception($"Could not get the symbol with the name '{name}' from the scope.");
    }

    public T? TryGetScopeSymbol<T>(string name) where T : Symbol
    {
        return Scope.Symbols.TryGetValue(name, out var symbol) && symbol is T tSymbol ? tSymbol : null;
    }

    public T? GetDeclaredVariable<T>(string name) where T : VariableSymbol
    {
        var declaredSymbol = _declaredSymbols.TryGetValue(name, out var symbol) && symbol is T tSymbol
            ? tSymbol
            : (_parent?.GetDeclaredVariable<T>(name));

        return declaredSymbol ?? CheckScopeTreeForSymbol<T>(name, _parent);
    }

    public void TryDeclareVariable(VariableSymbol variable)
    {
        _ = Scope.Symbols.ContainsKey(variable.Name) && !_declaredSymbols.ContainsKey(variable.Name)
            ? _declaredSymbols.TryAdd(variable.Name, variable)
            : throw new Exception($"Could not declare scope symbol '{variable.Name}'.");
    }

    public BoundScope GetChildScope(string key)
    {
        return _children?.TryGetValue(key, out var boundScope) == true
            ? boundScope
            : throw new Exception($"Could not get the child scope with the key '{key}'.");
    }

    private static T? CheckScopeTreeForSymbol<T>(string name, BoundScope? current) where T : Symbol
    {
        while (current != null)
        {
            if (current.Scope.Symbols.TryGetValue(name, out var symbol) && symbol is T tSymbol)
            {
                return tSymbol;
            }

            current = current._parent;
        }

        return default;
    }

    private bool TryGetImportVariable(string name, [NotNullWhen(true)] out ImportVariableSymbol? importVariable)
    {
        var root = this;
        while (!root._isRoot)
        {
            root = root._parent ?? throw new Exception("Could not get the root bound scope.");
        }

        try
        {
            importVariable = root.GetScopeSymbol<ImportVariableSymbol>(name);
        }
        catch
        {
            importVariable = null;
        }

        return importVariable != null;
    }
}