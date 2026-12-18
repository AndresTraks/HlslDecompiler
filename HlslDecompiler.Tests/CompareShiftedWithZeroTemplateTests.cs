using HlslDecompiler.DirectXShaderModel;
using HlslDecompiler.Hlsl;
using HlslDecompiler.Hlsl.TemplateMatch;
using NUnit.Framework;
using static HlslDecompiler.Tests.ShaderAssembler;

namespace HlslDecompiler.Tests;

/// <summary>
/// <see cref="CompareShiftedWithZeroTemplate"/>: `x - c op 0` is `x op c`,
/// `x + c op 0` is `x op -c`, and `c - x op 0` reverses the comparison.
/// </summary>
[TestFixture]
public class CompareShiftedWithZeroTemplateTests
{
    private const uint X = 0x00;    // .x replicated
    private const uint Y = 0x55;    // .y replicated
    private const uint Z = 0xAA;    // .z replicated

    private static HlslTreeNode Value() => new NegateOperation(new ConstantNode(7f));

    private static ComparisonNode Compare(HlslTreeNode left, IfComparison comparison,
        bool isInteger = false, bool isUnsigned = false)
    {
        return new ComparisonNode(left, new ConstantNode(0), comparison, isInteger, isUnsigned);
    }

    [Test]
    public void ReducesSubtractedConstantAgainstZero()
    {
        HlslTreeNode value = Value();
        var offset = new ConstantNode(1f);
        var node = Compare(new SubtractOperation(value, offset), IfComparison.EQ);
        var template = new CompareShiftedWithZeroTemplate();

        Assert.That(template.Match(node), Is.True);

        var reduced = template.Reduce(node) as ComparisonNode;
        Assert.Multiple(() =>
        {
            Assert.That(reduced.Left, Is.SameAs(value));
            Assert.That(reduced.Right, Is.SameAs(offset));
            Assert.That(reduced.Comparison, Is.EqualTo(IfComparison.EQ));
        });
    }

    [TestCase(IfComparison.GT, IfComparison.GT)]
    [TestCase(IfComparison.GE, IfComparison.GE)]
    [TestCase(IfComparison.LT, IfComparison.LT)]
    [TestCase(IfComparison.LE, IfComparison.LE)]
    [TestCase(IfComparison.NE, IfComparison.NE)]
    public void KeepsTheComparisonForSubtraction(IfComparison comparison, IfComparison expected)
    {
        var node = Compare(
            new SubtractOperation(Value(), new ConstantNode(1f)), comparison);
        var template = new CompareShiftedWithZeroTemplate();

        Assert.That(template.Match(node), Is.True);
        Assert.That(((ComparisonNode)template.Reduce(node)).Comparison, Is.EqualTo(expected));
    }

    [Test]
    public void ReducesAddedConstantToTheNegatedConstant()
    {
        HlslTreeNode value = Value();
        var node = Compare(new AddOperation(value, new ConstantNode(3f)), IfComparison.GE);
        var template = new CompareShiftedWithZeroTemplate();

        Assert.That(template.Match(node), Is.True);

        var reduced = template.Reduce(node) as ComparisonNode;
        Assert.Multiple(() =>
        {
            Assert.That(reduced.Left, Is.SameAs(value));
            Assert.That(reduced.Right, Is.InstanceOf<ConstantNode>());
            Assert.That(((ConstantNode)reduced.Right).Value, Is.EqualTo(-3f));
            Assert.That(reduced.Comparison, Is.EqualTo(IfComparison.GE));
        });
    }

    [Test]
    public void ReducesTheConstantOnTheLeftOfAddition()
    {
        HlslTreeNode value = Value();
        var node = Compare(new AddOperation(new ConstantNode(3f), value), IfComparison.EQ);
        var template = new CompareShiftedWithZeroTemplate();

        Assert.That(template.Match(node), Is.True);

        var reduced = template.Reduce(node) as ComparisonNode;
        Assert.Multiple(() =>
        {
            Assert.That(reduced.Left, Is.SameAs(value));
            Assert.That(((ConstantNode)reduced.Right).Value, Is.EqualTo(-3f));
            Assert.That(reduced.Comparison, Is.EqualTo(IfComparison.EQ));
        });
    }

