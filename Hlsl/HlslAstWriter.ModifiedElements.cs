using HlslDecompiler.DirectXShaderModel;
using HlslDecompiler.Hlsl.FlowControl;
using System.Collections.Generic;
using System.Linq;

namespace HlslDecompiler.Hlsl;

/// <summary>
/// An element loaded whole, changed and stored back, written as the source has
/// it: the element named as its struct, its changed members assigned, the
/// struct stored.
///
///     P t0 = ps[i];
///     t0.pos = t0.vel * dt + t0.pos;
///     t0.vel = ... ? -t0.vel : t0.vel;
///     ps[i] = t0;
///
/// A variable stored as a member takes the member's name where nothing after
/// its assignment reads the member's old value; a member computed in the store
/// is assigned there, ordered by what each reads. Anything else is written a
/// member at a time, as before.
/// </summary>
public partial class HlslAstWriter
{
    private sealed class ModifiedElement
    {
        public RegisterKey Key;
        // The buffer stored to, an IndexedResourceNode for an array's element
        // picked at run time (`pools[pool][i] = t0`).
        public RegisterInputNode Resource;
        public HlslTreeNode Address;
        public HlslTreeNode[] Loads;
        public HlslTreeNode[] Values;
        public int FirstStore;
        public int LastStore;
        // The stores, by statement index, and the dwords each writes.
        public Dictionary<int, List<int>> StoreDwords = [];
        // Per dword, the assignment that becomes the member's.
        public Dictionary<int, TempAssignmentNode> Coalesced = [];
        // Variables assigned just a load: read as the struct's lane.
        public List<(int Dword, TempAssignmentNode Assignment)> Aliases = [];
        // Per store, the members it assigns, as dwords, in order.
        public Dictionary<int, List<int[]>> StoreMembers = [];
        public TempVariableNode[] Lanes;
    }

    private readonly Dictionary<IStatement, ModifiedElement> _elementDeclarations =
        new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<IStatement, ModifiedElement> _elementStores =
        new(ReferenceEqualityComparer.Instance);

    // What a statement writes: outputs it does not pass through.
    private static IEnumerable<HlslTreeNode> FreshOutputs(IStatement statement)
    {
        return statement.Outputs
            .Where(o => !(statement.Inputs.TryGetValue(o.Key, out HlslTreeNode input) && ReferenceEquals(input, o.Value)))
            .Select(o => o.Value)
            .Where(value => value != null);
    }

    // Nodes reached from the roots, stopping at variables and at assignments
    // other than the given ones: a variable is read by name.
    private static HashSet<HlslTreeNode> ReadsFrom(IEnumerable<HlslTreeNode> roots, HashSet<HlslTreeNode> own)
    {
        HashSet<HlslTreeNode> reads = HlslTreeNode.NewNodeSet();
        var stack = new Stack<HlslTreeNode>(roots.Where(root => root != null));
        while (stack.Count != 0)
        {
            HlslTreeNode node = stack.Pop();
            if (!reads.Add(node)
                || node is TempVariableNode
                || node is TempAssignmentNode && !own.Contains(node))
            {
                continue;
            }
            foreach (HlslTreeNode input in node.Inputs)
            {
                stack.Push(input);
            }
        }
        return reads;
    }

    // Everything a statement, and any statement inside it, reads.
    private static HashSet<HlslTreeNode> NestedStatementReads(IStatement statement)
    {
        HashSet<HlslTreeNode> reads = HlslTreeNode.NewNodeSet();
        new StatementVisitor([statement]).Visit(inner =>
        {
            List<HlslTreeNode> fresh = [.. FreshOutputs(inner)];
            HashSet<HlslTreeNode> own = HlslTreeNode.NewNodeSet();
            own.UnionWith(fresh.OfType<TempAssignmentNode>());
            reads.UnionWith(ReadsFrom(fresh.Concat(inner.HeldNodes), own));
        });
        return reads;
    }

