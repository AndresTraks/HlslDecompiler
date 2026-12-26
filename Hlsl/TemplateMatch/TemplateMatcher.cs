using HlslDecompiler.DirectXShaderModel;
using HlslDecompiler.Hlsl.FlowControl;
using System;
using System.Collections.Generic;
using System.Linq;

namespace HlslDecompiler.Hlsl.TemplateMatch;

public class TemplateMatcher
{
    /// <summary>
    /// Templates in the order tried at a node. The first match rewrites it and the
    /// result is reduced again from the first stage.
    /// </summary>
    private readonly IReadOnlyList<Stage> _stages;

    private sealed record Stage(string Name, IReadOnlyList<IStageTemplate> Templates);

    private interface IStageTemplate
    {
        string Name { get; }
        HlslTreeNode TryReduce(HlslTreeNode node);
    }

    private sealed class NodeStageTemplate(INodeTemplate template) : IStageTemplate
    {
        public string Name => template.GetType().Name;

        public HlslTreeNode TryReduce(HlslTreeNode node) =>
            template.Match(node) ? template.Reduce(node) : null;
    }

    private sealed class GroupStageTemplate(IGroupTemplate template) : IStageTemplate
    {
        public string Name => template.GetType().Name;

        public HlslTreeNode TryReduce(HlslTreeNode node) =>
            template.Match(node) is IGroupContext context ? template.Reduce(node, context) : null;
    }

    private static Stage NodeStage(string name, params INodeTemplate[] templates) =>
        new(name, [.. templates.Select(t => (IStageTemplate)new NodeStageTemplate(t))]);

    private static Stage GroupStage(string name, params IGroupTemplate[] templates) =>
        new(name, [.. templates.Select(t => (IStageTemplate)new GroupStageTemplate(t))]);

    private NodeGrouper _nodeGrouper;

    /// <summary>
    /// Resolves a variable (a leaf to templates) to the loop-invariant expression
    /// behind it. Null until the writer builds it.
    /// </summary>
    public TempResolver TempResolver { get; set; }

    /// <summary>
    /// Whether a float constant array of one register per element starts at the
    /// register and has that many elements. Null until the writer sets it.
    /// </summary>
    public Func<int, int, bool> IsConstantArray { get; set; }

    /// <summary>
    /// HlslAst.DoubleValues, kept up to date by rewrites.
    /// </summary>
    public ISet<HlslTreeNode> DoubleValues { get; set; }

    /// <summary>
    /// The lanes of each multiply instruction, by instruction position. Null
    /// until the writer builds it.
    /// </summary>
    public IReadOnlyDictionary<int, HashSet<HlslTreeNode>> InstructionProducts { get; set; }

    /// <summary>
    /// The statements' own values, before the finalizer: a lane among them is
    /// read whole.
    /// </summary>
    public HashSet<HlslTreeNode> StatementValues { get; set; }

    /// <summary>
    /// Whether the sum chain over these two lanes of one multiply leaves out a lane
    /// that needs the multiply anyway (`p + p.yzwx`, or `p.w` read alone), which
    /// then serves the sum too, where dots would multiply again. A chain over
    /// every lane is a dot on its own, and a lane read only by its own sum (two
    /// matrix rows in one multiply) is a dot of its own.
    /// </summary>
    public bool LeavesInstructionLanesOut(HlslTreeNode sum, HlslTreeNode product1, HlslTreeNode product2)
    {
        if (InstructionProducts == null || product1.SourceInstruction == 0
            || !HlslTreeNode.IsSameInstruction(product1, product2)
            || !InstructionProducts.TryGetValue(product1.SourceInstruction, out HashSet<HlslTreeNode> lanes))
        {
            return false;
        }
        // Up through sums and the mads adding to it, which multiply a lane again.
        HlslTreeNode top = sum;
        while (top.Outputs.Count == 1 && (top.Outputs[0] is AddOperation
            || top.Outputs[0] is MultiplyAddOperation mad && ReferenceEquals(mad.Addend, top)))
        {
            top = top.Outputs[0];
        }
        var leaves = new List<(HlslTreeNode, HlslTreeNode)>();
        var pending = new Stack<HlslTreeNode>([top]);
        while (pending.Count != 0)
        {
            switch (pending.Pop())
            {
                case AddOperation add:
                    pending.Push(add.Addend1);
                    pending.Push(add.Addend2);
                    break;
                case MultiplyAddOperation mad:
                    leaves.Add((mad.Factor1, mad.Factor2));
                    pending.Push(mad.Addend);
                    break;
                case MultiplyOperation product:
                    leaves.Add((product.Factor1, product.Factor2));
                    break;
            }
        }
        // A sum of every lane in every component is the rotations summed,
        // `p + p.yzwx + p.zwxy + p.wxyz`: a broadcast dot rounds each lane in
        // another order.
        if (KeepsEveryLaneSums && lanes.Count == 4
            && lanes.All(lane => leaves.Any(leaf => IsSameProduct(leaf, lane.Inputs[0], lane.Inputs[1]))))
        {
            return true;
        }
        return lanes.Any(lane => !leaves.Any(leaf => IsSameProduct(leaf, lane.Inputs[0], lane.Inputs[1]))
            && IsReadWhole(lane));
    }

