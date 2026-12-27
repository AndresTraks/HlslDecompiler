using HlslDecompiler.DirectXShaderModel;

namespace HlslDecompiler.Hlsl.TemplateMatch;

/// <summary>
/// Recovers firstbithigh from `31 - instruction` plus the select fxc adds to map
/// "no bit" (0xffffffff) back to -1. The parser writes the instruction as
/// `31 - firstbithigh(x)`, so the match is `31 - (31 - firstbithigh(x))` under the
/// guard. Unsigned tests x != 0; signed tests the instruction's result == -1.
/// Not matched when the subtraction sits in a variable over a structured load:
/// TempResolver refuses to resolve loads.
/// </summary>
public class FirstBitHighTemplate : NodeTemplate<MoveConditionalOperation>
{
    public override bool Match(HlslTreeNode node)
    {
        return node is MoveConditionalOperation select && TryReduce(select) != null;
    }

    public override HlslTreeNode Reduce(MoveConditionalOperation node)
    {
        return TryReduce(node);
    }

    private static HlslTreeNode TryReduce(MoveConditionalOperation select)
    {
        // Signed: `instruction == -1 ? -1 : 31 - instruction`, one instruction node.
        if (ConstantMatcher.IsNegativeOne(select.Source1)
            && Position(select.Source2) is FirstBitHighOperation signedHigh
            && select.Condition is ComparisonNode { Comparison: IfComparison.EQ } test
            && ConstantMatcher.IsNegativeOne(test.Right)
            && ReferenceEquals(Instruction(test.Left), signedHigh))
        {
            return new FirstBitHighOperation(signedHigh.Value, signedHigh.IsUnsigned);
        }

        // Signed, converted before the select: fxc takes both arms to float, so -1
        // is (float)0xffffffff and the position a utof.
        if (select.Source1 is ConstantNode { Value: 4294967296f }
            && select.Source2 is ConvertOperation { SourceUnsigned: true } convert
            && Position(convert.Value) is FirstBitHighOperation convertedHigh
            && select.Condition is ComparisonNode { Comparison: IfComparison.EQ } convertedTest
            && ConstantMatcher.IsNegativeOne(convertedTest.Right)
            && ReferenceEquals(Instruction(convertedTest.Left), convertedHigh))
        {
            return new ConvertOperation(
                new FirstBitHighOperation(convertedHigh.Value, convertedHigh.IsUnsigned), convert.TargetType)
            {
                SourceUnsigned = true,
            };
        }

        // Unsigned, converted before the select, as a uint or an int.
        if (select.Source1 is ConvertOperation { TargetType: "float", SourceUnsigned: bool } unsignedConvert
            && select.Source2 is ConstantNode unconvertedNone && unconvertedNone.Value == None(unsignedConvert)
            && Position(unsignedConvert.Value) is FirstBitHighOperation { IsUnsigned: true } convertedUnsigned
            && TestsNonZero(select.Condition, convertedUnsigned.Value))
        {
            return new ConvertOperation(
                new FirstBitHighOperation(convertedUnsigned.Value, isUnsigned: true), unsignedConvert.TargetType)
            {
                SourceUnsigned = unsignedConvert.SourceUnsigned,
            };
        }

        // Converted and scaled before the select: fxc folds the scale into the
        // converted -1 (`x ? (float)(31 - instruction) * 0.03125 : 134217728`).
        // Signed, a scale by lane (`float2(0.03125, 3) * (float)firstbithigh(v)`).
        // Converted signed, `int hi = firstbithigh(m); hi / 31.0`, the -1 is -1.0.
        if (select.Source1 is MultiplyOperation scaledUnsigned
            && Scaled(scaledUnsigned, out ConvertOperation scaledConvert, out float unsignedScale)
            && select.Source2 is ConstantNode unsignedNone && unsignedNone.Value == None(scaledConvert) * unsignedScale
            && Position(scaledConvert.Value) is FirstBitHighOperation { IsUnsigned: true } scaledHigh
            && TestsNonZero(select.Condition, scaledHigh.Value))
        {
            return new MultiplyOperation(
                new ConvertOperation(new FirstBitHighOperation(scaledHigh.Value, isUnsigned: true), scaledConvert.TargetType)
                {
                    SourceUnsigned = scaledConvert.SourceUnsigned,
                },
                new ConstantNode(unsignedScale));
        }
        if (select.Source2 is MultiplyOperation scaledSigned
            && Scaled(scaledSigned, out ConvertOperation signedConvert, out float signedScale)
            && select.Source1 is ConstantNode signedNone && signedNone.Value == 4294967296f * signedScale
            && Position(signedConvert.Value) is FirstBitHighOperation signedScaledHigh
            && select.Condition is ComparisonNode { Comparison: IfComparison.EQ } scaledTest
            && ConstantMatcher.IsNegativeOne(scaledTest.Right)
            && ReferenceEquals(Instruction(scaledTest.Left), signedScaledHigh))
        {
            return new MultiplyOperation(
                new ConvertOperation(
                    new FirstBitHighOperation(signedScaledHigh.Value, signedScaledHigh.IsUnsigned), signedConvert.TargetType)
                {
                    SourceUnsigned = true,
                },
                new ConstantNode(signedScale));
        }

        // Shifted before the select: fxc distributes `firstbithigh(x) << k` into
        // `(31 << k) - (instruction << k)`, the none -1 << k.
        if (ShiftedPosition(select.Source1, out int unsignedShift) is FirstBitHighOperation { IsUnsigned: true } shiftedUnsigned
            && select.Source2 is ConstantNode { IntegerValue: int unsignedShiftedNone }
            && unsignedShiftedNone == -1 << unsignedShift
            && TestsNonZero(select.Condition, shiftedUnsigned.Value))
        {
            return new ShiftLeftOperation(
                new FirstBitHighOperation(shiftedUnsigned.Value, isUnsigned: true), new ConstantNode(unsignedShift));
        }
        if (ShiftedPosition(select.Source2, out int signedShift) is FirstBitHighOperation shiftedSigned
            && select.Source1 is ConstantNode { IntegerValue: int signedShiftedNone }
            && signedShiftedNone == -1 << signedShift
            && select.Condition is ComparisonNode { Comparison: IfComparison.EQ } shiftedTest
            && ConstantMatcher.IsNegativeOne(shiftedTest.Right)
            && ReferenceEquals(Instruction(shiftedTest.Left), shiftedSigned))
        {
            return new ShiftLeftOperation(
                new FirstBitHighOperation(shiftedSigned.Value, shiftedSigned.IsUnsigned), new ConstantNode(signedShift));
        }

        // Unsigned: `x ? 31 - instruction : -1`.
        if (ConstantMatcher.IsNegativeOne(select.Source2)
            && Position(select.Source1) is FirstBitHighOperation { IsUnsigned: true } unsignedHigh
            && TestsNonZero(select.Condition, unsignedHigh.Value))
        {
            return new FirstBitHighOperation(unsignedHigh.Value, isUnsigned: true);
        }

        // Unsigned, under the source's own guard with another fallback: fxc merges
        // its guard into `x ? firstbithigh(x) : 0`, and where x is not zero the arm
        // is the function's answer.
        if (Position(select.Source1) is FirstBitHighOperation { IsUnsigned: true } guardedHigh
            && TestsNonZero(select.Condition, guardedHigh.Value))
        {
            return new MoveConditionalOperation(select.Condition,
                new FirstBitHighOperation(guardedHigh.Value, isUnsigned: true), select.Source2);
        }

        return null;
    }