    private bool IsElementStore(IStatement statement, out StoreStructuredStatement store, out RegisterKey key)
    {
        key = null;
        store = statement as StoreStructuredStatement;
        if (store is not
            {
                IsRaw: false, IsGroupShared: false, VectorLane: < 0,
                Destination: RegisterInputNode destination,
                ByteOffset: null or ConstantNode,
            })
        {
            return false;
        }
        key = destination.RegisterComponentKey.RegisterKey;
        return !_registers.IsDwordAddressedThreadGroupSharedMemory(key)
            && _registers.FindStructuredBuffer(key) is ResourceDefinition buffer
            && buffer.ElementType?.MemberInfo is { Count: > 0 }
            && GetStructuredElementTypeName(buffer) != null;
    }

    private void PlanModifiedElements(IList<IStatement> statements)
    {
        List<HashSet<HlslTreeNode>> reads = null;
        for (int k = 0; k < statements.Count; k++)
        {
            if (!IsElementStore(statements[k], out StoreStructuredStatement first, out RegisterKey key))
            {
                continue;
            }
            reads ??= [.. statements.Select(NestedStatementReads)];
            HlslTreeNode address = Reduce(first.Address);
            int words = _registers.GetStructuredElementWords(key);
            var values = new HlslTreeNode[words];
            var storeDwords = new Dictionary<int, List<int>>();
            int last = k;
            bool overlaps = false;
            // The element's stores, plain assignments between them.
            for (int s = k; s < statements.Count && !overlaps; s++)
            {
                if (statements[s] is AssignmentStatement)
                {
                    continue;
                }
                if (!IsElementStore(statements[s], out StoreStructuredStatement store, out RegisterKey storeKey)
                    || !storeKey.Equals(key)
                    // One element of a buffer array: by the same index.
                    || !NodeGrouper.SameResourceIndex((RegisterInputNode)store.Destination, (RegisterInputNode)first.Destination)
                    || !NodeGrouper.AreNodesEquivalent(Reduce(store.Address), address))
                {
                    break;
                }
                storeDwords[s] = [];
                for (int i = 0; i < store.Values.Length; i++)
                {
                    int dword = store.ElementByteOffset / 4 + store.Components[i];
                    if (dword >= words || values[dword] != null)
                    {
                        overlaps = true;
                        break;
                    }
                    values[dword] = Reduce(store.Values[i]);
                    storeDwords[s].Add(dword);
                }
                last = s;
            }
            int firstStore = k;
            k = System.Math.Max(k, last);
            if (overlaps || TryPlanModifiedElement(statements, reads, key, (RegisterInputNode)first.Destination, address,
                values, firstStore, last,
                storeDwords) is not ModifiedElement plan)
            {
                continue;
            }
            foreach (int store in storeDwords.Keys)
            {
                _elementStores[statements[store]] = plan;
            }
        }
    }

    // A load of dword d made from one of the same row (a load's 16 bytes), its
    // lane the dword's; null where the row has none.
    private static HlslTreeNode LoadBeside(HlslTreeNode[] loads, int d)
    {
        if (loads.OfType<LoadStructuredNode>().FirstOrDefault(load => load.ElementByteOffset == d / 4 * 16
                && load.Inputs[2] is RegisterInputNode) is not LoadStructuredNode sibling)
        {
            return null;
        }
        var resource = (RegisterInputNode)sibling.Inputs[2];
        var lane = new RegisterComponentKey(resource.RegisterComponentKey.RegisterKey, d % 4);
        HlslTreeNode laneResource = resource is IndexedResourceNode indexed
            ? new IndexedResourceNode(lane, indexed.Index)
            : new RegisterInputNode(lane);
        return sibling.CloneReading([sibling.Address, sibling.ByteOffset, laneResource]);
    }

