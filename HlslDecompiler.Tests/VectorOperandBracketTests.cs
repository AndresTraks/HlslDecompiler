using HlslDecompiler.DirectXShaderModel;
using NUnit.Framework;
using static HlslDecompiler.Tests.DxbcShaderAssembler;
using static HlslDecompiler.Tests.ShaderAssembler;
using OperandType = HlslDecompiler.DirectXShaderModel.OperandType;

namespace HlslDecompiler.Tests;

/// <summary>
/// An operand's text is bracketed on what any of its lanes is, not on what its
/// first one is: a sum in a later lane makes the vector's text a sum just as
/// surely, and `-`, `/` and `%` each write a different value when the brackets
/// are left off. Each case adds to one lane of a vector and leaves the others
/// alone, so that the first lane of the operand is not a sum and the second is.
/// </summary>
public class VectorOperandBracketTests
{
    // `a.xyz - (b.xyz + float3(0, 512, 0))`, never `a.xyz - b.xyz + float3(...)`.
    [Test]
    public void AVectorSubtractionBracketsASumInAnyLane()
    {
        ShaderModel shader = Assemble(ShaderType.Vertex, 3, [
            Declaration(DeclUsage.TexCoord, RegisterType.Input, 0),
            Declaration(DeclUsage.TexCoord, RegisterType.Input, 1, 1),
            Declaration(DeclUsage.Position, RegisterType.Output, 0),
            Constant(0, 512f, 0f, 0f, 0f),
            Instruction(Opcode.Add, Rd(0, 0x2), V(0), C(0, 0x00)),
            Instruction(Opcode.Mov, Rd(0, 0x5), V(0)),
            // o0.xyz = v1.xyz - r0.xyz, whose y lane alone subtracts a sum.
            Instruction(Opcode.Add, Od(0, 0x7), V(1), R(0, modifier: SourceModifier.Negate)),
            Instruction(Opcode.End),
        ]);

        Assert.That(WriteHlslAst(shader), Is.EqualTo("""
            struct VS_IN
            {
            	float4 texcoord : TEXCOORD;
            	float4 texcoord1 : TEXCOORD1;
            };

            float4 main(VS_IN i) : POSITION
            {
            	return i.texcoord1.xyz - (i.texcoord.xyz + float3(0, 512, 0));
            }

            """));
    }

    // A multiply by an rcp is a division, and / binds tighter than +: unbracketed,
    // the text divides the addend alone and not the sum.
    [Test]
    public void AVectorDivisionBracketsASumInAnyLane()
    {
        ShaderModel shader = Assemble(ShaderType.Pixel, 3, [
            Declaration(DeclUsage.TexCoord, RegisterType.Input, 0),
            Constant(0, 512f, 0f, 0f, 0f),
            Instruction(Opcode.Add, Rd(0, 0x2), V(0), C(0, 0x00)),
            Instruction(Opcode.Mov, Rd(0, 0x5), V(0)),
            Instruction(Opcode.Rcp, Rd(1, 0x1), V(0, 0xFF)),
            Instruction(Opcode.Mul, Destination(RegisterType.ColorOut, 0, 0x7), R(0), R(1, 0x00)),
            Instruction(Opcode.End),
        ]);

        Assert.That(WriteHlslAst(shader), Is.EqualTo("""
            float3 main(float4 texcoord : TEXCOORD) : COLOR
            {
            	return (texcoord.xyz + float3(0, 512, 0)) / texcoord.w;
            }

            """));
    }

    // udiv's remainder, which % brackets the way / does. Group-shared memory
    // stands in for a resource, which a hand-assembled shader has no reflection
    // data to name.
    [Test]
    public void AVectorModuloBracketsASumInAnyLane()
    {
        ShaderModel shader = DxbcShaderAssembler.Assemble(ShaderType.Compute, 5, 0, [
            Declaration(D3D10Opcode.DclThreadGroupSharedMemoryStructured,
                Register(OperandType.ThreadGroupSharedMemory, 0), 16, 4),
            Declaration(D3D10Opcode.DclTemps, 2),
            Declaration(D3D10Opcode.DclThreadGroup, 1, 1, 1),
            Instruction(D3D10Opcode.LdStructured, Destination(OperandType.Temp, 0),
                Immediate(0), Immediate(0), Source(OperandType.ThreadGroupSharedMemory, 0)),
            Instruction(D3D10Opcode.IAdd, Destination(OperandType.Temp, 0, 0x2),
                Source(OperandType.Temp, 0), Immediate(512)),
            // udiv null, r1.xyz, r0.xyz, r0.wwww: the remainder is the modulo.
            Instruction(D3D10Opcode.Udiv, Null(), Destination(OperandType.Temp, 1, 0x7),
                Source(OperandType.Temp, 0), Source(OperandType.Temp, 0, 0xFF)),
            Instruction(D3D10Opcode.StoreStructured,
                Destination(OperandType.ThreadGroupSharedMemory, 0, 0x7),
                Immediate(1), Immediate(0), Source(OperandType.Temp, 1)),
            Instruction(D3D10Opcode.Ret),
        ]);

        Assert.That(WriteHlslAst(shader), Is.EqualTo("""
            groupshared uint4 g0[4];

            [numthreads(1, 1, 1)]
            void main()
            {
            	uint4 t0 = g0[0];
            	g0[1].xyz = (t0.xyz + int3(0, 512, 0)) % t0.w;
            }

            """));
    }
}