    /// <summary>Whether a sum of every lane of a multiply stays a sum (shader model 4 on).</summary>
    public bool KeepsEveryLaneSums { get; set; }

    // Read other than by a single sum: more than once, by another operation, or as a statement's value.
    private bool IsReadWhole(HlslTreeNode lane)
    {
        return lane.Outputs.Count != 1
            || lane.Outputs[0] is not (AddOperation or MultiplyAddOperation)
            || StatementValues?.Contains(lane) == true;
    }

    private static bool IsSameProduct((HlslTreeNode, HlslTreeNode) leaf, HlslTreeNode factor1, HlslTreeNode factor2)
    {
        (HlslTreeNode a, HlslTreeNode b) = leaf;
        return NodeGrouper.AreNodesEquivalent(a, factor1) && NodeGrouper.AreNodesEquivalent(b, factor2)
            || NodeGrouper.AreNodesEquivalent(a, factor2) && NodeGrouper.AreNodesEquivalent(b, factor1);
    }

    public TemplateMatcher(NodeGrouper nodeGrouper)
    {
        _stages =
        [
            // First, so later stages see one canonical spelling of each value.
            NodeStage("Arithmetic identities",
                new AddConstantsTemplate(),
                new BitwiseConstantsTemplate(),
                new ModuloConstantsTemplate(),
                new AddNegateTemplate(),
                new AddNegativeTemplate(),
                new AddSelfTemplate(),
                new AddZeroTemplate(),
                new MoveTemplate(),
                new DoubleRejoinTemplate(),
                new MultiplyAddTemplate(),
                new MultiplyConstantsTemplate(),
                new MultiplyConstantTemplate(),
                new MultiplyNegativeOneTemplate(),
                new MultiplyNegatedTemplate(),
                new MultiplyOneTemplate(),
                new MultiplyReciprocalDivisionTemplate(),
                new MultiplyZeroTemplate(),
                new AbsoluteConstantTemplate(),
                new NegateConstantTemplate(),
                new NegateNegateTemplate(),
                new ReciprocalReciprocalSquareRootTemplate(),
                new ReciprocalSquareRootTemplate(),
                new SubtractNegateTemplate(),
                new SubtractZeroTemplate()),
            // NegateSubtractTemplate (`-(a - b)` as `b - a`) is not used; why is not recorded.

            // Before the intrinsics, which match sign, step etc. by these comparisons.
            NodeStage("Comparisons and selects",
                new SetComparisonConstantTemplate(),
                new SetComparisonSelectedTemplate(),
                new SelectConstantConditionTemplate(),
                new ConstantFieldIndexTemplate(),
                new SetComparisonTestedTemplate(),
                new CompareConstantTemplate(),
                new CompareNegativeWithZeroTemplate(),
                new CompareShiftedWithZeroTemplate(),
                new CompareAbsoluteWithZeroTemplate(),
                new CompareAbsoluteEqualityTemplate(this),
                new AddMaskTemplate(),
                new CompareSelectedConstantTemplate(),
                new ConvertSelectedConstantTemplate(),
                new ComparePositiveAndNegativeTemplate(),
                new CompareCompareTemplate(),
                new ComparisonSelectedConstantTemplate()),

            // Each matches one value; none claims another value's components.
            NodeStage("Intrinsics and idioms",
                new MaxOfPositiveAndNegativeTemplate(),
                new TrigonometricRangeReductionTemplate(),
                new CosinePolynomialTemplate(),
                new ArcCosineTemplate(),
                new ArcSineTemplate(),
                new SignedDivideTemplate(this),
                new SignTemplate(),
                new FloorTemplate(),
                new TruncateTemplate(),
                new CompareSignTruncateTemplate(),
                new SignedFloorTruncateTemplate(),
                new GuardedReciprocalTemplate(),
                new PowerTemplate(),
                new NaturalExponentialTemplate(),
                new NaturalLogarithmTemplate(),
                new ScaleIntrinsicTemplate(),
                new HyperbolicTemplate(),
                new FilterWidthTemplate(),
                new TrigonometricQuotientTemplate(),
                new LinearInterpolateTemplate(),
                new SetComparisonLerpTemplate(),
                new FloatingModuloTemplate(this),
                new FloatingModuloOneTemplate(this),
                new IsNotANumberTemplate(),
                new FloatClassTemplate(),
                new SmoothStepTemplate(),
                new StepTemplate(),
                new FirstBitHighTemplate(),
                new ShiftedFieldTemplate(),
                new ConstantArraySelectTemplate(this),
                new ShaderModel3LogicalMaskTemplate(),
                new SelectTestedTemplate(this),
                new ScaledOffsetReadTemplate(this),
                new ClampTemplate(),
                new IntegerVectorComponentTemplate()),

            // After the intrinsics, which read `slt -frc, frc` as part of a truncation.
            NodeStage("Sign tests",
                new SetComparisonSignTemplate()),

            // Last: these claim components across values (see DotProduct2Template).
            GroupStage("Vector idioms",
                new DotProduct2Template(this),
                new DotProduct3Template(this),
                new DotProduct4Template(this),
                new LengthTemplate()),
        ];
        _nodeGrouper = nodeGrouper;
    }

