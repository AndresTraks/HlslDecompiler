using HlslDecompiler.DirectXShaderModel;
using NUnit.Framework;
using static HlslDecompiler.Tests.ShaderAssembler;

namespace HlslDecompiler.Tests;

// Idioms written as selects on a sign, in shapes the PC fxc does not emit: it
// nests trunc's two tests, where these multiply them, and it writes fmod(x, 1)
// in a vertex shader with sge and a mad, where this one lerps. Hand-assembled,
// so the templates for them are held to computing the same.
public class SignSelectIdiomTests
{
    private const uint X = 0x00;    // .x replicated
    private const uint Y = 0x55;    // .y replicated
    private const uint Z = 0xAA;    // .z replicated

    [Test]
    public void TruncFromTwoMultipliedSelects()
    {
        // (v >= 0 ? 0 : 1) * (-frac(x) >= 0 ? 0 : 1) + floor(x), for x = 1.5 * v:
        // one where x is negative and not whole.
        ShaderModel shader = Assemble(ShaderType.Pixel, 3, [
            Constant(0, 1.5f, 0f, 1f, 0f),
            Declaration(DeclUsage.TexCoord, RegisterType.Input, 0),
            Instruction(Opcode.Mul, Rd(0), C(0, X), V(0)),
            Instruction(Opcode.Frc, Rd(1), R(0)),
            Instruction(Opcode.Add, Rd(2), R(0), R(1, modifier: SourceModifier.Negate)),
            Instruction(Opcode.Cmp, Rd(3), V(0), C(0, Y), C(0, Z)),
            Instruction(Opcode.Cmp, Rd(4), R(1, modifier: SourceModifier.Negate), C(0, Y), C(0, Z)),
            Instruction(Opcode.Mul, Rd(3), R(3), R(4)),
            Instruction(Opcode.Add, Destination(RegisterType.ColorOut, 0), R(2), R(3)),
            Instruction(Opcode.End),
        ]);

        SelfUpdatingBranchJoinTests.AssertDecompiles(shader, """
            float4 main(float4 texcoord : TEXCOORD) : COLOR
            {
            	return trunc(1.5 * texcoord);
            }

            """);
    }

    [Test]
    public void FmodOneFromALerpBetweenSignedFractions()
    {
        // lrp o0, (x >= -x), frac(abs(x)), -frac(abs(x)), for x = 1.5 * v.
        ShaderModel shader = Assemble(ShaderType.Vertex, 3, [
            Constant(0, 1.5f, 0f, 0f, 0f),
            Declaration(DeclUsage.Position, RegisterType.Input, 0),
            Declaration(DeclUsage.Position, RegisterType.Output, 0),
            Instruction(Opcode.Mul, Rd(0), C(0, X), V(0)),
            Instruction(Opcode.Sge, Rd(1), R(0), R(0, modifier: SourceModifier.Negate)),
            Instruction(Opcode.Frc, Rd(2), R(0, modifier: SourceModifier.Abs)),
            Instruction(Opcode.Lrp, Od(0), R(1), R(2), R(2, modifier: SourceModifier.Negate)),
            Instruction(Opcode.End),
        ]);

        SelfUpdatingBranchJoinTests.AssertDecompiles(shader, """
            float4 main(float4 position : POSITION) : POSITION
            {
            	return fmod(1.5 * position, 1);
            }

            """);
    }
}
