using System.Collections.Immutable;
using FInterpreter.CodeAnalysis.Binding;
using FInterpreter.CodeAnalysis.Files;
using FInterpreter.CodeAnalysis.Symbols;

namespace FInterpreter.CodeAnalysis.Evaluating;

/// <summary>
/// Holds runtime evaluation context for a bound root component (file/class scope).
/// Supports hierarchical lookup of properties and globals, a local variable stack for function evaluation,
/// and helpers to resolve class and function bodies (including imports).
/// </summary>
/// <param name="parent">Optional parent evaluation context for nested scopes.</param>
/// <param name="fileManager">File manager used to resolve imported programs.</param>
/// <param name="root">The bound root component that this context evaluates.</param>
/// <param name="class">Optional class symbol associated with this context.</param>
internal sealed class EvaluationData(EvaluationData? parent, FileManager fileManager, BoundRootComponent root,
  ClassSymbol? @class = null)
{
    private readonly EvaluationData? _parent = parent;
    private readonly Dictionary<string, object?> _property = [];
    private readonly Dictionary<string, object?> _globals = [];
    private readonly Stack<Dictionary<string, object?>> _localStack = new();
    public readonly ClassSymbol? _class = @class;

    /// <summary>
    /// Creates a new <see cref="EvaluationData"/> that copies the identity (parent, file manager, root and class)
    /// from an existing instance. This is a convenience constructor used to create nested contexts that share
    /// the same root information.
    /// </summary>
    /// <param name="data">The source evaluation data to copy context from.</param>
    public EvaluationData(EvaluationData data) : this(data._parent, data.FileManager, data.Root, data._class) { }

    /// <summary>
    /// Gets the file manager used to resolve imports and programs.
    /// </summary>
    public FileManager FileManager { get; } = fileManager;

    /// <summary>
    /// Gets the bound root component associated with this evaluation context.
    /// </summary>
    public BoundRootComponent Root { get; } = root;

    /// <summary>
    /// Retrieves a property value by name, optionally indexing into an array value.
    /// Traverses parent contexts until the property is found.
    /// </summary>
    /// <param name="name">Property name to look up.</param>
    /// <param name="indices">Index vector to access array elements; pass an empty array for direct property access.</param>
    /// <returns>The property value or a specific array element when indices are provided.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="name"/> is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the property cannot be found or a non-array value is indexed.</exception>
    public object? GetPropertyVariable(string name, ImmutableArray<int> indices)
    {
        ArgumentNullException.ThrowIfNull(name, nameof(name));

        var data = this;
        while (data != null)
        {
            if (data._property.TryGetValue(name, out var value))
            {
                if (indices.Length > 0)
                {
                    var arrayData = value as ArrayData
                        ?? throw new InvalidOperationException($"The property '{name}' does not point to an array.");

                    return arrayData.GetValue([.. indices]);
                }

                return value;
            }

            data = data._parent;
        }

        throw new InvalidOperationException($"Could not fetch property '{name}'.");
    }

    /// <summary>
    /// Sets or creates a property variable in the current context.
    /// </summary>
    /// <param name="name">Property name.</param>
    /// <param name="value">Value to assign.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="name"/> is null.</exception>
    public void SetPropertyVariable(string name, object? value)
    {
        ArgumentNullException.ThrowIfNull(name, nameof(name));
        _property[name] = value;
    }

    /// <summary>
    /// Assigns to an existing property variable. If indices are specified, assigns into the array element.
    /// Traverses parent contexts to find the property.
    /// </summary>
    /// <param name="name">Property name to assign.</param>
    /// <param name="indices">Optional index vector for array assignment.</param>
    /// <param name="value">Value to assign.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="name"/> is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown when property cannot be found or a non-array value is indexed.</exception>
    public void AssignPropertyVariable(string name, ImmutableArray<int> indices, object? value)
    {
        ArgumentNullException.ThrowIfNull(name, nameof(name));

        var data = this;
        while (data != null)
        {
            if (data._property.TryGetValue(name, out object? currentValue))
            {
                if (indices.Length > 0)
                {
                    var arrayData = currentValue as ArrayData
                        ?? throw new InvalidOperationException($"The property '{name}' does not point to an array.");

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

        throw new InvalidOperationException($"Could not fetch property '{name}'.");
    }

    /// <summary>
    /// Retrieves a global variable by name, optionally indexing into an array value.
    /// Traverses parent contexts until the global is found.
    /// </summary>
    /// <param name="name">Global variable name to look up.</param>
    /// <param name="indices">Index vector to access array elements; pass an empty array for direct variable access.</param>
    /// <returns>The global value or a specific array element when indices are provided.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="name"/> is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the global cannot be found or a non-array value is indexed.</exception>
    public object? GetGlobalVariable(string name, ImmutableArray<int> indices)
    {
        ArgumentNullException.ThrowIfNull(name, nameof(name));

        var data = this;
        while (data != null)
        {
            if (data._globals.TryGetValue(name, out var value))
            {
                if (indices.Length > 0)
                {
                    var arrayData = value as ArrayData
                        ?? throw new InvalidOperationException($"The variable '{name}' does not point to an array.");

                    return arrayData.GetValue([.. indices]);
                }

                return value;
            }

            data = data._parent;
        }

        throw new InvalidOperationException($"Could not fetch global variable '{name}'.");
    }

    /// <summary>
    /// Sets or creates a global variable in the current context.
    /// </summary>
    /// <param name="name">Global variable name.</param>
    /// <param name="value">Value to assign.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="name"/> is null.</exception>
    public void SetGlobalVariable(string name, object? value)
    {
        ArgumentNullException.ThrowIfNull(name, nameof(name));
        _globals[name] = value;
    }

    /// <summary>
    /// Assigns to an existing global variable. If indices are specified, assigns into the array element.
    /// Traverses parent contexts to find the global.
    /// </summary>
    /// <param name="name">Global variable name to assign.</param>
    /// <param name="indices">Optional index vector for array assignment.</param>
    /// <param name="value">Value to assign.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="name"/> is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the global cannot be found or a non-array value is indexed.</exception>
    public void AssignGlobalVariable(string name, ImmutableArray<int> indices, object? value)
    {
        ArgumentNullException.ThrowIfNull(name, nameof(name));

        var data = this;
        while (data != null)
        {
            if (data._globals.TryGetValue(name, out object? currentValue))
            {
                if (indices.Length > 0)
                {
                    var arrayData = currentValue as ArrayData
                        ?? throw new InvalidOperationException($"The variable '{name}' does not point to an array.");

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

        throw new InvalidOperationException($"Could not fetch global variable '{name}'.");
    }

    /// <summary>
    /// Pushes a new local variable dictionary onto the local stack.
    /// </summary>
    /// <param name="local">Dictionary containing local variables for a function/frame.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="local"/> is null.</exception>
    public void PushToLocalStack(Dictionary<string, object?> local)
    {
        ArgumentNullException.ThrowIfNull(local, nameof(local));
        _localStack.Push(local);
    }

    /// <summary>
    /// Pops the top-most local variable dictionary from the local stack.
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown when the local stack is empty.</exception>
    public void PopFromLocalStack()
    {
        if (_localStack.Count == 0)
            throw new InvalidOperationException("Local stack is empty.");

        _localStack.Pop();
    }

    /// <summary>
    /// Retrieves a local variable by name from the top-most local frame, optionally indexing into an array value.
    /// </summary>
    /// <param name="name">Local variable name to look up.</param>
    /// <param name="indices">Index vector to access array elements; pass an empty array for direct variable access.</param>
    /// <returns>The local value or a specific array element when indices are provided.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="name"/> is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the local stack is empty, the variable cannot be found, or a non-array value is indexed.</exception>
    public object? GetLocalVariable(string name, ImmutableArray<int> indices)
    {
        ArgumentNullException.ThrowIfNull(name, nameof(name));

        if (_localStack.Count == 0)
            throw new InvalidOperationException("Local stack is empty.");

        var locals = _localStack.Peek();

        if (!locals.TryGetValue(name, out var value))
            throw new InvalidOperationException($"Could not fetch local variable '{name}'.");

        if (indices.Length > 0)
        {
            var arrayData = value as ArrayData
                ?? throw new InvalidOperationException($"The variable '{name}' does not point to an array.");

            return arrayData.GetValue([.. indices]);
        }

        return value;
    }

    /// <summary>
    /// Sets or creates a local variable in the top-most local frame.
    /// </summary>
    /// <param name="name">Local variable name.</param>
    /// <param name="value">Value to assign.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="name"/> is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the local stack is empty.</exception>
    public void SetLocalVariable(string name, object? value)
    {
        ArgumentNullException.ThrowIfNull(name, nameof(name));

        if (_localStack.Count == 0)
            throw new InvalidOperationException("Local stack is empty.");

        var locals = _localStack.Peek();
        locals[name] = value;
    }

    /// <summary>
    /// Assigns to an existing local variable. If indices are specified, assigns into the array element.
    /// </summary>
    /// <param name="name">Local variable name to assign.</param>
    /// <param name="indices">Optional index vector for array assignment.</param>
    /// <param name="value">Value to assign.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="name"/> is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the local cannot be found or a non-array value is indexed.</exception>
    public void AssignLocalVariable(string name, ImmutableArray<int> indices, object? value)
    {
        ArgumentNullException.ThrowIfNull(name, nameof(name));

        if (_localStack.Count == 0)
            throw new InvalidOperationException("Local stack is empty.");

        var locals = _localStack.Peek();
        if (!locals.TryGetValue(name, out _))
            throw new InvalidOperationException($"Could not fetch local variable '{name}'.");

        if (indices.Length > 0)
        {
            var arrayData = locals[name] as ArrayData
                ?? throw new InvalidOperationException($"The variable '{name}' does not point to an array.");

            arrayData.SetValue([.. indices], value);
        }
        else
        {
            locals[name] = value;
        }
    }

    /// <summary>
    /// Resolves a class body by name within this context or its parents. If the class is provided via an import,
    /// the corresponding imported evaluator is returned via the <paramref name="evaluator"/> out parameter and
    /// the class body from the imported program is returned.
    /// </summary>
    /// <param name="name">Name of the class to resolve.</param>
    /// <param name="evaluator">When the class is resolved from an import, the evaluator instance for that import; otherwise null.</param>
    /// <returns>The resolved <see cref="BoundRootComponent"/> for the class body.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="name"/> is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the class cannot be found or an import evaluator is missing.</exception>
    public BoundRootComponent GetClassBody(string name, out Evaluator? evaluator)
    {
        ArgumentNullException.ThrowIfNull(name, nameof(name));
        evaluator = null;

        var current = this;
        while (current != null)
        {
            if (current.Root.ClassComponents.TryGetValue(name, out var classComponent))
                return classComponent.Root;

            if (current.Root.ImportComponents.TryGetValue(name, out var importComponent))
            {
                var import = importComponent.Import;

                if (!current._globals.TryGetValue(import.Name, out var value) || value is not Evaluator importEvaluator)
                    throw new InvalidOperationException($"Could not find import evaluator '{import.Name}'.");

                evaluator = importEvaluator;

                var program = FileManager.GetProgram(import.Path);
                if (!program.Root.ClassComponents.TryGetValue(name, out var importedClass))
                    throw new InvalidOperationException($"Imported program does not contain class '{name}'.");

                return importedClass.Root;
            }

            current = current._parent;
        }

        throw new InvalidOperationException($"Could not fetch class '{name}'.");
    }

    /// <summary>
    /// Resolves a function body by name within this context or its parents. If the function is provided via an import,
    /// the corresponding imported evaluator is returned via the <paramref name="evaluator"/> out parameter and
    /// the function body from the imported program is returned.
    /// </summary>
    /// <param name="name">Name of the function to resolve.</param>
    /// <param name="evaluator">When the function is resolved from an import, the evaluator instance for that import; otherwise null.</param>
    /// <returns>The resolved <see cref="BoundBlockStatement"/> that represents the function body.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="name"/> is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the function cannot be found or an import evaluator is missing.</exception>
    public BoundBlockStatement GetFunctionBody(string name, out Evaluator? evaluator)
    {
        ArgumentNullException.ThrowIfNull(name, nameof(name));
        evaluator = null;

        var data = this;
        while (true)
        {
            if (data.Root.FunctionComponents.TryGetValue(name, out var functionComponent))
                return functionComponent.Statement;

            if (data._parent == null)
                break;

            data = data._parent;
        }

        // 'data' is now the top-most evaluation data for this chain.
        if (data.Root.ImportComponents.TryGetValue(name, out var importComponent))
        {
            var import = importComponent.Import;

            if (!data._globals.TryGetValue(import.Name, out var ev) || ev is not Evaluator importEvaluator)
                throw new InvalidOperationException($"Could not find import evaluator '{import.Name}'.");

            evaluator = importEvaluator;

            var program = FileManager.GetProgram(import.Path);
            if (!program.Root.FunctionComponents.TryGetValue(name, out var importedFunction))
                throw new InvalidOperationException($"Imported program does not contain function '{name}'.");

            return importedFunction.Statement;
        }

        throw new InvalidOperationException($"Could not fetch function '{name}'.");
    }
}