    /// <summary>
    /// Guards against two templates that undo each other, which the path set cannot
    /// detect since each match builds a fresh node. Far above any real expression.
    /// </summary>
    private const int ReductionLimit = 100000;

    private int _reductionsLeft;

    /// <summary>What each reduced node became, for those holding nodes from before.</summary>
    public Dictionary<HlslTreeNode, HlslTreeNode> Replacements { get; } = new(ReferenceEqualityComparer.Instance);

    /// <summary>The node a reduction left in this one's place.</summary>
    public HlslTreeNode Current(HlslTreeNode node)
    {
        var seen = HlslTreeNode.NewNodeSet();
        while (Replacements.TryGetValue(node, out HlslTreeNode replacement) && seen.Add(node))
        {
            node = replacement;
        }
        return node;
    }

    public HlslTreeNode Reduce(HlslTreeNode node)

    {
        // The memo is per call: the graph is rewritten as it reduces.
        _reductionsLeft = ReductionLimit;
        return ReduceDepthFirst(node, HlslTreeNode.NewNodeSet(),
            new Dictionary<HlslTreeNode, HlslTreeNode>(ReferenceEqualityComparer.Instance));
    }

    public bool CanGroupComponents(HlslTreeNode a, HlslTreeNode b, bool allowMatrixColumn)
    {
        return _nodeGrouper.CanGroupComponents(a, b, allowMatrixColumn);
    }

    public bool MayBeMatrixRows(params HlslTreeNode[] components)
    {
        return _nodeGrouper.MayBeMatrixRows(components);
    }

    /// <summary>
    /// Dots that no other grouper claims: not matrix rows, and the cross and
    /// normalize groupers take products, not dots.
    /// </summary>
    public bool AreFreeDots(params HlslTreeNode[] components)
    {
        return _nodeGrouper.AreFreeDots(components);
    }

    /// <summary>
    /// Consecutive lanes of one uniform vector, in order, not a matrix's: a value
    /// the shader dots with whatever it builds, so the other side of a dot over it
    /// may be any lanes (distance_falloff's `dot(attenuation, float3(...))`).
    /// </summary>
    public bool IsUniformVector(params HlslTreeNode[] lanes)
    {
        if (lanes.Any(lane => lane is not RegisterInputNode))
        {
            return false;
        }
        RegisterInputNode[] registers = [.. lanes.Cast<RegisterInputNode>()];
        RegisterKey key = registers[0].RegisterComponentKey.RegisterKey;
        if (key is not (D3D9RegisterKey { Type: RegisterType.Const }
            or D3D10RegisterKey { OperandType: OperandType.ConstantBuffer }))
        {
            return false;
        }
        for (int i = 1; i < registers.Length; i++)
        {
            if (!registers[i].RegisterComponentKey.RegisterKey.Equals(key)
                || registers[i].RegisterComponentKey.ComponentIndex
                    != registers[0].RegisterComponentKey.ComponentIndex + i
                || _nodeGrouper.SharesMatrixColumnOrRow(registers[0], registers[i]))
            {
                return false;
            }
        }
        return true;
    }