    [TestCase(IfComparison.GT, IfComparison.LT)]
    [TestCase(IfComparison.GE, IfComparison.LE)]
    [TestCase(IfComparison.LT, IfComparison.GT)]
    [TestCase(IfComparison.LE, IfComparison.GE)]
    [TestCase(IfComparison.EQ, IfComparison.EQ)]
    [TestCase(IfComparison.NE, IfComparison.NE)]
    public void ReversesTheComparisonForConstantMinusValue(
        IfComparison comparison, IfComparison expected)
    {
        HlslTreeNode value = Value();
        var node = Compare(new SubtractOperation(new ConstantNode(1f), value), comparison);
        var template = new CompareShiftedWithZeroTemplate();

        Assert.That(template.Match(node), Is.True);

        var reduced = template.Reduce(node) as ComparisonNode;
        Assert.Multiple(() =>
        {
            Assert.That(reduced.Left, Is.SameAs(value));
            Assert.That(((ConstantNode)reduced.Right).Value, Is.EqualTo(1f));
            Assert.That(reduced.Comparison, Is.EqualTo(expected));
        });
    }

    [Test]
    public void KeepsIntegerEqualityAndItsFlags()
    {
        var node = Compare(
            new AddOperation(Value(), new ConstantNode(1)), IfComparison.EQ,
            isInteger: true, isUnsigned: true);
        var template = new CompareShiftedWithZeroTemplate();

        Assert.That(template.Match(node), Is.True);

        var reduced = template.Reduce(node) as ComparisonNode;
        Assert.Multiple(() =>
        {
            Assert.That(reduced.IsInteger, Is.True);
            Assert.That(reduced.IsUnsigned, Is.True);
        });
    }

    [Test]
    public void KeepsExactIntegerConstantsWhenNegated()
    {
        // 16777217 is not representable as a float, but IntegerValue is exact.
        var offset = new ConstantNode(16777217);
        var node = Compare(
            new AddOperation(Value(), offset), IfComparison.EQ, isInteger: true);
        var template = new CompareShiftedWithZeroTemplate();

        Assert.That(template.Match(node), Is.True);

        var reduced = (ComparisonNode)template.Reduce(node);
        Assert.That(((ConstantNode)reduced.Right).IntegerValue, Is.EqualTo(-16777217));
    }

    [TestCase(IfComparison.GT)]
    [TestCase(IfComparison.GE)]
    [TestCase(IfComparison.LT)]
    [TestCase(IfComparison.LE)]
    public void LeavesIntegerOrderingComparisonsAlone(IfComparison comparison)
    {
        var node = Compare(
            new SubtractOperation(Value(), new ConstantNode(1)), comparison,
            isInteger: true, isUnsigned: true);

        Assert.That(new CompareShiftedWithZeroTemplate().Match(node), Is.False);
    }

    [Test]
    public void LeavesTheComparisonsThatFormASignMaskAlone()
    {
        HlslTreeNode tested = new SubtractOperation(Value(), new ConstantNode(1f));
        ComparisonNode negative = Compare(tested, IfComparison.LT);
        ComparisonNode positive = Compare(tested, IfComparison.GT);
        _ = new SubtractOperation(positive, negative);
        var template = new CompareShiftedWithZeroTemplate();

        Assert.Multiple(() =>
        {
            Assert.That(template.Match(negative), Is.False);
            Assert.That(template.Match(positive), Is.False);
        });
    }

    [Test]
    public void LeavesASignMaskPairBeforeItBecomesASubtractionAlone()
    {
        HlslTreeNode tested = new SubtractOperation(Value(), new ConstantNode(1f));
        ComparisonNode negative = Compare(tested, IfComparison.LT);
        ComparisonNode positive = Compare(tested, IfComparison.GT);
        _ = new AddOperation(positive, new NegateOperation(negative));
        var template = new CompareShiftedWithZeroTemplate();

        Assert.Multiple(() =>
        {
            Assert.That(template.Match(negative), Is.False);
            Assert.That(template.Match(positive), Is.False);
        });
    }

    [Test]
    public void PreservesABitsTest()
    {
        var node = new ComparisonNode(
            new AddOperation(Value(), new ConstantNode(1)), new ConstantNode(0),
            IfComparison.NE)
        {
            IsBitsTest = true,
        };
        var template = new CompareShiftedWithZeroTemplate();

        Assert.That(template.Match(node), Is.True);

        var reduced = template.Reduce(node) as ComparisonNode;
        Assert.That(reduced.IsBitsTest, Is.True);
    }

