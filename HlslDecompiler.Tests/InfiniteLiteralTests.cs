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
}
