using HlslDecompiler.Hlsl.FlowControl;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace HlslDecompiler.Hlsl;

/// <summary>
/// A value fxc computed again, read from the variable that holds it: a shadow
/// filter's taps around `float2 t2 = float2(0.5, -0.5) * t1.xy + 0.5;` read
/// `t2.x + texel.x`, not `0.5 * t1.x + 0.5 + texel.x`. fxc had made the base
/// coordinate twice and one lane a third time from a mul and an add; the HLSL
/// for each is the same text, so reading the name changes nothing fxc sees but
/// the repetition.
///
/// Only arithmetic over constants, non-temp registers and variables assigned
/// once; read only in the block the name is declared in, and the blocks inside
/// it, so the name is in scope and holds the value wherever it is read later.
/// </summary>
public partial class HlslAstWriter
{
    // A named value's structure, by the variable lane that holds it.
    private readonly Dictionary<string, (HlslTreeNode Value, TempVariableNode Lane)> _namedStructures = [];
    // Variables assigned once in the function, by statements or by naming.
    private HashSet<HlslTreeNode> _assignedOnce;
    private readonly Dictionary<HlslTreeNode, int> _structureIds = new(ReferenceEqualityComparer.Instance);

    private void ResetNamedStructures(IList<IStatement> statements)
    {
        _namedStructures.Clear();
        _structureIds.Clear();
        var counts = new Dictionary<HlslTreeNode, int>(ReferenceEqualityComparer.Instance);
        new StatementVisitor(statements).Visit(statement =>
        {
            foreach (TempAssignmentNode assignment in FreshOutputs(statement).OfType<TempAssignmentNode>())
            {
                counts[assignment.TempVariable] = counts.GetValueOrDefault(assignment.TempVariable) + 1;
            }
        });
        _assignedOnce = HlslTreeNode.NewNodeSet();
        _assignedOnce.UnionWith(counts.Where(c => c.Value == 1).Select(c => c.Key));
        // Assigned by no statement: made by naming, once.
        _multiplyAssigned = HlslTreeNode.NewNodeSet();
        _multiplyAssigned.UnionWith(counts.Where(c => c.Value > 1).Select(c => c.Key));
    }

    private HashSet<HlslTreeNode> _multiplyAssigned = HlslTreeNode.NewNodeSet();

    private bool IsStableVariable(TempVariableNode variable) =>
        variable.StructuredElementOf == null && variable.Siblings == null
        && !_multiplyAssigned.Contains(variable)
        && variable.WritingInstructions.Count <= 1;

    private string Structure(HlslTreeNode node, Dictionary<HlslTreeNode, string> memo, int depth = 0)
    {
        if (depth > 24)
        {
            return null;
        }
        if (memo.TryGetValue(node, out string known))
        {
            return known;
        }
        string Of(HlslTreeNode input) => Structure(input, memo, depth + 1);
        string Commutative(string op, HlslTreeNode a, HlslTreeNode b)
        {
            string x = Of(a), y = Of(b);
            return x == null || y == null ? null
                : string.CompareOrdinal(x, y) <= 0 ? $"{op}({x},{y})" : $"{op}({y},{x})";
        }
        string result = node switch
        {
            ConstantNode constant => constant.IntegerValue is int integer
                ? $"I{integer}"
                : $"F{constant.Value.ToString("R", CultureInfo.InvariantCulture)}",
            RegisterInputNode register when !register.RegisterComponentKey.RegisterKey.IsTempRegister
                => $"R{register.RegisterComponentKey}",
            TempVariableNode variable when IsStableVariable(variable)
                => $"V{(_structureIds.TryGetValue(variable, out int id) ? id : _structureIds[variable] = _structureIds.Count)}",
            AddOperation add => Commutative("+", add.Inputs[0], add.Inputs[1]),
            MultiplyOperation multiply => Commutative("*", multiply.Inputs[0], multiply.Inputs[1]),
            MultiplyAddOperation mad => Of(mad.Inputs[0]) is string f1 && Of(mad.Inputs[1]) is string f2
                && Of(mad.Inputs[2]) is string addend
                ? (string.CompareOrdinal(string.CompareOrdinal(f1, f2) <= 0 ? $"*({f1},{f2})" : $"*({f2},{f1})", addend) <= 0
                    ? $"+({(string.CompareOrdinal(f1, f2) <= 0 ? $"*({f1},{f2})" : $"*({f2},{f1})")},{addend})"
                    : $"+({addend},{(string.CompareOrdinal(f1, f2) <= 0 ? $"*({f1},{f2})" : $"*({f2},{f1})")})")
                : null,
            SubtractOperation subtract => Of(subtract.Inputs[0]) is string a && Of(subtract.Inputs[1]) is string b
                ? $"-({a},{b})" : null,
            DivisionOperation divide => Of(divide.Inputs[0]) is string n && Of(divide.Inputs[1]) is string d
                ? $"/({n},{d})" : null,
            NegateOperation negate => Of(negate.Inputs[0]) is string v ? $"neg({v})" : null,
            _ => null,
        };
        memo[node] = result;
        return result;
    }

