using HlslDecompiler.DirectXShaderModel;
using System;
using System.Collections.Generic;

namespace HlslDecompiler.Hlsl.TemplateMatch;

/// <summary>
/// A constant array read at a computed index in a pixel shader model 3, which
/// cannot address constants relatively: fxc tests the index against every
/// element, `cmp r5, -|i - k|, c[k], r5`, from 0 inwards. A chain of selects
/// `i == k ? c[base + k] : ...` over every element of one declared array, ending
/// in 0, is the read `array[i]`.
/// </summary>
public class ConstantArraySelectTemplate(TemplateMatcher templateMatcher) : NodeTemplate<MoveConditionalOperation>
{
    public override bool Match(HlslTreeNode node)
    {
        return node is MoveConditionalOperation select && TryReduce(select) != null;
    }

    public override HlslTreeNode Reduce(MoveConditionalOperation node)
    {
        return TryReduce(node);
    }

    private HlslTreeNode TryReduce(MoveConditionalOperation select)
    {
        if (templateMatcher.IsConstantArray == null)
        {
            return null;
        }
        HlslTreeNode index = null;
        int component = -1;
        var registers = new Dictionary<int, int>();
        HlslTreeNode node = select;
        while (node is MoveConditionalOperation level)
        {
            if (TestedElement(level.Condition) is not (HlslTreeNode tested, int element)
                || level.Source1 is not RegisterInputNode
                {
                    RegisterComponentKey: { RegisterKey: D3D9RegisterKey { Type: RegisterType.Const } key } readKey,
                }
                || registers.ContainsKey(element)
                || index != null && !NodeGrouper.AreNodesEquivalent(index, tested)
                || component != -1 && readKey.ComponentIndex != component)
            {
                return null;
            }
            index ??= tested;
            component = readKey.ComponentIndex;
            registers[element] = key.Number;
            node = level.Source2;
        }
        if (node is not ConstantNode { Value: 0 } || registers.Count < 2
            || !registers.TryGetValue(0, out int first))
        {
            return null;
        }
        for (int element = 0; element < registers.Count; element++)
        {
            if (!registers.TryGetValue(element, out int register) || register != first + element)
            {
                return null;
            }
        }
        if (!templateMatcher.IsConstantArray(first, registers.Count))
        {
            return null;
        }
        return new RelativeAddressNode(
            new RegisterComponentKey(new D3D9RegisterKey(RegisterType.Const, first), component), index);
    }

    // `i == k`, or `i - k == 0`, as (i, k) for a whole k from 0.
    private static (HlslTreeNode, int)? TestedElement(HlslTreeNode condition)
    {
        if (condition is not ComparisonNode { Comparison: IfComparison.EQ } equal)
        {
            return null;
        }
        if (equal.Right is ConstantNode right && Element(right) is int element)
        {
            if (element == 0 && equal.Left is AddOperation add)
            {
                foreach ((HlslTreeNode value, HlslTreeNode offset) in new[] { (add.Addend1, add.Addend2), (add.Addend2, add.Addend1) })
                {
                    if (offset is ConstantNode negated && Element(negated, negate: true) is int shifted)
                    {
                        return (value, shifted);
                    }
                }
            }
            return (equal.Left, element);
        }
        return null;
    }

    private static int? Element(ConstantNode constant, bool negate = false)
    {
        float value = negate ? -constant.Value : constant.Value;
        return value >= 0 && value < 256 && value == MathF.Floor(value) ? (int)value : null;
    }
}
