using System.Collections.Generic;
using System.Linq;

namespace HlslDecompiler.Hlsl;

/// <summary>
/// Recovers reflect, matrix multiply, normalize and lit into the value graph as single
/// nodes, so naming sees each idiom whole instead of naming half of one.
/// Signed lanes of one instruction are made adds again first, so they group.
/// Runs in GroupAssignments after the templates fold and before the hoist names
/// anything; earlier the graph is still the raw shape the groupers match.
/// </summary>
public static class IdiomRecovery
{
    /// <summary>
    /// Patches the groups too: Replace relinks a node's readers, and a root has none.
    /// </summary>
    public static void Recover(
        IList<HlslTreeNode[]> groups, MatrixMultiplicationGrouper matrices,
        bool isShaderModel3OrEarlier, bool isHullShader = false)
    {
        // First: it patches the groups itself, before the components are indexed.
        RejoinSignedLanes(groups);
        var replaced = new Dictionary<HlslTreeNode, HlslTreeNode>(
            ReferenceEqualityComparer.Instance);
        // Written component order, so `normalize(p.yxz)` does not come back as
        // `normalize(p.xyz).yxz`.
        var componentOf = new Dictionary<HlslTreeNode, int>(ReferenceEqualityComparer.Instance);
        foreach (HlslTreeNode[] group in groups)
        {
            for (int i = 0; i < group.Length; i++)
            {
                componentOf.TryAdd(group[i], i);
            }
        }
        // Collected before rewriting, which relinks inputs mid-walk.
        List<HlslTreeNode> all = [.. Reachable(groups.SelectMany(group => group))];
        // Reflects first: their anchoring dot is easiest to find before anything moves.
        foreach (DotProductOperation dot in all.OfType<DotProductOperation>().ToList())
        {
            RecoverReflect(dot, replaced);
        }
        RecoverMatrixBlends(all, matrices, replaced);
        RecoverMatrixMultiplications(all, groups, matrices, replaced);
        foreach (LengthOperation length in all.OfType<LengthOperation>().ToList())
        {
            RecoverNormalize(length, componentOf, replaced, isShaderModel3OrEarlier);
            if (length.FoldedRadicand is HlslTreeNode radicand && length.Outputs.Count != 0)
            {
                var root = new SquareRootOperation(radicand) { IsReciprocalRoot = length.IsReciprocalRoot };
                length.Replace(root);
                replaced[length] = root;
            }
        }
        RecoverLit(all, replaced);
        if (isHullShader)
        {
            ShareSplitProducts(all);
        }
        foreach (HlslTreeNode[] group in groups)
        {
            for (int i = 0; i < group.Length; i++)
            {
                if (replaced.TryGetValue(group[i], out HlslTreeNode replacement))
                {
                    group[i] = replacement;
                }
            }
        }
        // Last, once a normalize has taken the differences it divides.
        RecoverDistances(groups);
    }

    /// <summary>
    /// One product for the mads fxc fused it into: `float3 c = 0.25 * sum;` read by
    /// `c - eye` and `c + id`, where splitting each mad made a product of its own.
    /// Written twice, fxc tells the outputs apart: a hull shader's patch constants
    /// became two fork phases, the sum computed in each. Only a product of a
    /// computed value, which the source would have named; `2 * v.x` is not one.
    /// Hull shaders only: elsewhere fxc fuses it back alike, and the product
    /// shared reads no better than written where it is used.
    /// </summary>
    private static void ShareSplitProducts(List<HlslTreeNode> all)
    {
        static bool IsSplit(HlslTreeNode node) => node is MultiplyOperation { SourceInstruction: 0 } product
            && product.Outputs.Count != 0
            && product.Inputs.Any(factor => factor is Operation);
        List<HlslTreeNode> products = [.. all.Where(IsSplit)];
        var shared = new List<HlslTreeNode>();
        foreach (HlslTreeNode product in products)
        {
            HlslTreeNode same = shared.FirstOrDefault(other => IsSameProduct(other, product));
            if (same == null)
            {
                shared.Add(product);
                continue;
            }
            product.Replace(same);
        }
    }

    // The same value times an equal constant, either way round. Not copies of one
    // value, which a fork phase's instances compute each for itself, and name so.
    private static bool IsSameProduct(HlslTreeNode a, HlslTreeNode b)
    {
        static bool Same(HlslTreeNode x, HlslTreeNode y) => ReferenceEquals(x, y)
            || x is ConstantNode && y is ConstantNode && NodeGrouper.AreNodesEquivalent(x, y);
        return Same(a.Inputs[0], b.Inputs[0]) && Same(a.Inputs[1], b.Inputs[1])
            || Same(a.Inputs[0], b.Inputs[1]) && Same(a.Inputs[1], b.Inputs[0]);
    }

