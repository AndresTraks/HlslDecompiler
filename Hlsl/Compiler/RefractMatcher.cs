using HlslDecompiler.DirectXShaderModel;
using System;
using System.Collections.Generic;
using System.Linq;

namespace HlslDecompiler.Hlsl;

/// <summary>
/// refract(i, n, eta), which fxc expands per lane into
/// `k >= 0 ? eta * i - (eta * dot(i, n) + sqrt(k)) * n : 0`, where
/// `k = 1 - eta * eta * (1 - dot(i, n) * dot(i, n))`. It reorders that freely,
/// and on shader model 3 multiplies by a 0 or 1 mask in place of the select,
/// so the lanes are not matched by shape: given a dot and a candidate for eta,
/// each lane is evaluated at sample values of the dot, of its i and n lanes and
/// of whatever else it reads, and compared with the definition.
/// </summary>
public static class RefractMatcher
{
    public sealed record Match(IList<HlslTreeNode> Incident, IList<HlslTreeNode> Normal, HlslTreeNode Eta);

    private const int Samples = 16;

    public static Match TryMatch(IList<HlslTreeNode> lanes)
    {
        if (lanes.Count is < 2 or > 4)
        {
            return null;
        }
        List<HlslTreeNode> nodes = Descendants(lanes[0]);
        // Only a dot under a square root: refract takes sqrt(k), and k reads the
        // dot. Checked first, as nearly every vector the writer compiles has no
        // such root, and the candidates and their evaluation are dear.
        List<HlslTreeNode> rooted = [.. nodes.OfType<SquareRootOperation>().SelectMany(Descendants)];
        foreach (DotProductOperation dot in nodes.OfType<DotProductOperation>()
            .Where(dot => dot.X.Inputs.Count == lanes.Count && rooted.Contains(dot, ReferenceEqualityComparer.Instance)
                // A length's dot(v, v), the commonest root, is not one of two vectors.
                && !NodeGrouper.AreNodesEquivalent(dot.X, dot.Y)))
        {
            foreach (HlslTreeNode eta in EtaCandidates(nodes, dot))
            {
                foreach ((GroupNode incident, GroupNode normal) in new[] { (dot.X, dot.Y), (dot.Y, dot.X) })
                {
                    if (Enumerable.Range(0, lanes.Count).All(j =>
                        IsRefractLane(lanes[j], dot, eta, incident.Inputs[j], normal.Inputs[j])))
                    {
                        return new Match([.. incident.Inputs], [.. normal.Inputs], eta);
                    }
                }
            }
        }
        return null;
    }

    /// <summary>
    /// What eta can be: any value under the lane that does not read the dot.
    /// fxc squares it however the source lets it, `(1 / ior) / ior` for 1 / ior,
    /// or folds the square away for a constant, so it is not found by shape:
    /// the lanes' evaluation decides.
    /// </summary>
    private static IEnumerable<HlslTreeNode> EtaCandidates(List<HlslTreeNode> nodes, DotProductOperation dot)
    {
        var distinct = new List<HlslTreeNode>();
        foreach (HlslTreeNode candidate in nodes)
        {
            if (candidate is GroupNode or DotProductOperation
                || candidate is ConstantNode { Value: 0 }
                || candidate is ConstantNode { IntegerValue: not null }
                || Descendants(candidate).Any(node => ReferenceEquals(node, dot) || NodeGrouper.AreNodesEquivalent(node, dot))
                || distinct.Any(d => NodeGrouper.AreNodesEquivalent(d, candidate)))
            {
                continue;
            }
            distinct.Add(candidate);
        }
        // Simplest first: a value, then the expressions over it.
        return distinct.OrderBy(candidate => Descendants(candidate).Count);
    }

