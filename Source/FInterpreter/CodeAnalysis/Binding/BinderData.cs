using System.Diagnostics;
using FInterpreter.CodeAnalysis.Files;
using FInterpreter.CodeAnalysis.Symbols;

namespace FInterpreter.CodeAnalysis.Binding;

/// <summary>
/// Holds contextual data used by the <see cref="Binder"/> while binding a file, function or class.
/// </summary>
[DebuggerDisplay("Path = {Path}, Function = {Function?.Name}, Class = {Class?.Name}")]
internal sealed class BinderData
{
    /// <summary>
    /// Represents information about the class context used while binding members.
    /// </summary>
    /// <param name="Base">The binder instance for the class scope.</param>
    /// <param name="Name">The class name.</param>
    /// <param name="CheckAccess">Whether access checks (exported members) should be enforced.</param>
    public readonly record struct ClassData(Binder Base, string Name, bool CheckAccess)
    {
        /// <summary>
        /// Implicit conversion to a tuple of (Binder, string, bool).
        /// </summary>
        public static implicit operator (Binder, string, bool)(ClassData value) =>
            (value.Base, value.Name, value.CheckAccess);

        /// <summary>
        /// Implicit conversion from a tuple of (Binder, string, bool).
        /// </summary>
        public static implicit operator ClassData((Binder, string, bool) value) =>
            new(value.Item1, value.Item2, value.Item3);
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="BinderData"/> class.
    /// Use this single constructor for file, function or class member scopes.
    /// </summary>
    /// <param name="fileManager">The file manager used to resolve imports and file paths.</param>
    /// <param name="path">The path of the file being bound.</param>
    /// <param name="function">The function symbol currently being bound, if any.</param>
    /// <param name="@class">The class context information, if any.</param>
    public BinderData(FileManager fileManager, string path, FunctionSymbol? function = null, ClassData? @class = null)
    {
        FileManager = fileManager ?? throw new ArgumentNullException(nameof(fileManager));
        Path = path ?? throw new ArgumentNullException(nameof(path));
        if (string.IsNullOrWhiteSpace(Path))
            throw new ArgumentException("Path cannot be empty or whitespace.", nameof(path));

        Function = function;
        Class = @class;
    }

    /// <summary>
    /// Gets the <see cref="FileManager"/> used to resolve and load files/imports.
    /// </summary>
    public FileManager FileManager { get; }

    /// <summary>
    /// Gets the path of the file currently being bound.
    /// </summary>
    public string Path { get; }

    /// <summary>
    /// Gets the current function symbol being bound, or <c>null</c> when not in a function scope.
    /// </summary>
    public FunctionSymbol? Function { get; }

    /// <summary>
    /// Gets the class context for member binding, or <c>null</c> when not in a class scope.
    /// </summary>
    public ClassData? Class { get; }
}