using HlslDecompiler.DirectXShaderModel;
using NUnit.Framework;
using static HlslDecompiler.Tests.ShaderAssembler;

namespace HlslDecompiler.Tests;

// Vertex shader model 3 spells `x == 0` as `-abs(x) >= abs(x)`. A branch can
// read the absolute value straight from the input, where the two operands are
// separate nodes the template compares by equivalence, not by reference.
// The interpreter never feeds a zero input, so only a computed x makes the
// equivalence check reach the true side of the comparison.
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

    [Test]
    public void SelectAndBranchOnAbsoluteOfAComputedValue()
    {
        ShaderModel shader = Assemble(ShaderType.Vertex, 3, [
            Constant(0, 0f, 1f, 2f, 3f),
            Declaration(DeclUsage.Position, RegisterType.Input, 0),
            Declaration(DeclUsage.Position, RegisterType.Output, 0),
            // max r0.x, v0.x, c0.x: zero for every negative input
            Instruction(Opcode.Max, Rd(0, 0x1), V(0, X), C(0, X)),
            Instruction(Opcode.Abs, Rd(1, 0x1), R(0, X)),
            // sge r2.x, -r1.x, r1.x
            Instruction(Opcode.Sge, Rd(2, 0x1),
                R(1, X, SourceModifier.Negate), R(1, X)),
            // if_ge -r1.x, r1.x
            Instruction(Opcode.IfC, IfComparison.GE,
                R(1, X, SourceModifier.Negate), R(1, X)),
            Instruction(Opcode.Mov, Od(0, 0x2), C(0, Y)),
            Instruction(Opcode.Else),
            Instruction(Opcode.Mov, Od(0, 0x2), C(0, 0xAA)),
            Instruction(Opcode.Endif),
            Instruction(Opcode.Mov, Od(0, 0x1), R(2, X)),
            Instruction(Opcode.Mov, Od(0, 0xC), C(0)),
            Instruction(Opcode.End),
        ]);

        SelfUpdatingBranchJoinTests.AssertDecompiles(shader, """
            float4 main(float4 position : POSITION) : POSITION
            {
            	float t0 = max(position.x, 0);
            	float t1 = t0 == 0 ? 1.0 : 0;
            	float t2;
            	if (t0 == 0) {
            		t2 = 1;
            	} else {
            		t2 = 2;
            	}
            	return float4(t1, t2, 2, 3);
            }

            """);
    }
}
