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
    /// 0xffffffff, reads better as it is. One run of bits is a mask, in hex,
    /// which fxc reads as a uint: a sign bit's `0x80000000`.
    /// </summary>
    private static string CompileConstant(ConstantNode firstConstant, bool unsigned)
    {
        if (unsigned && firstConstant.IntegerValue is int mixing && (uint)mixing > 0xffff
            && MixesBits(firstConstant))
        {
            return $"0x{(uint)mixing:x}";
        }
        if (unsigned && firstConstant.IntegerValue is int value && value < -65536)
        {
            uint bits = (uint)value;
            uint run = bits >> System.Numerics.BitOperations.TrailingZeroCount(bits);
            return (run & (run + 1)) == 0
                ? $"0x{bits:x8}"
                : bits.ToString(System.Globalization.CultureInfo.InvariantCulture) + "u";
        }
        if (unsigned && firstConstant.IntegerValue is int positive && positive > 0 && IsBitPattern((uint)positive))
        {
            return $"0x{positive:x}";
        }
        return firstConstant.IntegerValue?.ToString(System.Globalization.CultureInfo.InvariantCulture)
            ?? ConstantFormatter.FormatHlsl(firstConstant.Value);
    }

    /// <summary>
    /// A hash's mixing constant, which its source writes in hex: a multiplier or an
    /// xor of a value an xor or a shift mixed, `0x7feb352d * (x ^ (x >> 16))`.
    /// </summary>
    private static bool MixesBits(ConstantNode constant)
    {
        return constant.Outputs.Count != 0 && constant.Outputs.All(reader =>
            reader is MultiplyOperation or BitwiseXorOperation
            && reader.Inputs.Any(input => !ReferenceEquals(input, constant)
                && input is BitwiseXorOperation or ShiftRightOperation or ShiftLeftOperation));
    }

    /// <summary>
    /// A uint above 16 bits whose hex digits are all 0 or f but for two: a float's
    /// bits (FLT_MAX's 0x7f7fffff, 1.0's 0x3f800000) or a mask, which its decimal
    /// (2139095039) hides. A count (100000, 0x186a0) keeps its decimal.
    /// </summary>
    internal static bool IsBitPattern(uint bits)
    {
        return bits > 0xffff && bits.ToString("x8").Count(digit => digit is not ('0' or 'f')) <= 2;
    }
}