    /// <summary>
    /// Lengths of a difference nothing else here reads, written as distance(a, b).
    /// A difference read apart as well is better named once, and its length is
    /// then `length(t0)`. Readers are counted from the roots: a node's Outputs
    /// still lists what templates have since replaced, such as the dot product a
    /// length was recovered from.
    /// </summary>
    private static void RecoverDistances(IList<HlslTreeNode[]> groups)
    {
        List<HlslTreeNode> live = [.. Reachable(groups.SelectMany(group => group))];
        var readers = new Dictionary<HlslTreeNode, List<HlslTreeNode>>(ReferenceEqualityComparer.Instance);
        foreach (HlslTreeNode node in live)
        {
            foreach (HlslTreeNode input in node.Inputs)
            {
                if (!readers.TryGetValue(input, out List<HlslTreeNode> list))
                {
                    readers[input] = list = [];
                }
                list.Add(node);
            }
        }
        bool IsReadOnlyByLengths(HlslTreeNode node) =>
            readers[node].All(reader => reader is GroupNode vector
                && readers.TryGetValue(vector, out List<HlslTreeNode> vectorReaders)
                && vectorReaders.All(r => r is LengthOperation));
        foreach (LengthOperation length in live.OfType<LengthOperation>())
        {
            length.IsDistance = length.X is GroupNode { Inputs.Count: >= 2 } difference
                && difference.Inputs.All(c => c is SubtractOperation && IsReadOnlyByLengths(c));
        }
    }

    /// <summary>
    /// Lanes that blend matrices, `A[r].c * w1 + w2 * B[r].c`, as skinning does
    /// before multiplying: each lane becomes that register and component of one
    /// MatrixBlendNode, shared by every lane of the same blend, so the dots over
    /// them group as a multiplication by it and naming can name it once.
    /// </summary>
    private static void RecoverMatrixBlends(
        List<HlslTreeNode> all,
        MatrixMultiplicationGrouper matrices,
        Dictionary<HlslTreeNode, HlslTreeNode> replaced)
    {
        List<MatrixBlendNode> blends = [];
        // Widest first: a dp3 over the lanes a dp4 reads leaves the fourth unparsed.
        foreach (DotProductOperation dot in all.OfType<DotProductOperation>()
            .OrderByDescending(dot => dot.X.Inputs.Count).ToList())
        {
            if (matrices.TryGetBlendedLanes(dot) is not BlendedLanes lanes)
            {
                continue;
            }
            MatrixBlendNode blend = blends.FirstOrDefault(other => MatrixBlendNode.AreSameBlend(other.Terms, lanes.Terms));
            if (blend == null)
            {
                blend = new MatrixBlendNode(lanes.Terms);
                blends.Add(blend);
            }
            // A dot's lanes are the shared nodes another dot reads too.
            List<HlslTreeNode> laneNodes = [.. lanes.Lanes];
            for (int j = 0; j < laneNodes.Count; j++)
            {
                HlslTreeNode lane = laneNodes[j];
                if (lane is MatrixRowNode)
                {
                    continue;
                }
                var row = new MatrixRowNode(blend, lanes.Terms[0].Matrix.MatrixTypeInfo,
                    lanes.Registers[j], lanes.Components[j]);
                lane.Replace(row);
                replaced[lane] = row;
            }
        }
    }

    /// <summary>
    /// Turns `x - c` lanes back into `x + -c` where another lane of the same
    /// instruction is an add, so the lanes group into one vector expression.
    /// </summary>
    private static void RejoinSignedLanes(IList<HlslTreeNode[]> registerGroups)
    {
        List<HlslTreeNode> nodes = [.. Reachable(registerGroups.SelectMany(g => g))
            .Where(n => n.SourceInstruction != 0 && n is AddOperation or SubtractOperation)];
        foreach (IGrouping<int, HlslTreeNode> instruction in nodes.GroupBy(n => n.SourceInstruction))
        {
            if (!instruction.Any(n => n is AddOperation))
            {
                continue;
            }
            foreach (SubtractOperation subtract in instruction.OfType<SubtractOperation>().ToList())
            {
                if (subtract.Subtrahend is not ConstantNode constant)
                {
                    continue;
                }
                var add = new AddOperation(subtract.Minuend, constant.Negated())
                {
                    SourceInstruction = subtract.SourceInstruction,
                    SourceComponent = subtract.SourceComponent,
                    ConsumesInteger = subtract.ConsumesInteger,
                };
                // An integer lane stays one: without facts the add reads as float,
                // and a uint variable in it becomes asfloat.
                ValueTypes.Inherit(subtract, add);
                subtract.Replace(add);
                for (int g = 0; g < registerGroups.Count; g++)
                {
                    for (int i = 0; i < registerGroups[g].Length; i++)
                    {
                        if (ReferenceEquals(registerGroups[g][i], subtract))
                        {
                            registerGroups[g][i] = add;
                        }
                    }
                }
            }
        }
    }