    // After a group is written: its values, by structure, are its lanes.
    private void RecordNamedStructures(HlslTreeNode[] group)
    {
        var memo = new Dictionary<HlslTreeNode, string>(ReferenceEqualityComparer.Instance);
        foreach (HlslTreeNode node in group)
        {
            if (node is not TempAssignmentNode { IsReassignment: false } assignment
                || !IsStableVariable(assignment.TempVariable)
                || assignment.Value is not Operation
                || Structure(assignment.Value, memo) is not string structure)
            {
                continue;
            }
            _namedStructures.TryAdd(structure, (assignment.Value, assignment.TempVariable));
        }
    }

    // The names recorded when a block starts, restored when it ends: a name
    // declared in a loop or a branch is out of scope after it. Inside a loop
    // body a name is assigned again each iteration before any later read in it,
    // as its leaves are constants, inputs and variables assigned once.
    private Dictionary<string, (HlslTreeNode Value, TempVariableNode Lane)> SaveNamedStructures() =>
        new(_namedStructures);

    private void RestoreNamedStructures(Dictionary<string, (HlslTreeNode Value, TempVariableNode Lane)> saved)
    {
        _namedStructures.Clear();
        foreach (var entry in saved)
        {
            _namedStructures[entry.Key] = entry.Value;
        }
    }

    // Before a group is written: what it computes again, read from the name.
    private void ReadNamedStructures(HlslTreeNode[] group)
    {
        if (_namedStructures.Count == 0)
        {
            return;
        }
        var memo = new Dictionary<HlslTreeNode, string>(ReferenceEqualityComparer.Instance);
        var seen = HlslTreeNode.NewNodeSet();
        var pending = new Stack<HlslTreeNode>(group.Select(node => node is TempAssignmentNode a ? a.Value : node));
        // A value assigned whole stays its own: read by name, it is a copy
        // (`int2 t2 = t1;`), one name for another.
        HashSet<HlslTreeNode> assigned = HlslTreeNode.NewNodeSet();
        assigned.UnionWith(group.OfType<TempAssignmentNode>().Select(a => a.Value));
        while (pending.Count != 0)
        {
            HlslTreeNode node = pending.Pop();
            if (!seen.Add(node) || node is TempVariableNode or TempAssignmentNode)
            {
                continue;
            }
            if (node is Operation && !assigned.Contains(node)
                && Structure(node, memo) is string structure
                && _namedStructures.TryGetValue(structure, out var named)
                && !ReferenceEquals(named.Value, node)
                && ValueTypes.IsIntegerValue(node) == ValueTypes.IsIntegerValue(named.Value))
            {
                Rewire(node, named.Lane);
                for (int i = 0; i < group.Length; i++)
                {
                    if (ReferenceEquals(group[i], node))
                    {
                        group[i] = named.Lane;
                    }
                }
                continue;
            }
            foreach (HlslTreeNode input in node.Inputs)
            {
                pending.Push(input);
            }
        }
    }
}
