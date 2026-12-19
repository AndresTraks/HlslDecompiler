namespace HlslDecompiler.Hlsl;

/// <summary>
/// An immediate constant buffer laid out as a `static const` array of structs:
/// Elements elements of Members rows each, member k in row k of its element.
/// </summary>
public class ImmediateConstantBufferStruct(int members, int elements, int[] widths, bool[] isInteger)
{
    public int Members { get; } = members;
    public int Elements { get; } = elements;
    public int[] Widths { get; } = widths;
    public bool[] IsInteger { get; } = isInteger;

    public const string TypeName = "IcbRow";

    public static string MemberName(int member) => "m" + member;

    public string MemberType(int member)
    {
        string scalar = IsInteger[member] ? "int" : "float";
        return Widths[member] == 1 ? scalar : scalar + Widths[member];
    }
}