    /// <summary>
    /// Dot products that are rows of one matrix multiply, recovered into its
    /// components. Matching is delegated to MatrixMultiplicationGrouper; the dots are
    /// handed over in row order because it checks the dot at position i against row i.
    /// </summary>
    private static void RecoverMatrixMultiplications(
        List<HlslTreeNode> all,
        IList<HlslTreeNode[]> groups,
        MatrixMultiplicationGrouper matrices,
        Dictionary<HlslTreeNode, HlslTreeNode> replaced)
    {
        List<DotProductOperation> dots = [.. all.OfType<DotProductOperation>()];
        var taken = HlslTreeNode.NewNodeSet();
        foreach (DotProductOperation dot in dots)
        {
            if (taken.Contains(dot))
            {
                continue;
            }
            List<DotProductOperation> ordered = [.. dots
                .Where(other => !taken.Contains(other)
                    && (ReferenceEquals(other, dot) || matrices.AreRowsOfOneMatrix(dot, other)))
                .Select(other => (Dot: other, Row: matrices.MatrixRowRegister(other)))
                .Where(other => other.Row != null)
                .OrderBy(other => other.Row)
                .Select(other => other.Dot)];
            if (ordered.Count < 2)
            {
                continue;
            }
            // A row twice is two vectors alike: an unrolled fork phase's instances
            // each project the point they share, and each is a multiply of its own.
            bool rowRepeats = ordered.Select(matrices.MatrixRowRegister).Distinct().Count() != ordered.Count;
            foreach (List<DotProductOperation> vector in rowRepeats ? ByVector(ordered, matrices) : [ordered])
            {
                if (vector.Count >= 2)
                {
                    RecoverMultiplication(vector, groups, matrices, taken, replaced);
                }
            }
        }
    }

    private static void RecoverMultiplication(
        List<DotProductOperation> ordered,
        IList<HlslTreeNode[]> groups,
        MatrixMultiplicationGrouper matrices,
        HashSet<HlslTreeNode> taken,
        Dictionary<HlslTreeNode, HlslTreeNode> replaced)
    {
        // The w column form first: `mul(float4(p, 1), M)` folds to three-wide
        // dots plus the last column, so the components are the adds above them.
        if (TryRecover(WColumnAdds(ordered), groups, matrices, taken, replaced))
        {
            // Else the walk recovers a second, unread multiply from the dots.
            foreach (DotProductOperation taken_ in ordered)
            {
                taken.Add(taken_);
            }
            return;
        }
        if (!TryRecover([.. ordered], groups, matrices, taken, replaced))
        {
            TryRecoverProjectionWithoutZ(ordered, matrices, taken, replaced);
        }
    }

    /// <summary>
    /// A projection read for its screen position, `c.xy / c.w`, or tested against
    /// its w, `c.x < -c.w`: fxc computes rows x, y and w and drops the z nothing
    /// reads. Recovered whole, with a z lane nothing reads, it is `float4 t0 =
    /// mul(float4(p, 1), viewProj);` read as `t0.xy / t0.w`, not a `(float4x2)`
    /// multiply beside `mul(...).w`.
    /// </summary>
    private static void TryRecoverProjectionWithoutZ(
        List<DotProductOperation> ordered,
        MatrixMultiplicationGrouper matrices,
        HashSet<HlslTreeNode> taken,
        Dictionary<HlslTreeNode, HlslTreeNode> replaced)
    {
        if (ordered.Count == 3
            && ordered.Select(matrices.MatrixRowRegister).ToArray() is [int x, int y, int w]
            && y == x + 1 && w == x + 3
            && !HasRowOutside(ordered[0], x + 2, matrices))
        {
            TryRecoverProjection([.. ordered], matrices, taken, replaced);
        }
    }

    // The dots by the vector they read: an operand shared with another row's dot,
    // whose lanes are the same nodes or the same constants (`float4(p, 1)`). Two
    // instances' reads of one point are equivalent but not the same nodes; rows of
    // one register share the matrix's operand instead. In row order still.
    private static List<List<DotProductOperation>> ByVector(List<DotProductOperation> ordered,
        MatrixMultiplicationGrouper matrices)
    {
        static bool SameLane(HlslTreeNode a, HlslTreeNode b) => ReferenceEquals(a, b)
            || a is ConstantNode ca && b is ConstantNode cb && ca.Value.Equals(cb.Value) && ca.IntegerValue == cb.IntegerValue;
        static bool SameOperand(DotProductOperation a, DotProductOperation b) => Enumerable.Range(0, 2)
            .Any(i => a.Inputs[i].Inputs.Count == b.Inputs[i].Inputs.Count
                && a.Inputs[i].Inputs.Zip(b.Inputs[i].Inputs).All(lanes => SameLane(lanes.First, lanes.Second)));
        var vectors = new List<List<DotProductOperation>>();
        foreach (DotProductOperation dot in ordered)
        {
            int? row = matrices.MatrixRowRegister(dot);
            if (vectors.FirstOrDefault(vector => vector.All(other => matrices.MatrixRowRegister(other) != row)
                && SameOperand(vector[0], dot)) is List<DotProductOperation> vector)
            {
                vector.Add(dot);
            }
            else
            {
                vectors.Add([dot]);
            }
        }
        return vectors;
    }

