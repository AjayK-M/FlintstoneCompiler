using FInterpreter.CodeAnalysis.Files;
using FInterpreter.CodeAnalysis.Symbols;

namespace FInterpreter.CodeAnalysis.Binding;

internal sealed class BinderData
{
    public record struct ClassData(Binder Base, string Name, bool CheckAccess)
    {
        public static implicit operator (Binder, string, bool)(ClassData value)
        {
            return (value.Base, value.Name, value.CheckAccess);
        }

        public static implicit operator ClassData((Binder, string, bool) value)
        {
            return new ClassData(value.Item1, value.Item2, value.Item3);
        }
    }

    public BinderData(FileManager fileManager, string path)
    {
        FileManager = fileManager;
        Path = path;
    }

    public BinderData(FileManager fileManager, string path, FunctionSymbol function)
    {
        FileManager = fileManager;
        Path = path;
        Function = function;
    }

    public BinderData(FileManager fileManager, string path, FunctionSymbol? function, ClassData @class)
    {
        FileManager = fileManager;
        Path = path;
        Function = function;
        Class = @class;
    }

    public FileManager FileManager { get; }
    public string Path { get; }
    public FunctionSymbol? Function { get; } = null;
    public ClassData? Class { get; } = null;
}