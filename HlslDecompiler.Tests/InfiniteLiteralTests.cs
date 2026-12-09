using System.IO;
using HlslDecompiler.DirectXShaderModel;
using HlslDecompiler.Hlsl;
using NUnit.Framework;
using static HlslDecompiler.Tests.ShaderAssembler;

namespace HlslDecompiler.Tests;

// .NET spells an infinity Infinity, which no compiler reads.
public class InfiniteLiteralTests
{
    [Test]
    public void TheInstructionWriterSpellsAnInfinityAsTheCompilersReadIt()
    {
        ShaderModel shader = Assemble(ShaderType.Pixel, 3, [
            Constant(0, float.NegativeInfinity, float.PositiveInfinity, 1f, 2f),
            Declaration(DeclUsage.TexCoord, RegisterType.Input, 0),
            Instruction(Opcode.Mul, Rd(0, 0x1), V(0, 0x00), C(0, 0x00)),
            Instruction(Opcode.Mul, Rd(0, 0xE), V(0), C(0)),
            Instruction(Opcode.Mov, Destination(RegisterType.ColorOut, 0), R(0)),
            Instruction(Opcode.End),
        ]);

        var text = new StringWriter();
        new HlslSimpleWriter(shader).Write(text);

        Assert.That(text.ToString(), Does.Contain("r0.x = texcoord.x * -1.#INF;")
            .And.Contain("r0.yzw = texcoord.yzw * float3(1.#INF, 1, 2);"));
    }

    // A def read by a relative index is written as a static array.
    [Test]
    public void AConstantArraySpellsAnInfinityAsTheCompilersReadIt()
    {
        ShaderModel shader = Assemble(ShaderType.Vertex, 3, [
            Constant(0, float.NegativeInfinity, float.PositiveInfinity, 1f, 2f),
            Constant(1, 3f, 4f, 5f, 6f),
            Declaration(DeclUsage.Position, RegisterType.Input, 0),
            Declaration(DeclUsage.Position, RegisterType.Output, 0),
            Instruction(Opcode.MovA, Destination(RegisterType.Addr, 0, 0x1), V(0, 0x00)),
            Instruction(Opcode.Mov, Destination(RegisterType.Output, 0), C(0) | RelativeAddressing,
                Source(RegisterType.Addr, 0, swizzle: 0x00)),
            Instruction(Opcode.End),
        ]);

        Assert.That(WriteHlslAst(shader), Does.Contain("float4(-1.#INF, 1.#INF, 1, 2),"));
        Assert.That(WriteHlsl(shader), Does.Contain("float4(-1.#INF, 1.#INF, 1, 2),"));
    }

    private const uint RelativeAddressing = 1u << 13;
}