    // A z row read in another statement (an if's condition): the multiply has its
    // z after all, and recovered without it here the z is a second `mul(...).z`.
    private static bool HasRowOutside(DotProductOperation dot, int row, MatrixMultiplicationGrouper matrices)
    {
        return dot.Inputs.SelectMany(group => group.Inputs)
            .SelectMany(lane => lane.Outputs).OfType<GroupNode>()
            .SelectMany(group => group.Outputs).OfType<DotProductOperation>()
            .Any(other => !ReferenceEquals(other, dot)
                && matrices.MatrixRowRegister(other) == row
                && matrices.AreRowsOfOneMatrix(dot, other));
    }

    private static void TryRecoverProjection(
        DotProductOperation[] ordered,
        MatrixMultiplicationGrouper matrices,
        HashSet<HlslTreeNode> taken,
        Dictionary<HlslTreeNode, HlslTreeNode> replaced)
    {
        MatrixMultiplicationContext pair = matrices.TryGetMultiplicationGroup([ordered[0], ordered[1]]);
        if (pair is not { MatrixRowCount: 2, MatrixDeclaration.TypeInfo: { Rows: 4, Columns: 4 }, BlendNode: null })
        {
            return;
        }
        var matrix = new MatrixMultiplicationContext(pair.Vector, pair.MatrixDeclaration,
            pair.IsMatrixByVector, 4, pair.MatrixColumnCount)
        {
            StructuredBufferName = pair.StructuredBufferName,
            StructuredElement = pair.StructuredElement,
            StructuredMemberPath = pair.StructuredMemberPath,
            ElementIndex = pair.ElementIndex,
            ElementIndexNode = pair.ElementIndexNode,
            ElementIndexCountsElements = pair.ElementIndexCountsElements,
            MemberPath = pair.MemberPath,
            FirstRowRegister = pair.FirstRowRegister,
            MatrixTypeInfo = pair.MatrixTypeInfo,
            MatrixRead = pair.MatrixRead,
        };
        MatrixMultiplyOutputNode[] lanes = [.. Enumerable.Range(0, 4).Select(i => new MatrixMultiplyOutputNode(matrix, i))];
        int[] read = [0, 1, 3];
        // Each lane is its dot's instruction, the z the x's: a fork phase's instances
        // keep their own copies apart by it.
        lanes[2].SourceInstruction = ordered[0].SourceInstruction;
        for (int i = 0; i < 3; i++)
        {
            lanes[read[i]].SourceInstruction = ordered[i].SourceInstruction;
            ordered[i].Replace(lanes[read[i]]);
            replaced[ordered[i]] = lanes[read[i]];
            taken.Add(ordered[i]);
        }
    }

    /// <summary>
    /// The single add above each dot (a multiply with a w column), or null.
    /// </summary>
    private static HlslTreeNode[] WColumnAdds(List<DotProductOperation> ordered)
    {
        var adds = new HlslTreeNode[ordered.Count];
        for (int i = 0; i < ordered.Count; i++)
        {
            List<AddOperation> readers = [.. ordered[i].Outputs
                .Distinct(ReferenceEqualityComparer.Instance)
                .OfType<AddOperation>()];
            if (readers.Count != 1)
            {
                return null;
            }
            adds[i] = readers[0];
        }
        return adds;
    }

    /// <summary>
    /// Whether the components are a contiguous run of one write, in order. A multiply
    /// gathered from several registers splits its consumers apart (a vector divide
    /// by w, a nested `mul(mul(p, A), B)`).
    /// </summary>
    private static bool IsRunOfOneRegister(HlslTreeNode[] components, IList<HlslTreeNode[]> groups)
    {
        return groups
            .Where(group => group.Length >= components.Length)
            .Any(group => Enumerable
                .Range(0, group.Length - components.Length + 1)
                .Any(at => components
                    .Select((component, i) => ReferenceEquals(group[at + i], component))
                    .All(same => same)));
    }

    /// <summary>
    /// Lines of a structured element's matrix, each read once, by a product with a
    /// lane of something else, the products a run of one write: `float4(mul(m,
    /// p), 1) * tint`, where fxc's `mul r0, r0, tint` is the register and the dots
    /// only feed it. Else the writer names the matrix's loads apart, and the dots
    /// no longer read them. A register's rows group as they are written.
    /// </summary>
    private static bool IsScaledRunOfOneRegister(HlslTreeNode[] components, IList<HlslTreeNode[]> groups,
        MatrixMultiplicationGrouper matrices)
    {
        if (!components.All(c => c is DotProductOperation dot && matrices.IsStructuredLine(dot)))
        {
            return false;
        }
        var products = new HlslTreeNode[components.Length];
        for (int i = 0; i < components.Length; i++)
        {
            if (components[i] is not DotProductOperation
                || components[i].Outputs.Distinct(ReferenceEqualityComparer.Instance).ToList() is not [MultiplyOperation product]
                || ReferenceEquals(product.Factor1, product.Factor2))
            {
                return false;
            }
            products[i] = product;
        }
        return IsRunOfOneRegister(products, groups);
    }

