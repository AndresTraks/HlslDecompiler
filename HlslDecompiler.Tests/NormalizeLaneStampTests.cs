using HlslDecompiler.DirectXShaderModel;
using NUnit.Framework;
using static HlslDecompiler.Tests.ShaderAssembler;

namespace HlslDecompiler.Tests;

/// <summary>
/// On shader model 3 a recovered normalize's lanes take the instruction of the
/// division they replace, so they are grouped with their vector input; only
/// from one instruction that writes every lane in the normalize's order.
/// </summary>
[TestFixture]
public class NormalizeLaneStampTests
{
    private const uint X = 0x00;

    // mul r1.x and mul r1.yz each divide by the one rsq: no instruction writes
    // all three lanes, so none is stamped, and each lane read apart is still a
    // lane of the one normalize.
    [Test]
    public void LanesWrittenByTwoInstructionsAreOneNormalize()
    {
        ShaderModel shader = Assemble(ShaderType.Pixel, 3, [
            Constant(0, 0f, 1f, 2f, 3f),
            Declaration(DeclUsage.TexCoord, RegisterType.Input, 0),
            Instruction(Opcode.Dp3, Rd(0, 0x8), V(0), V(0)),
            Instruction(Opcode.Rsq, Rd(0, 0x8), R(0, 0xFF)),
            Instruction(Opcode.Mul, Rd(1, 0x1), V(0), R(0, 0xFF)),
            Instruction(Opcode.Mul, Rd(1, 0x6), V(0), R(0, 0xFF)),
            // Each lane read by its own operation, as beside separate dots.
            Instruction(Opcode.Add, Rd(2, 0x1), R(1, X), V(0, 0xFF)),
            Instruction(Opcode.Mul, Rd(2, 0x2), R(1, 0x55), V(0, 0xFF)),
            Instruction(Opcode.Mad, Rd(2, 0x4), R(1, 0xAA), V(0, 0xFF), C(0, 0x55)),
            Instruction(Opcode.Mov, Rd(2, 0x8), C(0, X)),
            Instruction(Opcode.Mov, Destination(RegisterType.ColorOut, 0), R(2)),
            Instruction(Opcode.End),
        ]);

        SelfUpdatingBranchJoinTests.AssertDecompiles(shader, """
            float4 main(float4 texcoord : TEXCOORD) : COLOR
            {
            	return float4(texcoord.w + normalize(texcoord.xyz).x, texcoord.w * normalize(texcoord.xyz).y, texcoord.w * normalize(texcoord.xyz).z + 1, 0);
            }

            """);
    }
}