    public bool SharesMatrixColumnOrRow(HlslTreeNode x, HlslTreeNode y)
    {
        if (x is RegisterInputNode r1 && y is RegisterInputNode r2)
        {
            return _nodeGrouper.SharesMatrixColumnOrRow(r1, r2);
        }
        return _nodeGrouper.SharesStructuredMatrixLine(x, y);
    }

    /// <summary>
    /// Carries the value type to the replacement: iadd and add are both an
    /// AddOperation, told apart only by this.
    /// </summary>
    private static void CarryValueType(HlslTreeNode node, HlslTreeNode replacement)
    {
        ValueTypes.Inherit(node, replacement);
        // And the source instruction, which tells apart values sharing a register.
        if (replacement.SourceInstruction == 0)
        {
            replacement.SourceInstruction = node.SourceInstruction;
            replacement.SourceComponent = node.SourceComponent;
            replacement.MinPrecision = node.MinPrecision;
        }
    }

    // onPath cuts cycles; the reduced memo keeps shared subexpressions from being
    // reduced once per path.
    private HlslTreeNode ReduceDepthFirst(HlslTreeNode node, HashSet<HlslTreeNode> onPath,
        Dictionary<HlslTreeNode, HlslTreeNode> reduced)
    {
        // A phi is opaque: nothing may be folded across a loop backedge.
        if (ConstantMatcher.IsConstant(node) || IsRegister(node) || node is PhiNode)
        {
            return node;
        }
        if (reduced.TryGetValue(node, out HlslTreeNode already))
        {
            return already;
        }
        // Not memoised: it is unreduced only because of the path taken.
        if (!onPath.Add(node))
        {
            return node;
        }
        try
        {
            for (int i = 0; i < node.Inputs.Count; i++)
            {
                HlslTreeNode input = node.Inputs[i];
                node.Inputs[i] = ReduceDepthFirst(input, onPath, reduced);
            }
            foreach (Stage stage in _stages)
            {
                foreach (IStageTemplate template in stage.Templates)
                {
                    if (template.TryReduce(node) is not HlslTreeNode replacement)
                    {
                        continue;
                    }
                    CountReduction(stage, template);
                    CarryValueType(node, replacement);
                    // DoubleValues records nodes, so the replacement must be added.
                    if (DoubleValues != null && DoubleValues.Contains(node))
                    {
                        DoubleValues.Add(replacement);
                    }
                    Replace(node, replacement);
                    HlslTreeNode result = ReduceDepthFirst(replacement, onPath, reduced);
                    reduced[node] = result;
                    Replacements[node] = result;
                    return result;
                }
            }
            reduced[node] = node;
            return node;
        }
        finally
        {
            onPath.Remove(node);
        }
    }

    private static void Replace(HlslTreeNode node, HlslTreeNode with)
    {
        if (node == with)
        {
            return;
        }
        foreach (var input in node.Inputs)
        {
            input.Outputs.Remove(node);
        }
        foreach (var output in node.Outputs)
        {
            for (int i = 0; i < output.Inputs.Count; i++)
            {
                if (output.Inputs[i] == node)
                {
                    output.Inputs[i] = with;
                }
            }
            with.Outputs.Add(output);
        }
    }

    private void CountReduction(Stage stage, IStageTemplate template)
    {
        if (--_reductionsLeft >= 0)
        {
            return;
        }
        throw new InvalidOperationException(
            $"Reducing one expression took more than {ReductionLimit} steps, last by "
            + $"{template.Name} in {stage.Name}. Two templates that undo each other look like this.");
    }

    // An array's element picked at run time is reduced through: its index is an
    // expression.
    private static bool IsRegister(HlslTreeNode node)
    {
        return node is RegisterInputNode and not IndexedResourceNode;
    }
}
