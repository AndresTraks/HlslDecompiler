using HlslDecompiler.DirectXShaderModel;
using HlslDecompiler.DirectXShaderModel.Xenos;
using HlslDecompiler.Tests.Interpreter;
using NUnit.Framework;
using System;

namespace HlslDecompiler.Tests;

[TestFixture]
[Category("Xenos")]
public class XenosScalarComparisonTests
{
    private const int LiteralRegister = 252;

    // One ALU instruction exported to the vertex position, with its scalar
    // operand in c252.x. The other scalar operand is irrelevant to these opcodes.
    private static uint[] Microcode(AluScalarOpcode opcode, bool negate = false)
    {
        const uint execAddress = 1;
        const uint execCount = 1;
        const uint execWord0 = execAddress | execCount << 12;
        const uint execWord1 = (uint)ControlFlowOpcode.Exec << 12;
        const uint endWord0 = 2;
        const uint endWord1 = (uint)ControlFlowOpcode.ExecEnd << 12;

        uint d0 = (uint)opcode << 26 | 1u << 15 | 1u << 20 | 62;
        uint d1 = 0x40 | (negate ? 1u << 24 : 0);
        uint d2 = LiteralRegister;
        return [
            execWord0, execWord1 | endWord0 << 16, endWord1 << 16,
            d0, d1, d2,
        ];
    }

    private static float Run(AluScalarOpcode opcode, float value, bool negate = false)
    {
        var shader = new XenosShader(ShaderType.Vertex, new ConstantTable(), Microcode(opcode, negate),
            [BitConverter.SingleToUInt32Bits(value), 0, 0, 0])
        {
            LiteralRegister = LiteralRegister,
            Config = new XenosProgramConfig { MaxRegister = 0 },
        };
        ShaderModel translated = new XenosTranslator(shader).TranslateToShaderModel();
        return D3D9Machine.Run(translated, 0)["POSITION"][0];
    }

    [TestCase(AluScalarOpcode.Sgts, -1f, 0f)]
    [TestCase(AluScalarOpcode.Sgts, 0f, 0f)]
    [TestCase(AluScalarOpcode.Sgts, 1f, 1f)]
    [TestCase(AluScalarOpcode.Seqs, -1f, 0f)]
    [TestCase(AluScalarOpcode.Seqs, 0f, 1f)]
    [TestCase(AluScalarOpcode.Seqs, 1f, 0f)]
    [TestCase(AluScalarOpcode.Snes, -1f, 1f)]
    [TestCase(AluScalarOpcode.Snes, 0f, 0f)]
    [TestCase(AluScalarOpcode.Snes, 1f, 1f)]
    public void ScalarComparisonsMatchXenos(AluScalarOpcode opcode, float value, float expected)
    {
        Assert.That(Run(opcode, value), Is.EqualTo(expected));
    }

    [TestCase(AluScalarOpcode.Sgts, 0f)]
    [TestCase(AluScalarOpcode.Seqs, 0f)]
    [TestCase(AluScalarOpcode.Snes, 1f)]
    public void ScalarComparisonsHaveOrderedNaNBehavior(AluScalarOpcode opcode, float expected)
    {
        Assert.That(Run(opcode, float.NaN), Is.EqualTo(expected));
    }

    [TestCase(AluScalarOpcode.Sgts, 1f, 0f)]
    [TestCase(AluScalarOpcode.Sgts, -1f, 1f)]
    [TestCase(AluScalarOpcode.Seqs, 0f, 1f)]
    [TestCase(AluScalarOpcode.Seqs, 1f, 0f)]
    [TestCase(AluScalarOpcode.Snes, 0f, 0f)]
    [TestCase(AluScalarOpcode.Snes, 1f, 1f)]
    public void ScalarComparisonsApplySourceNegationBeforeComparing(
        AluScalarOpcode opcode, float value, float expected)
    {
        Assert.That(Run(opcode, value, negate: true), Is.EqualTo(expected));
    }
}