    /// <summary>
    /// A projection divided by its own w, fxc's `div r0.xyz, r0.xyz, r0.www` after
    /// four dp4s: the multiply is read through the divides, never as a register of
    /// its own. The writer names the divide of one instruction after it.
    /// </summary>
    private static bool IsDividedByItsW(HlslTreeNode[] components)
    {
        if (components.Length != 4)
        {
            return false;
        }
        HlslTreeNode w = components[3];
        List<DivisionOperation> divides = [.. components.Take(3)
            .SelectMany(row => row.Outputs.OfType<DivisionOperation>()
                .Where(divide => ReferenceEquals(divide.Dividend, row) && ReferenceEquals(divide.Divisor, w)))
            .Distinct(ReferenceEqualityComparer.Instance).Cast<DivisionOperation>()];
        return divides.Count >= 2
            && divides.Select(divide => divide.Dividend).Distinct(ReferenceEqualityComparer.Instance).Count() == divides.Count;
    }

    private static bool TryRecover(
        HlslTreeNode[] components,
        IList<HlslTreeNode[]> groups,
        MatrixMultiplicationGrouper matrices,
        HashSet<HlslTreeNode> taken,
        Dictionary<HlslTreeNode, HlslTreeNode> replaced)
    {
        if (components == null
            || components.Distinct(ReferenceEqualityComparer.Instance).Count() != components.Length
            || !IsRunOfOneRegister(components, groups) && !IsDividedByItsW(components)
                && !IsScaledRunOfOneRegister(components, groups, matrices))
        {
            return false;
        }
        MatrixMultiplicationContext matrix = matrices.TryGetMultiplicationGroup(components);
        // All rows: three of four rows is a different multiplication.
        if (matrix == null || matrix.MatrixRowCount != components.Length)
        {
            return false;
        }
        for (int i = 0; i < components.Length; i++)
        {
            var multiplied = new MatrixMultiplyOutputNode(matrix, i);
            components[i].Replace(multiplied);
            replaced[components[i]] = multiplied;
            taken.Add(components[i]);
        }
        return true;
    }

    /// <summary>
    /// fxc's reflect(i, n): the dot, doubled, and a mad per component with the scale
    /// negated. Driven from the dot, the only single-node part of the shape.
    /// </summary>
    private static void RecoverReflect(
        DotProductOperation dot, Dictionary<HlslTreeNode, HlslTreeNode> replaced)
    {
        foreach (HlslTreeNode scale in Scales(dot))
        {
            // From every negation of the scale: a broadcast `-2 * dot` is one
            // NegateOperation per component.
            List<MultiplyOperation> scaled = [.. scale.Outputs
                .Distinct(ReferenceEqualityComparer.Instance)
                .OfType<NegateOperation>()
                .SelectMany(negated => negated.Outputs
                    .Distinct(ReferenceEqualityComparer.Instance)
                    .OfType<MultiplyOperation>()
                    .Where(multiply => ReferenceEquals(multiply.Factor1, negated)
                        || ReferenceEquals(multiply.Factor2, negated)))
                .Distinct(ReferenceEqualityComparer.Instance)
                .Cast<MultiplyOperation>()];
            if (scaled.Count == 0)
            {
                continue;
            }
            // Either dot operand may be the normal.
            if (TryRecoverReflect(dot.X, dot.Y, scaled, replaced)
                || TryRecoverReflect(dot.Y, dot.X, scaled, replaced))
            {
                return;
            }
        }
    }

    /// <summary>
    /// Twice the dot, as `2 * dot` or as `dot + dot` (before AddSelfTemplate).
    /// </summary>
    private static IEnumerable<HlslTreeNode> Scales(DotProductOperation dot)
    {
        foreach (HlslTreeNode reader in dot.Outputs.Distinct(ReferenceEqualityComparer.Instance))
        {
            if (reader is AddOperation add && ReferenceEquals(add.Addend1, add.Addend2))
            {
                yield return add;
            }
            else if (reader is MultiplyOperation multiply
                && (IsTwo(multiply.Factor1) || IsTwo(multiply.Factor2)))
            {
                yield return multiply;
            }
        }
    }

    private static bool IsTwo(HlslTreeNode node)
    {
        return node is ConstantNode constant && constant.Value == 2f;
    }