    private ModifiedElement TryPlanModifiedElement(IList<IStatement> statements, List<HashSet<HlslTreeNode>> reads,
        RegisterKey key, RegisterInputNode destination, HlslTreeNode address, HlslTreeNode[] values,
        int firstStore, int lastStore,
        Dictionary<int, List<int>> storeDwords)
    {
        int words = values.Length;
        // The element as this function reads it before the store: the one stored
        // to, or another of the same struct (`ps[i + n] = p`, `dst[i] = p`).
        List<(RegisterKey Key, RegisterInputNode Resource, HlslTreeNode Address, HlslTreeNode[] Loads, int First, bool Valid)> elements = [];
        for (int s = 0; s <= lastStore; s++)
        {
            foreach (LoadStructuredNode load in reads[s].OfType<LoadStructuredNode>())
            {
                if (load is not { IsRaw: false, IsGroupShared: false }
                    || load.Inputs[2] is not RegisterInputNode resource
                    || _registers.GetStructuredElementWords(resource.RegisterComponentKey.RegisterKey) != words)
                {
                    continue;
                }
                RegisterKey loadKey = resource.RegisterComponentKey.RegisterKey;
                int e = elements.FindIndex(element => element.Key.Equals(loadKey)
                    && NodeGrouper.SameResourceIndex(element.Resource, resource)
                    && NodeGrouper.AreNodesEquivalent(element.Address, load.Address));
                if (e < 0)
                {
                    elements.Add((loadKey, resource, load.Address, new HlslTreeNode[words], s, true));
                    e = elements.Count - 1;
                }
                int dword = load.ElementByteOffset / 4 + resource.RegisterComponentKey.ComponentIndex;
                HlslTreeNode[] lanes = elements[e].Loads;
                if (dword >= words || lanes[dword] != null && !ReferenceEquals(lanes[dword], load))
                {
                    elements[e] = elements[e] with { Valid = false };
                    continue;
                }
                lanes[dword] = load;
            }
        }
        // The element stored to, but for members it neither reads nor stores: fxc
        // left out the copy of one the source kept (`a.size = b.size` of the one
        // stored to). Read whole, it is stored back as it was, and fxc leaves the
        // copy out again.
        for (int e = 0; e < elements.Count; e++)
        {
            var element = elements[e];
            if (element.Valid && element.Key.Equals(key)
                && NodeGrouper.SameResourceIndex(element.Resource, destination)
                && NodeGrouper.AreNodesEquivalent(element.Address, address)
                && element.Loads.Any(load => load == null))
            {
                for (int d = 0; d < words; d++)
                {
                    if (element.Loads[d] == null && values[d] == null)
                    {
                        element.Loads[d] = LoadBeside(element.Loads, d);
                    }
                }
            }
        }
        string typeName = GetStructuredElementTypeName(_registers.FindStructuredBuffer(key));
        var whole = elements.Where(element => element.Valid
            && element.Loads.All(load => load != null)
            && _compiler.WholeStructuredElement(element.Loads) is RegisterKey source
            && GetStructuredElementTypeName(_registers.FindStructuredBuffer(source)) == typeName).ToList();
        var inPlace = whole.Where(element => element.Key.Equals(key)
            && NodeGrouper.SameResourceIndex(element.Resource, destination)
            && NodeGrouper.AreNodesEquivalent(element.Address, address)).ToList();
        if ((inPlace.Count == 1 ? inPlace : whole) is not [var chosen]
            // A copy writes the whole element: one the store leaves keeps what it held.
            || inPlace.Count == 0 && values.Any(value => value == null)
            || _elementDeclarations.ContainsKey(statements[chosen.First]))
        {
            return null;
        }
        HlslTreeNode[] loads = chosen.Loads;
        int declare = chosen.First;
        // Between the first read and the store, plain assignments only: nothing
        // else writes the buffer or reads inside a block.
        for (int s = declare; s < firstStore; s++)
        {
            if (statements[s] is not AssignmentStatement)
            {
                return null;
            }
        }
        // The old value of each dword: its load, and variables assigned just it.
        var old = new HashSet<HlslTreeNode>[words];
        for (int d = 0; d < words; d++)
        {
            old[d] = HlslTreeNode.NewNodeSet();
            old[d].Add(loads[d]);
        }
        foreach (IStatement statement in statements)
        {
            foreach (TempAssignmentNode alias in FreshOutputs(statement).OfType<TempAssignmentNode>())
            {
                int d = System.Array.FindIndex(loads, load => ReferenceEquals(load, alias.Value));
                if (d >= 0)
                {
                    old[d].Add(alias);
                    old[d].Add(alias.TempVariable);
                }
            }
        }
        bool ReadAfter(int d, int statement)
        {
            for (int s = statement + 1; s < statements.Count; s++)
            {
                if (reads[s].Overlaps(old[d]))
                {
                    return true;
                }
            }
            return false;
        }

        var plan = new ModifiedElement
        {
            Key = key, Resource = destination, Address = address, Loads = loads, Values = values,
            FirstStore = firstStore, LastStore = lastStore, StoreDwords = storeDwords,
        };
        List<int> atStore = [];
        for (int d = 0; d < words; d++)
        {
            if (values[d] == null || old[d].Contains(values[d]))
            {
                continue;
            }
            if (values[d] is TempVariableNode variable
                && values.Count(value => ReferenceEquals(value, variable)) == 1
                && CoalescedAssignment(statements, variable, declare, lastStore) is (TempAssignmentNode assignment, int at)
                && !ReadAfter(d, at)
                // Nothing else the statement writes reads the old value.
                && FreshOutputs(statements[at]).All(output => ReferenceEquals(output, assignment)
                    || !ReadsFrom([output is TempAssignmentNode other ? other.Value : output], HlslTreeNode.NewNodeSet())
                        .Overlaps(old[d])))
            {
                plan.Coalesced[d] = assignment;
                continue;
            }
            if (values[d] is TempVariableNode or TempAssignmentNode
                || ReadAfter(d, storeDwords.First(store => store.Value.Contains(d)).Key))
            {
                return null;
            }
            atStore.Add(d);
        }
        foreach (IStatement statement in statements)
        {
            foreach (TempAssignmentNode alias in FreshOutputs(statement).OfType<TempAssignmentNode>())
            {
                int d = System.Array.FindIndex(loads, load => ReferenceEquals(load, alias.Value));
                // A changed one's too: its reads count as the old value's above.
                if (d >= 0 && !alias.IsReassignment && alias.TempVariable.WritingInstructions.Count <= 1)
                {
                    plan.Aliases.Add((d, alias));
                }
            }
        }
        if (plan.Coalesced.Count == 0 && atStore.Count == 0)
        {
            return null;
        }
        // Each store's members, ordered: after those whose new values they read,
        // before those whose old values they read.
        foreach ((int store, List<int> written) in storeDwords)
        {
            int[] assigned = [.. written.Where(atStore.Contains).Order()];
            if (assigned.Length == 0)
            {
                continue;
            }
            if (OrderMembers(key, assigned, values, old) is not List<int[]> members)
            {
                return null;
            }
            plan.StoreMembers[store] = members;
        }
        _elementDeclarations[statements[declare]] = plan;
        return plan;
    }

