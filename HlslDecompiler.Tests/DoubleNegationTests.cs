using HlslDecompiler.DirectXShaderModel;
using HlslDecompiler.Hlsl;
using HlslDecompiler.Hlsl.TemplateMatch;
using NUnit.Framework;
using static HlslDecompiler.Tests.ShaderAssembler;

namespace HlslDecompiler.Tests;

/// <summary>
/// `Negate(Negate(x))` is x, and unwrapping it only once leaves the value with its
/// sign flipped. The bracket of the same shape, a vector operand tested on its
/// first lane alone, is in <see cref="VectorOperandBracketTests"/>.
/// </summary>
public class DoubleNegationTests
{
    [Test]
    public void DoubleNegationReducesToTheValue()
    {
        var value = new ConstantNode(7);
        var node = new NegateOperation(new NegateOperation(value));
        var template = new NegateNegateTemplate();

        Assert.That(template.Match(node), Is.True);
        Assert.That(template.Reduce(node), Is.SameAs(value));
    }

    // A multiply by a def'd -1 is one negation and the source modifier reading it
    // is the other, so the two of them give the value back unchanged.
    [Test]
    public void ADoubleNegationKeepsTheSign()
    {
        ShaderModel shader = Assemble(ShaderType.Pixel, 3, [
            Declaration(DeclUsage.TexCoord, RegisterType.Input, 0),
            Constant(0, -1f, 0f, 0f, 0f),
            Instruction(Opcode.Mul, Rd(0, 0x1), V(0, 0x00), C(0, 0x00)),
            Instruction(Opcode.Mov, Destination(RegisterType.ColorOut, 0),
                R(0, 0x00, SourceModifier.Negate)),
            Instruction(Opcode.End),
        ]);

        Assert.That(WriteHlslAst(shader), Is.EqualTo("""
            float4 main(float4 texcoord : TEXCOORD) : COLOR
            {
            	return texcoord.x;
            }

            """));
    }
}
