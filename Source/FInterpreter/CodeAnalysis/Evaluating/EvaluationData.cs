using System.Collections.Immutable;
using FInterpreter.CodeAnalysis.Binding;
using FInterpreter.CodeAnalysis.Files;
using FInterpreter.CodeAnalysis.Symbols;

namespace FInterpreter.CodeAnalysis.Evaluating;

internal sealed class EvaluationData(EvaluationData? parent, FileManager fileManager, BoundRootComponent root,
    ClassSymbol? @class = null)
{
    private readonly EvaluationData? _parent = parent;
    private readonly Dictionary<string, object?> _property = [];
    private readonly Dictionary<string, object?> _globals = [];
    private readonly Stack<Dictionary<string, object?>> _localStack = new();
    public readonly ClassSymbol? _class = @class;

    public EvaluationData(EvaluationData data) : this(data._parent, data.FileManager, data.Root, data._class) { }

    public FileManager FileManager { get; } = fileManager;
    public BoundRootComponent Root { get; } = root;

    public object? GetPropertyVariable(string name, ImmutableArray<int> indices)
    {
        var data = this;
        while (data != null)
        {
            if (data._property.TryGetValue(name, out var value))
            {
                if (indices.Length > 0)
                {
                    var arrayData = value as ArrayData
                        ?? throw new Exception($"The property '{name}' does not point to an array.");

                    return arrayData.GetValue([.. indices]);
                }
                else
                {
                    return value;
                }
            }

            data = data._parent;
        }

        throw new Exception($"Could not fetch property '{name}'.");
    }

    public void SetPropertyVariable(string name, object? value)
    {
        _property[name] = value;
    }

    public void AssignPropertyVariable(string name, ImmutableArray<int> indices, object value)
    {
        var data = this;
        while (data != null)
        {
            if (data._property.TryGetValue(name, out object? currentValue))
            {
                if (indices.Length > 0)
                {
                    var arrayData = currentValue as ArrayData
                        ?? throw new Exception($"The property '{name}' does not point to an array.");

                    arrayData.SetValue([.. indices], value);
                }
                else
                {
                    data._property[name] = value;
                }

                return;
            }

            data = data._parent;
        }

        throw new Exception($"Could not fetch property '{name}'.");
    }

    public object? GetGlobalVariable(string name, ImmutableArray<int> indices)
    {
        var data = this;
        while (data != null)
        {
            if (data._globals.TryGetValue(name, out var value))
            {
                if (indices.Length > 0)
                {
                    var arrayData = value as ArrayData
                        ?? throw new Exception($"The variable '{name}' does not point to an array.");

                    return arrayData.GetValue([.. indices]);
                }
                else
                {
                    return value;
                }
            }

            data = data._parent;
        }

        throw new Exception($"Could not fetch global variable '{name}'.");
    }

    public void SetGlobalVariable(string name, object? value)
    {
        _globals[name] = value;
    }

    public void AssignGlobalVariable(string name, ImmutableArray<int> indices, object? value)
    {
        var data = this;
        while (data != null)
        {
            if (data._globals.TryGetValue(name, out object? currentValue))
            {
                if (indices.Length > 0)
                {
                    var arrayData = currentValue as ArrayData
                        ?? throw new Exception($"The variable '{name}' does not point to an array.");

                    arrayData.SetValue([.. indices], value);
                }
                else
                {
                    data._globals[name] = value;
                }

                return;
            }

            data = data._parent;
        }

        throw new Exception($"Could not fetch global variable '{name}'.");
    }

    public void PushToLocalStack(Dictionary<string, object?> local)
    {
        _localStack.Push(local);
    }

    public void PopFromLocalStack()
    {
        _localStack.Pop();
    }

    public object? GetLocalVariable(string name, ImmutableArray<int> indices)
    {
        var locals = _localStack.Peek();

        var value = locals[name];
        if (indices.Length > 0)
        {
            var arrayData = value as ArrayData
                ?? throw new Exception($"The variable '{name}' does not point to an array.");

            return arrayData.GetValue([.. indices]);
        }
        else
        {
            return value;
        }
    }

    public void SetLocalVariable(string name, object? value)
    {
        var locals = _localStack.Peek();
        locals[name] = value;
    }

    public void AssignLocalVariable(string name, ImmutableArray<int> indices, object? value)
    {
        var locals = _localStack.Peek();
        if (!locals.TryGetValue(name, out _))
        {
            throw new Exception($"Could not fetch local variable '{name}'.");
        }

        if (indices.Length > 0)
        {
            var arrayData = locals[name] as ArrayData
                ?? throw new Exception($"The variable '{name}' does not point to an array.");

            arrayData.SetValue([.. indices], value);
        }
        else
        {
            locals[name] = value;
        }
    }

    public BoundRootComponent GetClassBody(string name, out Evaluator? evaluator)
    {
        evaluator = null;

        var data = this;
        while (true)
        {
            if (data.Root.ClassComponents.TryGetValue(name, out var classComponent))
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
        if (data.Root.ImportComponents.TryGetValue(name, out var importComponent))
        {
            var importVariable = importComponent.ImportVariable;

            evaluator = data._globals[importVariable.Name] as Evaluator
                ?? throw new Exception($"Could not find import variable '{importVariable.Name}' in the global variables list.");

            var program = FileManager.GetProgram(importVariable.Path);
            return program.Root.ClassComponents[name].Root;
        }

        throw new Exception($"Could not fetch class '{name}'.");
    }

    public BoundBlockStatement GetFunctionBody(string name, out Evaluator? evaluator)
    {
        evaluator = null;

        var data = this;
        while (true)
        {
            if (data.Root.FunctionComponents.TryGetValue(name, out var functionComponent))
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
        if (Root.ImportComponents.TryGetValue(name, out var importComponent))
        {
            var importVariable = importComponent.ImportVariable;

            evaluator = data._globals[importVariable.Name] as Evaluator
                ?? throw new Exception($"Could not find import variable '{importVariable.Name}' in the global variables list.");

            var program = FileManager.GetProgram(importVariable.Path);
            return program.Root.FunctionComponents[name].Statement;
        }

        throw new Exception($"Could not fetch function '{name}'.");
    }
}