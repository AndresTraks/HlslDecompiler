using HlslDecompiler.Util;
using NUnit.Framework;

namespace HlslDecompiler.Tests;

// HLSL has no INF or NaN identifier: the Xbox 360's compiler and fxc from shader
// model 4 read the MSVC spellings. The disassembly keeps its own.
public class ConstantFormatterTests
{
    [TestCase(float.PositiveInfinity, "1.#INF")]
    [TestCase(float.NegativeInfinity, "-1.#INF")]
    [TestCase(0.5f, "0.5")]
    public void HlslSpellsSpecialFloatsAsTheCompilersReadThem(float value, string expected)
    {
        Assert.Multiple(() =>
        {
            Assert.That(ConstantFormatter.FormatHlsl(value), Is.EqualTo(expected));
            Assert.That(ConstantFormatter.FormatHlsl((double)value), Is.EqualTo(expected));
        });
    }

    // A literal keeps its shortest spelling unless it is not finite.
    [TestCase(float.NegativeInfinity, "-1.#INF")]
    [TestCase(1.75f, "1.75")]
    public void ALiteralIsShortestUnlessNotFinite(float value, string expected)
    {
        Assert.That(ConstantFormatter.FormatLiteral(value), Is.EqualTo(expected));
    }

    // fxc reads 1.#QNAN as 0x7fe00000 and -1.#QNAN as 0xffe00000; a NaN with
    // other bits (a mask of all ones) is spelled by its bits, or they change.
    [TestCase(0x7fe00000u, "1.#QNAN")]
    [TestCase(0xffe00000u, "-1.#QNAN")]
    [TestCase(0xffffffffu, "asfloat(-1)")]
    [TestCase(0xffc00000u, "asfloat(-4194304)")]
    public void NaNKeepsItsBits(uint bits, string expected)
    {
        Assert.That(ConstantFormatter.FormatHlsl(System.BitConverter.UInt32BitsToSingle(bits)), Is.EqualTo(expected));
    }

    [TestCase(float.PositiveInfinity, "INF")]
    [TestCase(float.NegativeInfinity, "-INF")]
    [TestCase(float.NaN, "NaN")]
    public void DisassemblyKeepsItsSpelling(float value, string expected)
    {
        Assert.That(ConstantFormatter.Format(value), Is.EqualTo(expected));
    }
}
