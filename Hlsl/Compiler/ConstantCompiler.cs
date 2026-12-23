using HlslDecompiler.Util;
using System.Linq;

namespace HlslDecompiler.Hlsl;

public sealed class ConstantCompiler
{
    public string Compile(ConstantNode[] group, bool unsigned = false)
    {
        ConstantNode first = group[0];

        int count = group.Length;
        string Constant(ConstantNode constant) => CompileConstant(constant, unsigned);
        if (count == 1)
        {
            return Constant(first);
        }

        if (group.All(c => NodeGrouper.AreNodesEquivalent(c, first)))
        {
            return Constant(first);
        }

        string components = string.Join(", ", group.Select(Constant));
        // Integer vectors are int (`t0 >> float2(8, 16)` does not compile), or uint
        // where the target is unsigned and no component is negative.
        string type = group.All(c => c.IntegerValue != null)
            ? (unsigned && group.All(c => c.IntegerValue >= 0) ? "uint" : "int")
            : "float";
        return $"{type}{count}({components})";
    }

    /// <summary>
    /// A large unsigned literal is written as one: a hash's `2654435761u`, not
    /// the `-1640531535` its bits read as an int. A small negative, `-1` for
    /// 0xffffffff, reads better as it is.
    /// </summary>
    private static string CompileConstant(ConstantNode firstConstant, bool unsigned)
    {
        if (unsigned && firstConstant.IntegerValue is int value && value < -65536)
        {
            return ((uint)value).ToString(System.Globalization.CultureInfo.InvariantCulture) + "u";
        }
        return firstConstant.IntegerValue?.ToString(System.Globalization.CultureInfo.InvariantCulture)
            ?? ConstantFormatter.FormatHlsl(firstConstant.Value);
    }
}