    private static bool TryRecoverReflect(
        GroupNode incident,
        GroupNode normal,
        List<MultiplyOperation> scaled,
        Dictionary<HlslTreeNode, HlslTreeNode> replaced)
    {
        if (incident.Inputs.Count != normal.Inputs.Count || incident.Inputs.Count < 2)
        {
            return false;
        }
        // Positionally against the dot's inputs, as ReflectGrouper matches.
        var components = new HlslTreeNode[incident.Inputs.Count];
        for (int i = 0; i < components.Length; i++)
        {
            components[i] = FindReflectComponent(
                incident.Inputs[i], normal.Inputs[i], scaled);
            if (components[i] == null)
            {
                return false;
            }
        }
        if (components.Distinct(ReferenceEqualityComparer.Instance).Count() != components.Length)
        {
            return false;
        }
        for (int i = 0; i < components.Length; i++)
        {
            var reflected = new ReflectOutputNode(incident, normal, i);
            components[i].Replace(reflected);
            replaced[components[i]] = reflected;
        }
        return true;
    }

    /// <summary>
    /// The add or subtract computing `normal * -scale + incident` for one component.
    /// </summary>
    private static HlslTreeNode FindReflectComponent(
        HlslTreeNode incident, HlslTreeNode normal, List<MultiplyOperation> scaled)
    {
        foreach (MultiplyOperation multiply in scaled)
        {
            HlslTreeNode other = multiply.Factor1 is NegateOperation
                ? multiply.Factor2
                : multiply.Factor1;
            if (!NodeGrouper.AreNodesEquivalent(other, normal))
            {
                continue;
            }
            foreach (HlslTreeNode reader in multiply.Outputs
                .Distinct(ReferenceEqualityComparer.Instance))
            {
                if (reader is AddOperation add
                    && NodeGrouper.AreNodesEquivalent(Other(add, multiply), incident))
                {
                    return add;
                }
                // fxc writes `reflect(-x, n)` as `n * -scale - x`: the dot holds -x.
                if (reader is SubtractOperation subtract
                    && ReferenceEquals(subtract.Minuend, multiply)
                    && incident is NegateOperation negatedIncident
                    && NodeGrouper.AreNodesEquivalent(subtract.Subtrahend, negatedIncident.Value))
                {
                    return subtract;
                }
            }
        }
        return null;
    }

    private static HlslTreeNode Other(AddOperation add, HlslTreeNode addend)
    {
        return ReferenceEquals(add.Addend1, addend) ? add.Addend2 : add.Addend1;
    }

    /// <summary>
    /// Divisions by one length covering the whole vector it measures: a normalize.
    /// Asked of the graph, not one write, so components read apart still recover.
    /// </summary>
    private static void RecoverNormalize(
        LengthOperation length,
        Dictionary<HlslTreeNode, int> componentOf,
        Dictionary<HlslTreeNode, HlslTreeNode> replaced,
        bool isShaderModel3OrEarlier)
    {
        if (length.X is not GroupNode vector || vector.Inputs.Count < 2)
        {
            return;
        }
        List<HlslTreeNode> measured = [.. vector.Inputs];
        List<DivisionOperation> divisions = [.. length.Outputs
            .Distinct(ReferenceEqualityComparer.Instance)
            .OfType<DivisionOperation>()
            .Where(division => ReferenceEquals(division.Divisor, length))];

        // Which component each division computes, by equivalence in any order.
        var component = new Dictionary<HlslTreeNode, int>(ReferenceEqualityComparer.Instance);
        var ordered = new HlslTreeNode[measured.Count];

        // Written order first, where the divisions are one register's components.
        List<DivisionOperation> written = [.. divisions
            .Where(componentOf.ContainsKey)
            .OrderBy(division => componentOf[division])];
        if (written.Count == measured.Count)
        {
            for (int i = 0; i < written.Count; i++)
            {
                component[written[i]] = i;
                ordered[i] = written[i].Dividend;
            }
        }

        // Otherwise the length's order. A component is claimed once placed, since
        // AreNodesEquivalent compares shape and sibling components match alike.
        List<int> unplaced = [.. Enumerable.Range(0, measured.Count)];
        var waiting = new List<DivisionOperation>();
        foreach (DivisionOperation division in divisions.Where(d => !component.ContainsKey(d)))
        {
            int at = unplaced.FindIndex(
                index => NodeGrouper.AreNodesEquivalent(division.Dividend, measured[index]));
            if (at < 0)
            {
                waiting.Add(division);
                continue;
            }
            int index = unplaced[at];
            unplaced.RemoveAt(at);
            component[division] = index;
            ordered[index] ??= division.Dividend;
        }

        // Duplicates (fxc divides once per use) share an already placed component.
        // A division matching none, like the leftover `1 / length`, is left alone.
        // Another constant over the length beside a constant lane is that lane
        // scaled: `0.5 / length` beside `float3(v, 1)` is `0.5 * normalize(...).z`,
        // fxc's mad by 0.5 folded into the lane.
        var scaledLanes = new Dictionary<HlslTreeNode, (int Index, float Factor)>(ReferenceEqualityComparer.Instance);
        foreach (DivisionOperation division in waiting)
        {
            int index = System.Array.FindIndex(ordered,
                c => c != null && NodeGrouper.AreNodesEquivalent(division.Dividend, c));
            if (index >= 0)
            {
                component[division] = index;
            }
            else if (division.Dividend is ConstantNode { Value: var dividend }
                && System.Array.FindIndex(measured.ToArray(), lane => lane is ConstantNode { Value: not 0 }) is int constantLane
                && constantLane >= 0
                && ((ConstantNode)measured[constantLane]).Value is float laneValue
                && dividend / laneValue is float factor && factor * laneValue == dividend)
            {
                scaledLanes[division] = (constantLane, factor);
            }
        }

        // All of the vector: two components alone are normalize(v).xy, not
        // normalize(v.xy).
        if (ordered.Any(dividend => dividend == null))
        {
            return;
        }

        // Not where the length has other readers: normalize(d) beside length(d)
        // costs an rsq and a sqrt instead of one sqrt. `1 / length` is not a reader.
        if (length.Outputs.Distinct(ReferenceEqualityComparer.Instance)
            .Any(reader => !(reader is DivisionOperation division && ReferenceEquals(division.Divisor, length)
                && (component.ContainsKey(division) || division.Dividend is ConstantNode { Value: 1 }
                    || scaledLanes.ContainsKey(division) && ordered[scaledLanes[division].Index] != null))))
        {
            return;
        }

        var normalized = new NormalizeOutputNode[measured.Count];
        foreach (DivisionOperation division in divisions.Where(component.ContainsKey))
        {
            int index = component[division];
            normalized[index] ??= new NormalizeOutputNode(ordered, index);
            division.Replace(normalized[index]);
            replaced[division] = normalized[index];
        }
        foreach ((HlslTreeNode scaledDivision, (int index, float factor)) in scaledLanes)
        {
            normalized[index] ??= new NormalizeOutputNode(ordered, index);
            var scaled = new MultiplyOperation(new ConstantNode(factor), normalized[index]);
            scaledDivision.Replace(scaled);
            replaced[scaledDivision] = scaled;
        }
        if (isShaderModel3OrEarlier)
        {
            StampFromOneInstruction(normalized, divisions, component);
        }
    }

