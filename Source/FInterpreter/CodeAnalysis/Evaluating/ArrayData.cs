using FInterpreter.CodeAnalysis.Symbols;

namespace FInterpreter.CodeAnalysis.Evaluating;

/// <summary>
/// Represents runtime storage for an n-dimensional array value.
/// Wraps a single-dimension object[] that may contain nested <see cref="ArrayData"/> instances
/// for multi-dimensional arrays and provides helpers to get/set elements by index vectors.
/// </summary>
/// <param name="type">The element type of the array.</param>
/// <param name="values">The underlying storage for the array elements.</param>
internal sealed class ArrayData(TypeSymbol type, object?[] values) : IEquatable<ArrayData>
{
    /// <summary>
    /// Backing storage for the array elements.
    /// </summary>
    private object?[] Values { get; } = values;

    /// <summary>
    /// Gets the element <see cref="TypeSymbol"/> for this array.
    /// </summary>
    public TypeSymbol Type { get; } = type;

    /// <summary>
    /// Returns the underlying element storage as an array of objects.
    /// </summary>
    /// <returns>The object array used to store elements for this array.</returns>
    public object?[] GetValues() => Values;

    /// <summary>
    /// Retrieves the element at the provided multi-dimensional index vector.
    /// For nested/multi-dimensional arrays this will traverse nested <see cref="ArrayData"/> instances.
    /// </summary>
    /// <param name="indices">An array of indices representing the position in each dimension. Must contain at least one element.</param>
    /// <returns>The value stored at the specified indices.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="indices"/> is null.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="indices"/> is empty.</exception>
    /// <exception cref="IndexOutOfRangeException">Thrown when an index is out of range for the target dimension.</exception>
    /// <exception cref="InvalidOperationException">Thrown when an intermediate element is not an <see cref="ArrayData"/> while traversing nested dimensions.</exception>
    public object? GetValue(int[] indices)
    {
        ArgumentNullException.ThrowIfNull(indices, nameof(indices));
        if (indices.Length == 0)
            throw new ArgumentException("Indices must contain at least one element.", nameof(indices));

        var current = this;
        for (int dimension = 0; dimension < indices.Length - 1; dimension++)
        {
            int index = indices[dimension];
            if (index < 0 || index >= current.Values.Length)
                throw new IndexOutOfRangeException($"Index {index} out of range for dimension {dimension}.");

            var element = current.Values[index];
            if (element is ArrayData child)
                current = child;
            else
                throw new InvalidOperationException($"Element at dimension {dimension} is not a child array.");
        }

        int last = indices[^1];
        if (last < 0 || last >= current.Values.Length)
            throw new IndexOutOfRangeException($"Index {last} out of range for final dimension.");

        return current.Values[last];
    }

    /// <summary>
    /// Sets the element at the provided multi-dimensional index vector.
    /// Traverses nested <see cref="ArrayData"/> instances for multi-dimensional arrays.
    /// </summary>
    /// <param name="indices">An array of indices representing the position in each dimension. Must contain at least one element.</param>
    /// <param name="value">The value to set at the specified indices.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="indices"/> is null.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="indices"/> is empty.</exception>
    /// <exception cref="IndexOutOfRangeException">Thrown when an index is out of range for the target dimension.</exception>
    /// <exception cref="InvalidOperationException">Thrown when an intermediate element is not an <see cref="ArrayData"/> while traversing nested dimensions.</exception>
    public void SetValue(int[] indices, object? value)
    {
        ArgumentNullException.ThrowIfNull(indices, nameof(indices));
        if (indices.Length == 0)
            throw new ArgumentException("Indices must contain at least one element.", nameof(indices));

        var current = this;
        for (int dimension = 0; dimension < indices.Length - 1; dimension++)
        {
            int index = indices[dimension];
            if (index < 0 || index >= current.Values.Length)
                throw new IndexOutOfRangeException($"Index {index} out of range for dimension {dimension}.");

            var element = current.Values[index];
            if (element is ArrayData child)
                current = child;
            else
                throw new InvalidOperationException($"Element at dimension {dimension} is not a child array.");
        }

        int last = indices[^1];
        if (last < 0 || last >= current.Values.Length)
            throw new IndexOutOfRangeException($"Index {last} out of range for final dimension.");

        current.Values[last] = value;
    }

    /// <summary>
    /// Determines whether the current <see cref="ArrayData"/> is equal to another instance by performing
    /// element-wise comparison of the underlying storage arrays. Nested arrays are compared by their own Equals implementation.
    /// </summary>
    /// <param name="other">The other <see cref="ArrayData"/> to compare to.</param>
    /// <returns><c>true</c> when both arrays have the same length and all elements compare equal; otherwise <c>false</c>.</returns>
    public bool Equals(ArrayData? other)
    {
        if (other is null)
            return false;

        if (!Type.Equals(other.Type))
            return false;

        if (Values.Length != other.Values.Length)
            return false;

        for (int i = 0; i < Values.Length; i++)
        {
            var a = Values[i];
            var b = other.Values[i];

            if (a is ArrayData aa)
            {
                if (b is not ArrayData bb || !aa.Equals(bb))
                    return false;
            }
            else
            {
                if (!Equals(a, b))
                    return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Determines whether the specified object is equal to the current <see cref="ArrayData"/>.
    /// </summary>
    /// <param name="obj">The object to compare with the current instance.</param>
    /// <returns><c>true</c> if the specified object is an <see cref="ArrayData"/> and equals this instance; otherwise <c>false</c>.</returns>
    public override bool Equals(object? obj) => Equals(obj as ArrayData);

    /// <summary>
    /// Returns a hash code for this instance based on element type and values.
    /// </summary>
    /// <returns>A 32-bit signed integer hash code.</returns>
    public override int GetHashCode()
    {
        var hashCode = new HashCode();
        hashCode.Add(Type);
        foreach (var v in Values)
            hashCode.Add(v);
        return hashCode.ToHashCode();
    }

    /// <summary>
    /// Returns a string representation of the array contents for debugging purposes.
    /// </summary>
    /// <returns>A string containing the comma-separated representation of the underlying values enclosed in brackets.</returns>
    public override string ToString()
    {
        return $"[{string.Join(", ", Values.Select(JoinValue))}]";

        static string JoinValue(object? value) => value switch
        {
            null => "null",
            ArrayData a => a.ToString(),
            _ => value.ToString() ?? "null"
        };
    }
}