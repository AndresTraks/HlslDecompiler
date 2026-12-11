using HlslDecompiler.DirectXShaderModel;
using NUnit.Framework;
using System.Collections.Generic;
using static HlslDecompiler.Tests.ShaderAssembler;

namespace HlslDecompiler.Tests.Interpreter;

// HLSL's min and max return the other operand when one of theirs is NaN, and NaN
// only when both are, where .NET's Math.Min and Math.Max propagate it. A trial that
// makes one operand NaN otherwise differs between a shader and its recompilation
// for a reason that is the machine's and not the decompiler's.
[TestFixture]
public class MinMaxNaNTests
{
    private static float Run(Opcode opcode, float first, float second)
    {
        ShaderModel shader = Assemble(ShaderType.Vertex, 3, [
            Constant(0, first, second, 0f, 0f),
            Declaration(DeclUsage.Position, RegisterType.Output, 0),
            Instruction(opcode, Destination(RegisterType.Output, 0), C(0, 0x00), C(0, 0x55)),
            Instruction(Opcode.End),
        ]);
        return D3D9Machine.Run(shader, 0)["POSITION"][0];
    }

    [TestCase(Opcode.Min)]
    [TestCase(Opcode.Max)]
    public void TakesTheOtherOperandOfAShaderModel3NaN(Opcode opcode)
    {
        Assert.Multiple(() =>
        {
            Assert.That(Run(opcode, float.NaN, 2f), Is.EqualTo(2f), "a NaN first");
            Assert.That(Run(opcode, 2f, float.NaN), Is.EqualTo(2f), "a NaN second");
            Assert.That(Run(opcode, float.NaN, float.NaN), Is.NaN, "both NaN");
        });
    }

    [TestCase(Opcode.Min, 1f)]
    [TestCase(Opcode.Max, 3f)]
    public void StillOrdersTwoNumbers(Opcode opcode, float expected)
    {
        Assert.That(Run(opcode, 1f, 3f), Is.EqualTo(expected));
    }

    private static float RunDxbc(D3D10Opcode opcode, uint first, uint second)
    {
        ShaderModel shader = DxbcShaderAssembler.Assemble(ShaderType.Compute, 5, 0, [
            DxbcShaderAssembler.Declaration(D3D10Opcode.DclUnorderedAccessViewStructured,
                DxbcShaderAssembler.Register(OperandType.UnorderedAccessView, 0), 16),
            DxbcShaderAssembler.Declaration(D3D10Opcode.DclTemps, 2),
            DxbcShaderAssembler.Declaration(D3D10Opcode.DclThreadGroup, 1, 1, 1),
            DxbcShaderAssembler.Instruction(D3D10Opcode.Mov,
                DxbcShaderAssembler.Destination(OperandType.Temp, 0),
                DxbcShaderAssembler.Immediate(first, second, 0, 0)),
            DxbcShaderAssembler.Instruction(opcode,
                DxbcShaderAssembler.Destination(OperandType.Temp, 1, 0x1),
                DxbcShaderAssembler.Component(OperandType.Temp, 0, 0),
                DxbcShaderAssembler.Component(OperandType.Temp, 0, 1)),
            DxbcShaderAssembler.Instruction(D3D10Opcode.StoreStructured,
                DxbcShaderAssembler.Destination(OperandType.UnorderedAccessView, 0),
                DxbcShaderAssembler.Immediate(0), DxbcShaderAssembler.Immediate(0),
                DxbcShaderAssembler.Source(OperandType.Temp, 1)),
            DxbcShaderAssembler.Instruction(D3D10Opcode.Ret),
        ]);
        Dictionary<string, float[]> results = D3D10Machine.Run(shader, 0);
        return results["STORE0[0][0]"][0];
    }

    // The same rule, on the instructions whose specification is the one that states
    // it: shader model 4's min and max are documented to give the other source.
    [TestCase(D3D10Opcode.Min)]
    [TestCase(D3D10Opcode.Max)]
    public void TakesTheOtherOperandOfAShaderModel5NaN(D3D10Opcode opcode)
    {
        const uint Nan = 0x7FC00000;
        const uint Two = 0x40000000;

        Assert.Multiple(() =>
        {
            Assert.That(RunDxbc(opcode, Nan, Two), Is.EqualTo(2f), "a NaN first");
            Assert.That(RunDxbc(opcode, Two, Nan), Is.EqualTo(2f), "a NaN second");
            Assert.That(RunDxbc(opcode, Nan, Nan), Is.NaN, "both NaN");
        });
    }
}
