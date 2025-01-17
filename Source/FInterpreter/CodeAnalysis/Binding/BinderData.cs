using FInterpreter.CodeAnalysis.Files;
using FInterpreter.CodeAnalysis.Symbols;
using FInterpreter.CodeAnalysis.Syntax;

namespace FInterpreter.CodeAnalysis.Binding;

internal sealed class BinderData
{
    public BinderData(BinderData _base)
    {
        FileManager = _base.FileManager;
        Tree = _base.Tree;
    }

    public BinderData(FileManager fileManager, SyntaxTree tree)
    {
        FileManager = fileManager;
        Tree = tree;
    }

    public BinderData(BinderData _base, FunctionSymbol function)
    {
        FileManager = _base.FileManager;
        Tree = _base.Tree;
        Function = function;
    }

    public BinderData(BinderData _base, SyntaxTree tree, Binder baseBinder, string className, bool checkAccess)
    {
        FileManager = _base.FileManager;
        Tree = tree;
        Function = _base.Function;
        BaseBinder = baseBinder;
        ClassName = className;
        CheckAccess = checkAccess;
    }

    public SyntaxTree Tree { get; }
    public FileManager FileManager { get; }
    public FunctionSymbol? Function { get; } = null;
    public Binder? BaseBinder { get; } = null;
    public string? ClassName { get; } = null;
    public bool CheckAccess { get; } = false;
}