    private static bool IsRefractLane(HlslTreeNode lane, DotProductOperation dot, HlslTreeNode eta,
        HlslTreeNode incident, HlslTreeNode normal)
    {
        for (int sample = 0; sample < Samples; sample++)
        {
            double d = Math.Sin(sample * 1.7 + 0.3);
            double i = Math.Cos(sample * 2.3 + 0.7) * 1.5;
            double n = Math.Sin(sample * 0.9 + 1.1) * 1.25;
            var values = new Values(sample, node =>
                ReferenceEquals(node, dot) || NodeGrouper.AreNodesEquivalent(node, dot) ? d
                : NodeGrouper.AreNodesEquivalent(node, incident) ? i
                : NodeGrouper.AreNodesEquivalent(node, normal) ? n
                : null);
            if (values.Of(eta) is not double s || values.Of(lane) is not double actual)
            {
                return false;
            }
            double k = 1 - s * s * (1 - d * d);
            double expected = k >= 0 ? s * i - (s * d + Math.Sqrt(k)) * n : 0;
            if (double.IsNaN(actual) || Math.Abs(actual - expected) > 1e-4 * Math.Max(1, Math.Abs(expected)))
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// One sample's values. The dot and the lanes of i and n are given; any other
    /// leaf, or an operation not modelled here, is a variable, its value drawn
    /// once per sample and shared by every node equivalent to it.
    /// </summary>
    private sealed class Values(int sample, Func<HlslTreeNode, double?> given)
    {
        /// <summary>
        /// Nodes one evaluation may visit. A lane is a DAG walked as a tree, so a
        /// shared subexpression is visited once per path: a refract is a few
        /// dozen, and anything past this is not one.
        /// </summary>
        private const int Budget = 512;

        private readonly List<(HlslTreeNode Node, double Value)> _variables = [];
        private int _left;

        public double? Of(HlslTreeNode node)
        {
            _left = Budget;
            return Evaluate(node);
        }

        private double Variable(HlslTreeNode node)
        {
            foreach ((HlslTreeNode known, double value) in _variables)
            {
                if (NodeGrouper.AreNodesEquivalent(known, node))
                {
                    return value;
                }
            }
            // Positive and away from 1, so that 1 / x and x * x tell values apart.
            double drawn = 0.55 + ((sample * 7 + _variables.Count * 5) % 13) * 0.15;
            _variables.Add((node, drawn));
            return drawn;
        }

        private double? Evaluate(HlslTreeNode node)
        {
            if (--_left < 0)
            {
                return null;
            }
            if (given(node) is double value)
            {
                return value;
            }
            double? Input(int index) => Evaluate(node.Inputs[index]);
            switch (node)
            {
                case ConstantNode constant:
                    return constant.Value;
                case AddOperation:
                    return Input(0) + Input(1);
                case SubtractOperation:
                    return Input(0) - Input(1);
                case MultiplyOperation:
                    return Input(0) * Input(1);
                case DivisionOperation:
                    return Input(0) / Input(1);
                case MultiplyAddOperation:
                    return Input(0) * Input(1) + Input(2);
                case NegateOperation:
                    return -Input(0);
                case AbsoluteOperation:
                    return Input(0) is double absolute ? Math.Abs(absolute) : null;
                case SquareRootOperation:
                    return Input(0) is double root ? Math.Sqrt(root) : null;
                case ReciprocalOperation:
                    return 1 / Input(0);
                case CompareOperation:
                    // Only the branch taken: the other may be the root of a negative.
                    return Input(0) is double tested ? (tested >= 0 ? Input(1) : Input(2)) : null;
                case MoveConditionalOperation:
                    return Input(0) is double condition ? (condition != 0 ? Input(1) : Input(2)) : null;
                case GreaterEqualOperation:
                    return Input(0) is double left && Input(1) is double right ? (left >= right ? 1 : 0) : null;
                case StepOperation:
                    // step(edge, x) is `x >= edge ? 1 : 0`.
                    return Input(0) is double edge && Input(1) is double stepped ? (stepped >= edge ? 1 : 0) : null;
                case ComparisonNode { IsInteger: false } comparison:
                    {
                        if (Input(0) is not double a || Input(1) is not double b)
                        {
                            return null;
                        }
                        bool? holds = comparison.Comparison switch
                        {
                            IfComparison.GT => a > b,
                            IfComparison.GE => a >= b,
                            IfComparison.LT => a < b,
                            IfComparison.LE => a <= b,
                            IfComparison.EQ => a == b,
                            IfComparison.NE => a != b,
                            _ => null,
                        };
                        return holds is bool h ? (h ? 1 : 0) : null;
                    }
                default:
                    return Variable(node);
            }
        }
    }

    /// <summary>The nodes under a lane, not into a dot's operands, which are its leaves.</summary>
    private static List<HlslTreeNode> Descendants(HlslTreeNode root)
    {
        var seen = HlslTreeNode.NewNodeSet();
        var result = new List<HlslTreeNode>();
        var pending = new Stack<HlslTreeNode>([root]);
        while (pending.Count != 0 && result.Count < 256)
        {
            HlslTreeNode node = pending.Pop();
            if (!seen.Add(node))
            {
                continue;
            }
            result.Add(node);
            if (node is DotProductOperation)
            {
                continue;
            }
            foreach (HlslTreeNode input in node.Inputs)
            {
                pending.Push(input);
            }
        }
        return result;
    }
}
