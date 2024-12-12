using FInterpreter.CodeAnalysis.Symbols;

namespace FInterpreter.CodeAnalysis.Evaluating;

internal sealed class ArrayData(TypeSymbol type, object?[] values) : IEquatable<ArrayData>
{
    private object?[] Values { get; } = values;

    public TypeSymbol Type { get; } = type;

    public object?[] GetValues()
    {
        return Values;
    }

    public object? GetValue(int[] indices)
    {
        var arrayData = this;
        for (int i = 0; i < indices.Length - 1; i++)
        {
            arrayData = arrayData?.GetValue(indices[i]) as ArrayData
                        ?? throw new Exception("The array element does not point to a child array.");
        }

        return arrayData.Values[indices.Last()];
    }

    private object? GetValue(int index)
    {
        return Values[index];
    }

    public void SetValue(int[] indices, object? value)
    {
        var arrayData = this;
        for (int i = 0; i < indices.Length - 1; i++)
        {
            arrayData = arrayData?.GetValue(indices[i]) as ArrayData
                        ?? throw new Exception("The array element does not point to a child array.");
        }

        arrayData.Values[indices.Last()] = value;
    }

    public bool Equals(ArrayData? other)
    {
        if (other == null || Values.Length != other.Values.Length)
        {
            return false;
        }

        for (int i = 0; i < Values.Length; i++)
        {
            if (!Values[i]?.Equals(other.Values[i]) ?? true)
            {
                return false;
            }
        }

        return true;
    }

    public override bool Equals(object? obj)
    {
        return Equals(obj as ArrayData);
    }

    public override int GetHashCode()
    {
        return base.GetHashCode();
    }

    public override string ToString()
    {
        return $"[{string.Join(", ", Values)}]";
    }
}