    /// <summary>
    /// Stamps the normalize's lanes like the divisions they replace, so shader
    /// model 3 groups them and their vector input together (a swizzled dot
    /// included), as fxc's rsq and mul make. Only from one instruction that writes
    /// every lane in the normalize's own order: duplicates fxc writes per use come
    /// from other instructions, and lanes stamped from several would be named
    /// apart, or sorted by register lane into a swizzle. Otherwise the lanes stay
    /// unstamped and are grouped by where they are used, as on shader model 4,
    /// which keeps `normalize(v).xy` when only xy are read.
    /// </summary>
    private static void StampFromOneInstruction(NormalizeOutputNode[] normalized,
        List<DivisionOperation> divisions, Dictionary<HlslTreeNode, int> component)
    {
        foreach (var instruction in divisions
            .Where(division => component.ContainsKey(division) && division.SourceInstruction != 0)
            .GroupBy(division => division.SourceInstruction)
            .OrderBy(group => group.Key))
        {
            var lanes = new DivisionOperation[normalized.Length];
            foreach (DivisionOperation division in instruction)
            {
                lanes[component[division]] ??= division;
            }
            if (lanes.Any(lane => lane == null)
                || lanes.Zip(lanes.Skip(1)).Any(pair => pair.First.SourceComponent >= pair.Second.SourceComponent))
            {
                continue;
            }
            for (int index = 0; index < normalized.Length; index++)
            {
                normalized[index].SourceInstruction = lanes[index].SourceInstruction;
                normalized[index].SourceComponent = lanes[index].SourceComponent;
            }
            return;
        }
    }

    /// <summary>
    /// lit(l, h, m) outside vertex shaders, where there is no lit instruction and
    /// fxc writes its lanes out. The specular lane is the shape only lit makes:
    /// on shader model 4 `l >= 0 && h >= 0 ? pow(h, m) : 0`, on shader model 3
    /// `pow(h, m) * (-h >= 0 ? 0 : (-l >= 0 ? 0 : 1))`. The diffuse lane,
    /// `max(l, 0)` or `l * (-l >= 0 ? 0 : 1)`, is taken only beside a specular
    /// lane of the same l; alone it is a clamp anyone writes. The lanes become
    /// components of one LitOutputNode, as the vertex shaders' instruction
    /// gives, so a lit read whole or as `.yz` is named once.
    /// </summary>
    private static void RecoverLit(List<HlslTreeNode> all, Dictionary<HlslTreeNode, HlslTreeNode> replaced)
    {
        List<(HlslTreeNode Specular, HlslTreeNode L, HlslTreeNode H, HlslTreeNode M, HlslTreeNode Positive)> found = [];
        foreach (HlslTreeNode node in all)
        {
            if (TryGetLitSpecular(node, out HlslTreeNode l, out HlslTreeNode h, out HlslTreeNode m,
                out HlslTreeNode positive))
            {
                found.Add((node, l, h, m, positive));
            }
        }
        foreach (var lit in found)
        {
            var specular = new LitOutputNode(lit.L, lit.H, lit.M, 2)
            {
                SourceInstruction = lit.Specular.SourceInstruction,
                SourceComponent = 2,
            };
            lit.Specular.Replace(specular);
            replaced[lit.Specular] = specular;
        }
        foreach (HlslTreeNode node in all)
        {
            if (replaced.ContainsKey(node))
            {
                continue;
            }
            foreach (var lit in found)
            {
                if (IsLitDiffuse(node, lit.L, lit.Positive))
                {
                    // The specular lane's instruction, as both lanes of the vertex
                    // shaders' lit share one: naming takes them as one call's lanes.
                    var diffuse = new LitOutputNode(lit.L, lit.H, lit.M, 1)
                    {
                        SourceInstruction = lit.Specular.SourceInstruction,
                        SourceComponent = 1,
                    };
                    node.Replace(diffuse);
                    replaced[node] = diffuse;
                    break;
                }
            }
        }
    }