    private List<int[]> OrderMembers(RegisterKey key, int[] atStore, HlslTreeNode[] values, HashSet<HlslTreeNode>[] old)
    {
        if (_registers.FindStructuredMemberRuns(key, "t", 0, atStore, forStore: true) is not { } runs)
        {
            return null;
        }
        int[][] members = [.. runs.Select(run => run.Values.Select(v => atStore[v]).ToArray())];
        HashSet<HlslTreeNode>[] memberReads = [.. members.Select(member =>
            ReadsFrom(member.Select(d => values[d]), HlslTreeNode.NewNodeSet()))];
        bool Before(int a, int b) => a != b
            && (members[a].Any(d => memberReads[b].Contains(values[d]))
                || members[b].Any(d => memberReads[a].Overlaps(old[d])));
        var pending = Enumerable.Range(0, members.Length).ToList();
        HashSet<HlslTreeNode> assignedOld = HlslTreeNode.NewNodeSet();
        HashSet<HlslTreeNode> assignedNew = HlslTreeNode.NewNodeSet();
        List<int[]> ordered = [];
        while (pending.Count != 0)
        {
            int next = pending.FindIndex(m => !pending.Any(other => Before(other, m)));
            if (next < 0)
            {
                return null;
            }
            int[] member = members[pending[next]];
            pending.RemoveAt(next);
            // Past the new values it is handed, no old lane assigned before it.
            var seen = HlslTreeNode.NewNodeSet();
            var stack = new Stack<HlslTreeNode>(member.Select(d => values[d]));
            while (stack.Count != 0)
            {
                HlslTreeNode node = stack.Pop();
                if (assignedOld.Contains(node))
                {
                    return null;
                }
                if (assignedNew.Contains(node) || !seen.Add(node)
                    || node is TempVariableNode or TempAssignmentNode)
                {
                    continue;
                }
                foreach (HlslTreeNode input in node.Inputs)
                {
                    stack.Push(input);
                }
            }
            foreach (int d in member)
            {
                assignedOld.UnionWith(old[d]);
                assignedNew.Add(values[d]);
            }
            ordered.Add(member);
        }
        return ordered;
    }

