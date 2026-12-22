using HlslDecompiler.Hlsl;
using NUnit.Framework;
using System.IO;

namespace HlslDecompiler.Tests;

// Selects on one condition are the if/else fxc flattened; written back as an
// if/else, fxc lays out their arms as the original did.
public class SelectRunWriterTests
{
    private static string Rewrite(params string[] lines)
    {
        var text = new StringWriter { NewLine = "\n" };
        var writer = new SelectRunWriter(text) { NewLine = "\n" };
        foreach (string line in lines)
        {
            writer.WriteLine(line);
        }
        writer.Flush();
        return text.ToString();
    }

    [Test]
    public void SelectsOnOneConditionBecomeOneIfElse()
    {
        Assert.That(Rewrite(
                "\tfloat3 t9 = t8 < t7 ? cross(t2, t0) : t4;",
                "\tfloat3 t10 = t8 < t7 ? t2 : cross(t4, t0);",
                "\treturn t9 + t10;"),
            Is.EqualTo(
                "\tfloat3 t9;\n" +
                "\tfloat3 t10;\n" +
                "\tif (t8 < t7) {\n" +
                "\t\tt9 = cross(t2, t0);\n" +
                "\t\tt10 = t2;\n" +
                "\t} else {\n" +
                "\t\tt9 = t4;\n" +
                "\t\tt10 = cross(t4, t0);\n" +
                "\t}\n" +
                "\treturn t9 + t10;\n"));
    }

    // Under an if, an arm runs in non-uniform control flow, where an implicit
    // derivative is undefined.
    [TestCase("t.Sample(s, uv)")]
    [TestCase("ddx(uv.x)")]
    [TestCase("WaveActiveSum(uv.x)")]
    public void ArmsNeedingUniformFlowStaySelects(string arm)
    {
        string[] lines =
        [
            $"\tfloat t1 = c ? {arm} : 0;",
            "\tfloat t2 = c ? 1 : 2;",
        ];
        Assert.That(Rewrite(lines), Is.EqualTo(string.Join("\n", lines) + "\n"));
    }

    // Declared first, a select reading another would read it unassigned.
    [Test]
    public void SelectReadingAnEarlierOneStaysAfterIt()
    {
        string[] lines =
        [
            "\tfloat4 t0 = c ? a : p;",
            "\tfloat4 t1 = c ? b : 2 * t0;",
        ];
        Assert.That(Rewrite(lines), Is.EqualTo(string.Join("\n", lines) + "\n"));
    }

    [Test]
    public void SelectsOnDifferentConditionsStaySelects()
    {
        string[] lines =
        [
            "\tfloat t1 = c ? a : b;",
            "\tfloat t2 = d ? a : b;",
        ];
        Assert.That(Rewrite(lines), Is.EqualTo(string.Join("\n", lines) + "\n"));
    }

    // A side keeping a variable's own value assigns nothing: a binary search's
    // `if (c) lo = mid + 1; else hi = mid;`.
    [Test]
    public void ReassignmentsKeepingTheirValueAreLeftOut()
    {
        Assert.That(Rewrite(
                "\t\tt2 = t4 < t0 ? t3 + 1 : t2;",
                "\t\tt1 = t4 < t0 ? t1 : t3;"),
            Is.EqualTo(
                "\t\tif (t4 < t0) {\n" +
                "\t\t\tt2 = t3 + 1;\n" +
                "\t\t} else {\n" +
                "\t\t\tt1 = t3;\n" +
                "\t\t}\n"));
    }

    // An arm adding to its variable is written as one, where the rest binds
    // tighter than the +; a select operand's parentheses go.
    [Test]
    public void ArmsAddingToTheirVariableAreCompound()
    {
        Assert.That(Rewrite(
                "\tt0 = c ? t0 + t3 * 2 : t0;",
                "\tt1 = c ? t1 + 1 : t1;",
                "\tt2 = c ? t2 - t3 : t2;",
                "\tt4 = c ? t4 + a < b : t4;",
                "\tt5 = c ? (d ? 1 : 0) : t5;"),
            Is.EqualTo(
                "\tif (c) {\n" +
                "\t\tt0 += t3 * 2;\n" +
                "\t\tt1++;\n" +
                "\t\tt2 -= t3;\n" +
                "\t\tt4 = t4 + a < b;\n" +
                "\t\tt5 = d ? 1 : 0;\n" +
                "\t}\n"));
    }

    // Only the else side assigning would need the condition negated.
    [Test]
    public void ReassignmentsOnlyOnTheElseSideStaySelects()
    {
        string[] lines =
        [
            "\tt1 = c ? t1 : a;",
            "\tt2 = c ? t2 : b;",
        ];
        Assert.That(Rewrite(lines), Is.EqualTo(string.Join("\n", lines) + "\n"));
    }
}