    private static bool TestsNonZero(HlslTreeNode condition, HlslTreeNode value)
    {
        if (condition is ComparisonNode { Comparison: IfComparison.NE } test
            && ConstantMatcher.IsZero(test.Right))
        {
            condition = test.Left;
        }
        return NodeGrouper.AreNodesEquivalent(condition, value);
    }

    /// <summary>A conversion times a constant, either way round.</summary>
    private static bool Scaled(MultiplyOperation multiply, out ConvertOperation convert, out float scale)
    {
        (convert, scale) = (multiply.Factor1, multiply.Factor2) switch
        {
            (ConvertOperation { TargetType: "float", SourceUnsigned: bool } c, ConstantNode k) => (c, k.Value),
            (ConstantNode k, ConvertOperation { TargetType: "float", SourceUnsigned: bool } c) => (c, k.Value),
            _ => (null, 0),
        };
        return convert != null;
    }

    /// <summary>"No bit", 0xffffffff, as the conversion makes it a float.</summary>
    private static float None(ConvertOperation convert)
    {
        return convert.SourceUnsigned == true ? 4294967296f : -1f;
    }

    /// <summary>`31 - instruction`: the function's answer.</summary>
    private static FirstBitHighOperation Position(HlslTreeNode node)
    {
        return node is SubtractOperation { Minuend: ConstantNode { Value: 31 } } subtract
            ? Instruction(subtract.Subtrahend)
            : null;
    }

    /// <summary>`(31 << k) - (instruction << k)`: the answer shifted left by k.</summary>
    private static FirstBitHighOperation ShiftedPosition(HlslTreeNode node, out int shift)
    {
        shift = 0;
        if (node is SubtractOperation { Minuend: ConstantNode { IntegerValue: int top } } subtract
            && subtract.Subtrahend is ShiftLeftOperation { Amount: ConstantNode { IntegerValue: int amount } } shifted
            && amount is > 0 and < 31
            && top == 31 << amount
            && Instruction(shifted.Value) is FirstBitHighOperation high)
        {
            shift = amount;
            return high;
        }
        return null;
    }

    /// <summary>One firstbit_hi or firstbit_shi, as the parser writes it.</summary>
    private static FirstBitHighOperation Instruction(HlslTreeNode node)
    {
        return node is SubtractOperation { Minuend: ConstantNode { Value: 31 } } subtract
            && subtract.Subtrahend is FirstBitHighOperation high
            ? high
            : null;
    }
}