    // The one assignment of a variable, by a statement in [from, to); none
    // anywhere else, a block's included.
    private static (TempAssignmentNode, int)? CoalescedAssignment(IList<IStatement> statements,
        TempVariableNode variable, int from, int to)
    {
        (TempAssignmentNode, int)? found = null;
        int count = 0;
        for (int s = 0; s < statements.Count; s++)
        {
            int at = s;
            new StatementVisitor([statements[s]]).Visit(statement =>
            {
                foreach (TempAssignmentNode assignment in FreshOutputs(statement).OfType<TempAssignmentNode>()
                    .Where(assignment => ReferenceEquals(assignment.TempVariable, variable)))
                {
                    count++;
                    found = ReferenceEquals(statement, statements[at]) ? (assignment, at) : null;
                }
            });
        }
        return count == 1 && found is (TempAssignmentNode one, int index)
            && index >= from && index < to && !one.IsReassignment
            ? found
            : null;
    }

    private void DeclareModifiedElement(ModifiedElement plan, IList<IStatement> statements)
    {
        TempVariableNode[] lanes = CreateTempVariables(plan.Loads);
        plan.Lanes = lanes;
        HlslTreeNode[] declaration = [.. plan.Loads.Select((load, d) => (HlslTreeNode)NameSubexpression(load, lanes[d]))];
        new StatementVisitor(statements).Visit(statement =>
        {
            for (int d = 0; d < lanes.Length; d++)
            {
                statement.ReplaceHeldNode(plan.Loads[d], lanes[d]);
                foreach (var map in new[] { statement.Outputs, statement.Inputs })
                {
                    foreach (var key in map.Where(o => ReferenceEquals(o.Value, plan.Loads[d])).Select(o => o.Key).ToList())
                    {
                        map[key] = lanes[d];
                    }
                }
            }
        });
        // Each lane typed as its member.
        for (int d = 0; d < lanes.Length; d++)
        {
            TypeAsMember(lanes[d], plan.Key, d);
        }
        // A copy of an unchanged lane is the lane: its readers read the struct's.
        foreach ((int d, TempAssignmentNode alias) in plan.Aliases)
        {
            Rewire(alias.TempVariable, lanes[d]);
            Rewire(alias, lanes[d]);
            new StatementVisitor(statements).Visit(statement =>
            {
                statement.ReplaceHeldNode(alias.TempVariable, lanes[d]);
                statement.ReplaceHeldNode(alias, lanes[d]);
                foreach (var map in new[] { statement.Outputs, statement.Inputs })
                {
                    foreach (var key in map.Where(o => ReferenceEquals(o.Value, alias)
                        || ReferenceEquals(o.Value, alias.TempVariable)).Select(o => o.Key).ToList())
                    {
                        map[key] = lanes[d];
                    }
                }
            });
        }
        WriteLine(CompileAssignment(declaration));
        foreach ((int d, TempAssignmentNode assignment) in plan.Coalesced)
        {
            TempVariableNode variable = assignment.TempVariable;
            variable.DeclarationIndex = lanes[d].DeclarationIndex;
            variable.ComponentIndex = d;
            variable.VariableSize = lanes.Length;
            variable.StructuredElementOf = lanes[d].StructuredElementOf;
            TypeAsMember(variable, plan.Key, d);
            assignment.IsReassignment = true;
            _declaredVariables.Add(variable);
        }
    }

