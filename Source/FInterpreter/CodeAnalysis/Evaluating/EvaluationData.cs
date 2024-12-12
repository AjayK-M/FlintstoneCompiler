using System.Collections.Immutable;
using FInterpreter.CodeAnalysis.Binding;
using FInterpreter.CodeAnalysis.Files;
using FInterpreter.CodeAnalysis.Symbols;

namespace FInterpreter.CodeAnalysis.Evaluating;

internal sealed class EvaluationData(EvaluationData? parent, FileManager fileManager, BoundRootComponent root,
    ClassSymbol? @class = null)
{
    private readonly EvaluationData? _parent = parent;
    private readonly Dictionary<string, object?> _globals = [];
    private readonly Stack<Dictionary<string, object?>> _localStack = new();
    public readonly ClassSymbol? _class = @class;

    public EvaluationData(EvaluationData data) : this(data._parent, data.FileManager, data.Root, data._class) { }

    public FileManager FileManager { get; } = fileManager;
    public BoundRootComponent Root { get; } = root;

    public object? GetGlobalVariable(string variableName, ImmutableArray<int> indices)
    {
        var data = this;
        while (data != null)
        {
            if (data._globals.TryGetValue(variableName, out var value))
            {
                if (indices.Length > 0)
                {
                    var arrayData = value as ArrayData
                        ?? throw new Exception($"The variable '{variableName}' does not point to an array.");

                    return arrayData.GetValue([.. indices]);
                }
                else
                {
                    return value;
                }
            }

            data = data._parent;
        }

        throw new Exception($"Could not fetch global variable '{variableName}'.");
    }

    public void SetGlobalVariable(string variableName, object? value)
    {
        _globals[variableName] = value;
    }

    public void AssignGlobalVariable(string variableName, ImmutableArray<int> indices, object? value)
    {
        var data = this;
        while (data != null)
        {
            if (data._globals.TryGetValue(variableName, out object? currentValue))
            {
                if (indices.Length > 0)
                {
                    var arrayData = currentValue as ArrayData
                        ?? throw new Exception($"The variable '{variableName}' does not point to an array.");

                    arrayData.SetValue([.. indices], value);
                }
                else
                {
                    data._globals[variableName] = value;
                }

                return;
            }

            data = data._parent;
        }

        throw new Exception($"Could not fetch global variable '{variableName}'.");
    }

    public void PushToLocalStack(Dictionary<string, object?> local)
    {
        _localStack.Push(local);
    }

    public void PopFromLocalStack()
    {
        _localStack.Pop();
    }

    public object? GetLocalVariable(string variableName, ImmutableArray<int> indices)
    {
        var locals = _localStack.Peek();

        var value = locals[variableName];
        if (indices.Length > 0)
        {
            var arrayData = value as ArrayData
                ?? throw new Exception($"The variable '{variableName}' does not point to an array.");

            return arrayData.GetValue([.. indices]);
        }
        else
        {
            return value;
        }
    }

    public void SetLocalVariable(string variableName, object? value)
    {
        var locals = _localStack.Peek();
        locals[variableName] = value;
    }

    public void AssignLocalVariable(string variableName, ImmutableArray<int> indices, object? value)
    {
        var locals = _localStack.Peek();
        if (!locals.TryGetValue(variableName, out _))
        {
            throw new Exception($"Could not fetch local variable '{variableName}'.");
        }

        if (indices.Length > 0)
        {
            var arrayData = locals[variableName] as ArrayData
                ?? throw new Exception($"The variable '{variableName}' does not point to an array.");

            arrayData.SetValue([.. indices], value);
        }
        else
        {
            locals[variableName] = value;
        }
    }

    public BoundRootComponent GetClassBody(string className, out Evaluator? evaluator)
    {
        evaluator = null;

        var data = this;
        while (true)
        {
            if (data.Root.ClassComponents.TryGetValue(className, out var classComponent))
            {
                return classComponent.Root;
            }

            if (data._parent == null)
            {
                break;
            }

            data = data._parent;
        }

        // The top root for a file will never have a parent.
        if (data.Root.ImportComponents.TryGetValue(className, out var importComponent))
        {
            var importVariable = importComponent.ImportVariable;

            evaluator = data._globals[importVariable.Name] as Evaluator
                ?? throw new Exception($"Could not find import variable '{importVariable.Name}' in the global variables list.");
            
            var program = FileManager.GetProgram(importVariable.Path);
            return program.Root.ClassComponents[className].Root;
        }

        throw new Exception($"Could not fetch class '{className}'.");
    }

    public BoundBlockStatement GetFunctionBody(string functionName, out Evaluator? evaluator)
    {
        evaluator = null;

        var data = this;
        while (true)
        {
            if (data.Root.FunctionComponents.TryGetValue(functionName, out var functionComponent))
            {
                return functionComponent.Statement;
            }

            if (data._parent == null)
            {
                break;
            }
            
            data = data._parent;
        }

        // The top root for a file will never have a parent.
        if (Root.ImportComponents.TryGetValue(functionName, out var importComponent))
        {
            var importVariable = importComponent.ImportVariable;

            evaluator = data._globals[importVariable.Name] as Evaluator
                ?? throw new Exception($"Could not find import variable '{importVariable.Name}' in the global variables list.");

            var program = FileManager.GetProgram(importVariable.Path);
            return program.Root.FunctionComponents[functionName].Statement;
        }

        throw new Exception($"Could not fetch function '{functionName}'.");
    }
}