    [TestCase(float.PositiveInfinity)]
    [TestCase(float.NegativeInfinity)]
    [TestCase(float.NaN)]
    public void DoesNotMatchAnInfiniteOrNaNConstant(float offset)
    {
        var subtract = Compare(
            new SubtractOperation(Value(), new ConstantNode(offset)), IfComparison.EQ);
        var add = Compare(
            new AddOperation(Value(), new ConstantNode(offset)), IfComparison.EQ);

        Assert.Multiple(() =>
        {
            Assert.That(new CompareShiftedWithZeroTemplate().Match(subtract), Is.False);
            Assert.That(new CompareShiftedWithZeroTemplate().Match(add), Is.False);
        });
    }

    [Test]
    public void DoesNotMatchTwoConstants()
    {
        var subtract = Compare(
            new SubtractOperation(new ConstantNode(3f), new ConstantNode(2f)), IfComparison.EQ);

        Assert.That(new CompareShiftedWithZeroTemplate().Match(subtract), Is.False);
    }

    [Test]
    public void DoesNotMatchAComparisonNotAgainstZero()
    {
        var node = new ComparisonNode(
            new SubtractOperation(Value(), new ConstantNode(1f)), new ConstantNode(2f),
            IfComparison.EQ);

        Assert.That(new CompareShiftedWithZeroTemplate().Match(node), Is.False);
    }

    [Test]
    public void DoesNotMatchAnUnshiftedOperand()
    {
        var node = Compare(
            new MultiplyOperation(new ConstantNode(2f), Value()), IfComparison.EQ);

        Assert.That(new CompareShiftedWithZeroTemplate().Match(node), Is.False);
    }

    [Test]
    public void DecompilesABranchOnSubtractedConstantAgainstZero()
    {
        ShaderModel shader = Assemble(ShaderType.Vertex, 3, [
            Constant(0, 1f, 2f, 3f, 4f),
            Declaration(DeclUsage.Position, RegisterType.Input, 0),
            Declaration(DeclUsage.Position, RegisterType.Output, 0),
            // r0.x = position.x - 1
            Instruction(Opcode.Add, Rd(0, 0x1), V(0, X), C(0, X, SourceModifier.Negate)),
            Instruction(Opcode.Abs, Rd(1, 0x1), R(0, X)),
            // if_ge -r1.x, r1.x: position.x == 1
            Instruction(Opcode.IfC, IfComparison.GE, R(1, X, SourceModifier.Negate), R(1, X)),
            Instruction(Opcode.Mov, Od(0, 0x1), C(0, Y)),
            Instruction(Opcode.Else),
            Instruction(Opcode.Mov, Od(0, 0x1), C(0, Z)),
            Instruction(Opcode.Endif),
            Instruction(Opcode.Mov, Od(0, 0xE), C(0)),
            Instruction(Opcode.End),
        ]);

        SelfUpdatingBranchJoinTests.AssertDecompiles(shader, """
            float4 main(float4 position : POSITION) : POSITION
            {
            	float t0;
            	if (position.x == 1) {
            		t0 = 2;
            	} else {
            		t0 = 3;
            	}
            	return float4(t0, 2, 3, 4);
            }

            """);
    }

    [Test]
    public void DecompilesASelectOnSubtractedConstantAgainstZero()
    {
        ShaderModel shader = Assemble(ShaderType.Vertex, 3, [
            Constant(0, 1f, 2f, 3f, 4f),
            Declaration(DeclUsage.Position, RegisterType.Input, 0),
            Declaration(DeclUsage.Position, RegisterType.Output, 0),
            // r0.x = position.x - 1
            Instruction(Opcode.Add, Rd(0, 0x1), V(0, X), C(0, X, SourceModifier.Negate)),
            Instruction(Opcode.Abs, Rd(1, 0x1), R(0, X)),
            // sge r2.x, -r1.x, r1.x: position.x == 1 ? 1 : 0
            Instruction(Opcode.Sge, Rd(2, 0x1),
                R(1, X, SourceModifier.Negate), R(1, X)),
            Instruction(Opcode.Mov, Od(0, 0x1), R(2, X)),
            Instruction(Opcode.Mov, Od(0, 0xE), C(0)),
            Instruction(Opcode.End),
        ]);

        SelfUpdatingBranchJoinTests.AssertDecompiles(shader, """
            float4 main(float4 position : POSITION) : POSITION
            {
            	return float4(position.x == 1, 2, 3, 4);
            }

            """);
    }
}
