using HlslDecompiler.DirectXShaderModel;
using NUnit.Framework;
using static HlslDecompiler.Tests.ShaderAssembler;

namespace HlslDecompiler.Tests;

// Vertex shader model 3 spells `x == 0` as `-abs(x) >= abs(x)`. A branch can
// read the absolute value straight from the input, where the two operands are
// separate nodes the template compares by equivalence, not by reference.
public class AbsoluteEqualityTests
{
    private const uint X = 0x00;    // .x replicated
    private const uint Y = 0x55;    // .y replicated

    [Test]
    public void BranchOnDirectAbsoluteEquality()
    {
        ShaderModel shader = Assemble(ShaderType.Vertex, 3, [
            Constant(0, 1f, 2f, 3f, 4f),
            Declaration(DeclUsage.Position, RegisterType.Input, 0),
            Declaration(DeclUsage.Position, RegisterType.Output, 0),
            // if_ge -v0_abs.x, v0_abs.x
            Instruction(Opcode.IfC, IfComparison.GE,
                V(0, X, SourceModifier.AbsAndNegate), V(0, X, SourceModifier.Abs)),
            Instruction(Opcode.Mov, Od(0, 0x1), C(0, X)),
            Instruction(Opcode.Else),
            Instruction(Opcode.Mov, Od(0, 0x1), C(0, Y)),
            Instruction(Opcode.Endif),
            Instruction(Opcode.Mov, Od(0, 0xE), C(0)),
            Instruction(Opcode.End),
        ]);

        SelfUpdatingBranchJoinTests.AssertDecompiles(shader, """
            float4 main(float4 position : POSITION) : POSITION
            {
            	float t0;
            	if (position.x == 0) {
            		t0 = 1;
            	} else {
            		t0 = 2;
            	}
            	return float4(t0, 2, 3, 4);
            }

            """);
    }
}
