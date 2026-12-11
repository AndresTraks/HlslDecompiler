using HlslDecompiler.DirectXShaderModel;
using HlslDecompiler.Hlsl;
using NUnit.Framework;
using System.Globalization;
using System.IO;

namespace HlslDecompiler.Tests;

/// <summary>
/// The decompiler writes HLSL for a compiler to read, so a number in it is spelled
/// the one way whatever locale the machine decompiling it has. Some locales spell a
/// negative number with U+2212 MINUS SIGN rather than a hyphen, and some separate
/// its decimals with a comma; a table of bits written through the current culture
/// came out with that sign, which no compiler reads. The goldens catch it only on a
/// machine set to such a locale, so the property is held here instead.
/// </summary>
public class InvariantFormattingTests
{
    // Not a real locale: the two things a locale changes about a number, set
    // outright, so the case says the same on a machine with no ICU data to load.
    private static CultureInfo UnhelpfulCulture()
    {
        var culture = (CultureInfo)CultureInfo.InvariantCulture.Clone();
        culture.NumberFormat.NegativeSign = "−";
        culture.NumberFormat.NumberDecimalSeparator = ",";
        return culture;
    }

    private static string Decompile(bool ast, CultureInfo culture)
    {
        CultureInfo previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = culture;
        try
        {
            using var stream = File.Open(
                Goldens.PathOf(Path.Combine("CompiledShaders", "ps_5_0", "icb_signed_table.fxc")),
                FileMode.Open, FileAccess.Read, FileShare.Read);
            ShaderModel shader;
            using (var reader = new DxbcReader(stream, true))
            {
                shader = reader.ReadShader();
            }
            var writer = new StringWriter();
            HlslWriter hlslWriter = ast ? new HlslAstWriter(shader) : new HlslSimpleWriter(shader);
            hlslWriter.Write(writer);
            return writer.ToString();
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    // A table holding a subnormal is written as the bits it holds, as int4 rows,
    // three of this one's negative. Both writers write it from the one place.
    [TestCase(true)]
    [TestCase(false)]
    public void WritesATableOfBitsTheSameInAnyCulture(bool ast)
    {
        string invariant = Decompile(ast, CultureInfo.InvariantCulture);
        string unhelpful = Decompile(ast, UnhelpfulCulture());

        Assert.Multiple(() =>
        {
            // Fails loudly rather than holding the property of nothing, should the
            // shader stop reaching the branch that writes bits.
            Assert.That(invariant, Does.Contain("int4(-1, 0, 0, 0)"), "a negative row of bits");
            Assert.That(unhelpful, Is.EqualTo(invariant));
        });
    }
}