    private static bool TryGetLitSpecular(HlslTreeNode node,
        out HlslTreeNode l, out HlslTreeNode h, out HlslTreeNode m, out HlslTreeNode positive)
    {
        l = h = m = positive = null;
        // Shader model 4: both tests at least zero, and pow where they pass.
        if (node is MoveConditionalOperation { Condition: LogicalAndOperation both, Source1: PowerOperation pow } select
            && IsZero(select.Source2)
            && IsAtLeastZero(both.Inputs[0], out HlslTreeNode first)
            && IsAtLeastZero(both.Inputs[1], out HlslTreeNode second))
        {
            h = pow.Value;
            m = pow.Power;
            l = NodeGrouper.AreNodesEquivalent(first, h) ? second
                : NodeGrouper.AreNodesEquivalent(second, h) ? first
                : null;
            return l != null;
        }
        // Shader model 3: pow times one where h, then l, are positive.
        if (node is MultiplyOperation multiply)
        {
            foreach ((HlslTreeNode a, HlslTreeNode b) in new[] { (multiply.Factor1, multiply.Factor2), (multiply.Factor2, multiply.Factor1) })
            {
                if (a is PowerOperation power
                    && IsPositiveSelect(b, out HlslTreeNode tested, out HlslTreeNode inner)
                    && NodeGrouper.AreNodesEquivalent(tested, power.Value)
                    && IsPositiveSelect(inner, out HlslTreeNode diffuseTested, out HlslTreeNode one)
                    && IsOne(one))
                {
                    h = power.Value;
                    m = power.Power;
                    l = diffuseTested;
                    positive = inner;
                    return true;
                }
            }
        }
        return false;
    }

    /// <summary>max(l, 0), or l times the specular lane's own test of l.</summary>
    private static bool IsLitDiffuse(HlslTreeNode node, HlslTreeNode l, HlslTreeNode positive)
    {
        if (node is MaximumOperation max)
        {
            return (IsZero(max.Value2) && NodeGrouper.AreNodesEquivalent(max.Value1, l))
                || (IsZero(max.Value1) && NodeGrouper.AreNodesEquivalent(max.Value2, l));
        }
        return positive != null
            && node is MultiplyOperation multiply
            && ((NodeGrouper.AreNodesEquivalent(multiply.Factor1, l) && NodeGrouper.AreNodesEquivalent(multiply.Factor2, positive))
                || (NodeGrouper.AreNodesEquivalent(multiply.Factor2, l) && NodeGrouper.AreNodesEquivalent(multiply.Factor1, positive)));
    }

    // `-v >= 0 ? 0 : x`: x where v is positive.
    private static bool IsPositiveSelect(HlslTreeNode node, out HlslTreeNode tested, out HlslTreeNode value)
    {
        if (node is CompareOperation { Value: NegateOperation negate } select && IsZero(select.GreaterEqualValue))
        {
            tested = negate.Value;
            value = select.LessValue;
            return true;
        }
        tested = value = null;
        return false;
    }

    private static bool IsAtLeastZero(HlslTreeNode node, out HlslTreeNode tested)
    {
        if (node is GreaterEqualOperation ge && IsZero(ge.Source1))
        {
            tested = ge.Source0;
            return true;
        }
        tested = null;
        return false;
    }

    private static bool IsZero(HlslTreeNode node) => node is ConstantNode { Value: 0 };

    private static bool IsOne(HlslTreeNode node) => node is ConstantNode { Value: 1 };

    private static IEnumerable<HlslTreeNode> Reachable(IEnumerable<HlslTreeNode> roots)
    {
        var seen = HlslTreeNode.NewNodeSet();
        var pending = new Stack<HlslTreeNode>(roots);
        while (pending.Count != 0)
        {
            HlslTreeNode node = pending.Pop();
            if (!seen.Add(node))
            {
                continue;
            }
            yield return node;
            foreach (HlslTreeNode input in node.Inputs)
            {
                pending.Push(input);
            }
        }
    }
}
