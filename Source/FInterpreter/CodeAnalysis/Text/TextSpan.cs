namespace FInterpreter.CodeAnalysis.Text;

public readonly struct TextSpan(int start, int length) : IEquatable<TextSpan>, IComparable<TextSpan>
{
    public int Start { get; } = start;
    public int Length { get; } = length;
    public readonly int End => Start + Length;

    internal static TextSpan FromBounds(int start, int end)
    {
        int length = end - start;
        return new TextSpan(start, length);
    }

    public int CompareTo(TextSpan other)
    {
        int compare = Start - other.Start;
        compare = compare == 0 ? Length - other.Length : compare;
        return compare;
    }

    public bool Equals(TextSpan other)
    {
        return Start == other.Start && Length == other.Length;
    }

    public override string ToString()
    {
        return $"{Start}:{End}";
    }

    public override int GetHashCode()
    {
        return string.GetHashCode(ToString());
    }

    public override bool Equals(object? other)
    {
        return other is TextSpan span && Equals(span);
    }

    public static bool operator ==(TextSpan left, TextSpan right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(TextSpan left, TextSpan right)
    {
        return !(left == right);
    }
}