    private void TypeAsMember(TempVariableNode lane, RegisterKey key, int dword)
    {
        lane.IsInteger = _registers.IsIntegerStructuredMember(key, dword * 4) ?? lane.IsInteger;
        lane.IsUnsigned = lane.IsInteger && _registers.IsUnsignedStructuredMember(key, dword * 4) == true;
        lane.IsBits = false;
    }

    /// <summary>
    /// Splits a group assigning struct lanes at its members: `t0.pos = ...;
    /// t0.life = ...;`, not one constructor on the left.
    /// </summary>
    private List<HlslTreeNode[]> SplitStructMembers(List<HlslTreeNode[]> groups)
    {
        List<HlslTreeNode[]> split = [];
        foreach (HlslTreeNode[] group in groups)
        {
            if (group.Length < 2
                || group.Any(node => node is not TempAssignmentNode { IsReassignment: true, TempVariable.StructuredElementOf: not null })
                || ((TempAssignmentNode)group[0]).TempVariable is not { StructuredElementOf: RegisterKey key, Siblings: null } first
                || group.Any(node => ((TempAssignmentNode)node).TempVariable.DeclarationIndex != first.DeclarationIndex)
                || _registers.FindStructuredMemberRuns(key, "t", 0,
                    [.. group.Select(node => ((TempAssignmentNode)node).TempVariable.ComponentIndex)], forStore: true)
                    is not { Count: > 1 } runs)
            {
                split.Add(group);
                continue;
            }
            split.AddRange(runs.Select(run => run.Values.Select(v => group[v]).ToArray()));
        }
        return split;
    }

    private void WriteModifiedElementStore(ModifiedElement plan, int store)
    {
        string name = $"{_registers.TemporaryPrefix}{plan.Lanes[0].DeclarationIndex}";
        if (plan.StoreMembers.TryGetValue(store, out List<int[]> members))
        {
            int[] atStore = [.. members.SelectMany(member => member).Order()];
            foreach (int[] member in members)
            {
                List<HlslTreeNode[]> roots = [[.. member.Select(d => plan.Values[d])]];
                WriteSharedSubexpressions(roots);
                HlslTreeNode[] memberValues = roots[0];
                int[] indices = [.. member.Select(d => System.Array.IndexOf(atStore, d))];
                string target = _registers.FindStructuredMemberRuns(plan.Key, name, 0, atStore, forStore: true)
                    .First(run => run.Values.SequenceEqual(indices)).Name;
                bool? holdsIntegers = _registers.IsIntegerStructuredMember(plan.Key, member[0] * 4);
                bool holdsUnsigned = _registers.IsUnsignedStructuredMember(plan.Key, member[0] * 4) == true;
                WriteStore(target, memberValues, v => CompileStoredValue(v, holdsIntegers, holdsUnsigned));
                // Read from here on as the member it now is.
                foreach (int d in member)
                {
                    if (plan.Values[d] is ConstantNode or RegisterInputNode)
                    {
                        continue;
                    }
                    var lane = new TempVariableNode
                    {
                        DeclarationIndex = plan.Lanes[d].DeclarationIndex,
                        ComponentIndex = d,
                        VariableSize = plan.Lanes.Length,
                        StructuredElementOf = plan.Lanes[d].StructuredElementOf,
                    };
                    TypeAsMember(lane, plan.Key, d);
                    Rewire(plan.Values[d], lane);
                }
            }
        }
        if (store == plan.LastStore)
        {
            string buffer = DestinationName(plan.Resource);
            WriteLine($"{buffer}[{_compiler.CompileAsInteger([plan.Address])}] = {name};");
        }
    }
}
