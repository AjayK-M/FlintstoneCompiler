using System.Diagnostics.CodeAnalysis;
using FInterpreter.CodeAnalysis.Files;
using FInterpreter.CodeAnalysis.Scoping;
using FInterpreter.CodeAnalysis.Symbols;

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

    private readonly BoundScope? _parent;
    private readonly BoundScope? _root;
    private readonly Scope _scope;
    private readonly FileManager _fileManager;
    private readonly Dictionary<string, Symbol> _declaredSymbols = [];
    private readonly Dictionary<string, BoundScope> _children = [];

    private BoundScope(BoundScope? parent, BoundScope? root, FileManager fileManager, Scope scope)
    {
        _parent = parent;
        _root = root;
        _scope = scope;
        _fileManager = fileManager;

        root ??= this;
        foreach (Scope childScope in scope.Children.Values)
        {
            _children[childScope.Key] = new BoundScope(parent: this, root, fileManager, childScope);
        }
    }

    public static BoundScope Create(FileManager fileManager, string path)
    {
        var parent = fileManager.IsScript && path == fileManager.RootPath
            ? fileManager.GetParentProgram()?.BoundScope : null;
        var scope = fileManager.GetScope(path);

        return new BoundScope(parent, null, fileManager, scope);
    }

    public T? GetAvailableSymbol<T>(string name, out ImportSymbol? import)
    where T : Symbol, IExportableSymbol
    {
        return GetAvailableSymbolInternal<T>(name, out _, out import);
    }

    public BoundScope GetClassScope(string name, out bool checkAccess, out ImportSymbol? import)
    {
        _ = GetAvailableSymbolInternal<ClassSymbol>(name, out var classScope, out import);
        if (classScope == null)
        {
            throw new Exception($"Could not get the class with the name '{name}'.");
        }

        checkAccess = true;
        
        var current = this;
        while (current?._root != null)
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

    public T GetScopeSymbol<T>(string name) where T : Symbol
    {
        return _scope.Symbols.TryGetValue(name, out var symbol) && symbol is T tSymbol
            ? tSymbol
            : throw new Exception($"Could not get the symbol with the name '{name}' from the scope.");
    }

    public bool TryGetScopeSymbol<T>(string name, [NotNullWhen(true)] out T? t) where T : Symbol
    {
        t = _scope.Symbols.TryGetValue(name, out var symbol) && symbol is T tSymbol ? tSymbol : null;
        return t != null;
    }

    public VariableSymbol? GetDeclaredVariable(string name)
    {
        var checkDeclared = true;

        var current = this;
        while (current != null)
        {
            if (checkDeclared)
            {
                if (current._declaredSymbols.TryGetValue(name, out var symbol)
                    && symbol is VariableSymbol variable)
                {
                    return variable;
                }
            }
            else
            {
                if (current._scope.Symbols.TryGetValue(name, out var symbol)
                    && symbol is VariableSymbol variable)
                {
                    return variable;
                }
            }

            checkDeclared = !checkDeclared || current._root != null;
            current = current._parent;
        }

        return null;
    }

    public void TryDeclareVariable(VariableSymbol variable)
    {
        _ = _scope.Symbols.ContainsKey(variable.Name) && !_declaredSymbols.ContainsKey(variable.Name)
            ? _declaredSymbols.TryAdd(variable.Name, variable)
            : throw new Exception($"Could not declare scope symbol '{variable.Name}'.");
    }

    public BoundScope GetChildScope(string key)
    {
        return _children?.TryGetValue(key, out var boundScope) == true
            ? boundScope
            : throw new Exception($"Could not get the child scope with the key '{key}'.");
    }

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

            if (current._root == null && current.TryGetScopeSymbol(name, out import))
            {
                var importScope = _fileManager.GetProgram(import.Path).BoundScope;

                importScope._children.TryGetValue(import.LinkedSymbolName, out boundScope);
                return importScope.GetScopeSymbol<T>(import.LinkedSymbolName);
            }

            current = current._parent;
        }

        return null;
    }
}