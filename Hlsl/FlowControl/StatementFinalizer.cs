using HlslDecompiler.DirectXShaderModel;
using System;
using System.Collections.Generic;
using System.Linq;

namespace HlslDecompiler.Hlsl.FlowControl;

public class StatementFinalizer
{
    private IList<IStatement> _statements;
    private bool _hasReturnValue;
    // With an output struct, an if/else at the end can share one return after it;
    // without, each branch returns its own value.
    private readonly bool _hasOutputStruct;
    private readonly IntegerOperandAnalysis _integerOperandAnalysis;
    private readonly ISet<HlslTreeNode> _doubleValues;
    // Registers the caller reads on return (a linkage body's result); kept alive.
    private readonly HashSet<RegisterKey> _liveOut;

    // Per break/continue, the keys its loop carries out to a reader. Computed
    // before lowering destroys the evidence; see FindCarriedByJump.
    private readonly Dictionary<IStatement, HashSet<RegisterComponentKey>> _carriedByJump =
        new(ReferenceEqualityComparer.Instance);

    private StatementFinalizer(IList<IStatement> statements, bool hasReturnValue,
        bool hasOutputStruct, IntegerOperandAnalysis integerOperandAnalysis,
        ISet<HlslTreeNode> doubleValues, IEnumerable<RegisterKey> liveOut)
    {
        _statements = statements;
        _hasReturnValue = hasReturnValue;
        _hasOutputStruct = hasOutputStruct;
        _integerOperandAnalysis = integerOperandAnalysis;
        _doubleValues = doubleValues ?? new HashSet<HlslTreeNode>();
        _liveOut = liveOut == null ? [] : [.. liveOut];
    }

    public static void Finalize(IList<IStatement> statements, bool hasReturnValue,
        bool hasOutputStruct = false, IntegerOperandAnalysis integerOperandAnalysis = null,
        ISet<HlslTreeNode> doubleValues = null, IEnumerable<RegisterKey> liveOut = null)
    {
        var finalizer = new StatementFinalizer(statements, hasReturnValue, hasOutputStruct,
            integerOperandAnalysis, doubleValues, liveOut);
        finalizer.FinalizeStatements();
    }

    // Output lanes joined across an if and returned after later statements: no
    // graph node reads them, the return does.
    private readonly Dictionary<PhiNode, IfStatement> _returnedOutputJoins =
        new(ReferenceEqualityComparer.Instance);

    private void FinalizeStatements()
    {
        FindReturnedOutputJoins();
        // Removes map entries and graph edges, no held node.
        _namedHolderCounts = CountNamedHolders();
        RemoveUnusedAssignmentInputOutput();
        FindCarriedByJump();
        _namedHolderCounts = null;
        // No statement is added or removed until the returns are set.
        _storesAndJumps = FindStatements(statement =>
            statement is IndexableTempStoreStatement or BreakStatement or ContinueStatement);
        _slotHolders = FindStatements(statement => statement.HeldSlots.Any());
        _namedSlotHolders = FindStatements(statement => statement.HeldSlots.Any(slot => slot.IsNamed));
        // The removal only removes from the maps and changes no held node, so who
        // held a node at the start still covers everyone who holds it.
        _mapHolders = StatementsByMapValue();
        _namedHolderCounts = CountNamedHolders();
        RemoveUnusedAssignments(_statements);
        _mapHolders = null;
        _namedHolderCounts = null;
        IndexMapsByValue();
        InsertTempVariableAssignments(_statements);
        _storesAndJumps = null;
        _slotHolders = null;
        _namedSlotHolders = null;
        _mapsByValue = null;
        LowerResolvedPhis();
        LoopRecovery.Recover(_statements);
        if (_hasReturnValue)
        {
            LowerReturnedOutputJoins();
        }
        NameOutputLoadsBeforeWrites();
        SetReturnStatement(_statements);
        SplitUncarriedLoopValues();
        CoalesceCopies();
        RemoveRedundantLoopResets();
        RemoveDeadReassignments();
        LocalizeDeadJoins();
        ReuseNamedProducts();
    }

    /// <summary>
    /// A product named once and computed again later in its scope, inside a sum,
    /// reads the name: `t2 + L` for fxc's `mad r9, r3, r0.w, L` in a loop, beside
    /// the `mul r4, r0.w, r3` named t2 before it, not `t0 * t3 + L`.
    /// </summary>
    private void ReuseNamedProducts()
    {
        var assignments = new Dictionary<TempVariableNode, List<(IStatement Statement, TempAssignmentNode Assignment)>>(
            ReferenceEqualityComparer.Instance);
        List<IStatement> all = [];
        new StatementVisitor(_statements).Visit(statement =>
        {
            all.Add(statement);
            foreach (HlslTreeNode output in statement.Outputs.Values)
            {
                if (output is TempAssignmentNode assignment
                    && !(statement.Inputs.TryGetValue(
                        statement.Outputs.First(o => ReferenceEquals(o.Value, output)).Key, out HlslTreeNode input)
                        && ReferenceEquals(input, output)))
                {
                    if (!assignments.TryGetValue(assignment.TempVariable, out var list))
                    {
                        assignments[assignment.TempVariable] = list = [];
                    }
                    if (!list.Any(a => ReferenceEquals(a.Assignment, assignment)))
                    {
                        list.Add((statement, assignment));
                    }
                }
            }
        });
        HlslTreeNode ValueOf(HlslTreeNode node) =>
            node is TempVariableNode variable && assignments.TryGetValue(variable, out var list) && list.Count == 1
                ? list[0].Assignment.Value
                : node;
        bool Same(HlslTreeNode a, HlslTreeNode b) =>
            ReferenceEquals(a, b) || ReferenceEquals(ValueOf(a), ValueOf(b))
            || (a is ConstantNode ca && b is ConstantNode cb && ca.Value == cb.Value);
        static IEnumerable<HlslTreeNode> Roots(IStatement statement) =>
            statement.Outputs.Values.Concat(statement.HeldNodes).Where(node => node != null);
        static HashSet<HlslTreeNode> ReachableFrom(IEnumerable<IStatement> statements)
        {
            HashSet<HlslTreeNode> seen = HlslTreeNode.NewNodeSet();
            Stack<HlslTreeNode> stack = new(statements.SelectMany(Roots));
            while (stack.Count != 0)
            {
                HlslTreeNode node = stack.Pop();
                if (seen.Add(node))
                {
                    foreach (HlslTreeNode input in node.Inputs)
                    {
                        stack.Push(input);
                    }
                }
            }
            return seen;
        }

        foreach ((TempVariableNode variable, var list) in assignments)
        {
            if (list.Count != 1 || list[0].Assignment.Value is not MultiplyOperation product
                || product.Inputs.Count != 2 || variable.IsInteger
                || FindPlace(_statements, list[0].Statement) is not (IList<IStatement> body, int index))
            {
                continue;
            }
            List<IStatement> inScope = [];
            new StatementVisitor([.. body.Skip(index + 1)]).Visit(inScope.Add);
            HashSet<IStatement> scoped = new(inScope, ReferenceEqualityComparer.Instance);
            HashSet<HlslTreeNode> outside = ReachableFrom(all.Where(statement => !scoped.Contains(statement)));
            List<MultiplyOperation> again = [.. ReachableFrom(inScope).OfType<MultiplyOperation>()
                .Where(other => !ReferenceEquals(other, product) && !outside.Contains(other)
                    && other.Inputs.Count == 2
                    && other.Outputs.Count != 0
                    && other.Outputs.All(reader => reader is AddOperation or SubtractOperation)
                    && ((Same(other.Inputs[0], product.Inputs[0]) && Same(other.Inputs[1], product.Inputs[1]))
                        || (Same(other.Inputs[0], product.Inputs[1]) && Same(other.Inputs[1], product.Inputs[0]))))];
            bool SameFactors(HlslTreeNode a, HlslTreeNode b) =>
                (Same(a, product.Inputs[0]) && Same(b, product.Inputs[1]))
                || (Same(a, product.Inputs[1]) && Same(b, product.Inputs[0]));
            // A factor negated, fxc's `mad r1.zw, -r0.xy, r0.w, r1.zw` beside `mul r1.xy,
            // r0.w, r0.xy`: the product subtracted.
            static HlslTreeNode Negated(HlslTreeNode factor) =>
                factor is NegateOperation negate ? negate.Inputs[0] : null;
            bool NegatedFactors(MultiplyAddOperation mad) =>
                Negated(mad.Factor1) is HlslTreeNode first && SameFactors(first, mad.Factor2)
                || Negated(mad.Factor2) is HlslTreeNode second && SameFactors(mad.Factor1, second);
            // fxc's mad: the product read again as one, `a * b + c` becomes `t + c`.
            List<MultiplyAddOperation> fused = [.. ReachableFrom(inScope).OfType<MultiplyAddOperation>()
                .Where(mad => !outside.Contains(mad) && mad.Outputs.Count != 0
                    && (SameFactors(mad.Factor1, mad.Factor2) || NegatedFactors(mad)))];
            foreach (MultiplyAddOperation mad in fused)
            {
                HlslTreeNode sum = !SameFactors(mad.Factor1, mad.Factor2)
                    ? new SubtractOperation(mad.Addend, variable)
                    {
                        SourceInstruction = mad.SourceInstruction,
                        SourceComponent = mad.SourceComponent,
                        MinPrecision = mad.MinPrecision,
                    }
                    : new AddOperation(variable, mad.Addend)
                {
                    SourceInstruction = mad.SourceInstruction,
                    SourceComponent = mad.SourceComponent,
                    MinPrecision = mad.MinPrecision,
                };
                foreach (HlslTreeNode reader in mad.Outputs.ToList())
                {
                    for (int i = 0; i < reader.Inputs.Count; i++)
                    {
                        if (ReferenceEquals(reader.Inputs[i], mad))
                        {
                            reader.Inputs[i] = sum;
                            sum.Outputs.Add(reader);
                        }
                    }
                }
                mad.Outputs.Clear();
                foreach (HlslTreeNode input in mad.Inputs)
                {
                    input.Outputs.Remove(mad);
                }
                foreach (IStatement statement in inScope)
                {
                    foreach (var map in new[] { statement.Inputs, statement.Outputs })
                    {
                        foreach (var entry in map.Where(e => ReferenceEquals(e.Value, mad)).ToList())
                        {
                            map[entry.Key] = sum;
                        }
                    }
                    statement.ReplaceHeldNode(mad, sum);
                }
            }
            foreach (MultiplyOperation other in again)
            {
                foreach (HlslTreeNode reader in other.Outputs.ToList())
                {
                    for (int i = 0; i < reader.Inputs.Count; i++)
                    {
                        if (ReferenceEquals(reader.Inputs[i], other))
                        {
                            reader.Inputs[i] = variable;
                            variable.Outputs.Add(reader);
                        }
                    }
                    other.Outputs.Remove(reader);
                }
            }
        }
    }

    /// <summary>
    /// A variable assigned in one branch only and dead after the if is declared in
    /// that branch rather than above the if. Statements outside the branch revert to
    /// the register's entry value (or nothing). Outermost if first, so each level
    /// restores its own entry value. Runs last so liveness matches the writer's.
    /// </summary>
    private void LocalizeDeadJoins()
    {
        VariableLiveness liveness = VariableLiveness.Analyze(_statements, exact: true);
        List<IfStatement> ifStatements = [];
        new StatementVisitor(_statements).Visit(statement =>
        {
            if (statement is IfStatement ifStatement)
            {
                ifStatements.Add(ifStatement);
            }
        });
        foreach (IfStatement ifStatement in ifStatements)
        {
            foreach (var output in ifStatement.Outputs.ToList())
            {
                if (output.Value is not TempVariableNode variable
                    || (ifStatement.Inputs.TryGetValue(output.Key, out HlslTreeNode entry)
                        && ReferenceEquals(entry, variable))
                    || liveness.MayBeLiveAfter(variable, ifStatement)
                    || IsLoopClauseVariable(variable))
                {
                    continue;
                }
                IList<IStatement> branch = BranchAssigningOnly(ifStatement, variable);
                if (branch == null)
                {
                    continue;
                }
                HashSet<IStatement> inside = new(ReferenceEqualityComparer.Instance);
                new StatementVisitor(branch).Visit(statement => inside.Add(statement));
                new StatementVisitor(_statements).Visit(statement =>
                {
                    if (inside.Contains(statement))
                    {
                        return;
                    }
                    foreach (IDictionary<RegisterComponentKey, HlslTreeNode> map in new[] { statement.Outputs, statement.Inputs })
                    {
                        if (map.TryGetValue(output.Key, out HlslTreeNode held) && ReferenceEquals(held, variable))
                        {
                            if (entry != null)
                            {
                                SetInMap(map, output.Key, entry);
                            }
                            else
                            {
                                map.Remove(output.Key);
                            }
                        }
                    }
                });
                TempAssignmentNode first = null;
                new StatementVisitor(branch).Visit(statement =>
                {
                    first ??= statement.Outputs.Values.OfType<TempAssignmentNode>()
                        .FirstOrDefault(assignment => ReferenceEquals(assignment.TempVariable, variable)
                            && VariableLiveness.Writes(statement).Contains(variable));
                });
                if (first != null)
                {
                    first.IsReassignment = false;
                }
            }
        }
    }

    // The one branch holding every assignment to the variable, or null.
    private IList<IStatement> BranchAssigningOnly(IfStatement ifStatement, TempVariableNode variable)
    {
        List<IStatement> assigning = [];
        new StatementVisitor(_statements).Visit(statement =>
        {
            if (VariableLiveness.Writes(statement).Contains(variable))
            {
                assigning.Add(statement);
            }
        });
        if (assigning.Count == 0)
        {
            return null;
        }
        foreach (IList<IStatement> branch in new[] { ifStatement.TrueBody, ifStatement.FalseBody })
        {
            if (branch == null)
            {
                continue;
            }
            HashSet<IStatement> inside = new(ReferenceEqualityComparer.Instance);
            new StatementVisitor(branch).Visit(statement => inside.Add(statement));
            if (assigning.All(inside.Contains))
            {
                return branch;
            }
        }
        return null;
    }

    /// <summary>
    /// Merges a copy with its source where they never interfere (neither live where
    /// the other is assigned, except at the copies), e.g.
    /// `t1 = t0; for (...) { t1 += c; } t0 = t1;`. All of a statement's lanes or
    /// none, so a vector is never split between two variables.
    /// </summary>
    private void CoalesceCopies()
    {
        bool merged = true;
        while (merged)
        {
            merged = false;
            VariableLiveness liveness = VariableLiveness.Analyze(_statements);
            List<IStatement> statements = [];
            new StatementVisitor(_statements).Visit(statements.Add);
            foreach (IStatement statement in statements.OfType<AssignmentStatement>())
            {
                List<(TempVariableNode Copy, TempVariableNode Source)> copies = [.. statement.Outputs
                    .Where(output => !statement.Inputs.TryGetValue(output.Key, out HlslTreeNode input)
                        || !ReferenceEquals(input, output.Value))
                    .Select(output => output.Value)
                    .OfType<TempAssignmentNode>()
                    .Where(assignment => Unmoved(assignment.Value) is TempVariableNode source
                        && !ReferenceEquals(source, assignment.TempVariable))
                    .Select(assignment => (assignment.TempVariable, (TempVariableNode)Unmoved(assignment.Value)))];
                // The copies that can merge do, though others beside them cannot.
                copies = [.. copies.Where(copy => CanCoalesce(copy.Copy, copy.Source, statement, statements, liveness))];
                bool SplitsNone(List<(TempVariableNode Copy, TempVariableNode Source)> merging)
                {
                    return !SplitsAVector([.. merging.Select(copy => copy.Copy)], statement, statements)
                        && !SplitsAVector([.. merging.Select(copy => copy.Source)], statement, statements);
                }
                // Else each on its own: a scalar copied beside a vector some of whose
                // lanes cannot merge.
                if (!SplitsNone(copies))
                {
                    copies = [.. copies.Where(copy => SplitsNone([copy]))];
                }
                if (copies.Count == 0)
                {
                    continue;
                }
                foreach ((TempVariableNode copy, TempVariableNode source) in copies)
                {
                    List<(IStatement, TempAssignmentNode)> copyDeclarations = Declarations(copy);
                    ReplaceTempVariable(copy, source);
                    RemoveSelfCopies(source);
                    if (copyDeclarations.Count != 0)
                    {
                        DeclareFirst(source, copyDeclarations[0]);
                    }
                }
                merged = true;
                break;
            }
        }
    }

    /// <summary>
    /// Drops a loop body's `t = c` where t enters the loop holding c and every
    /// other write in the body leaves the loop: fxc resets a value a break carries
    /// at the end of each pass (`mov r2, l(0, 0, 0, 0)` before `endloop`), though
    /// it never changes there.
    /// </summary>
    private void RemoveRedundantLoopResets()
    {
        List<LoopStatement> loops = [];
        new StatementVisitor(_statements).Visit(statement =>
        {
            if (statement is LoopStatement loop)
            {
                loops.Add(loop);
            }
        });
        foreach (LoopStatement loop in loops)
        {
            if (FindPlace(_statements, loop) is not (IList<IStatement> body, int index))
            {
                continue;
            }
            // Per variable, its writes reaching the next pass: a constant each, or null.
            var writes = new Dictionary<TempVariableNode, List<(IStatement Statement, RegisterComponentKey Key, TempAssignmentNode Assignment)>>(
                ReferenceEqualityComparer.Instance);
            var spoiled = new HashSet<TempVariableNode>(ReferenceEqualityComparer.Instance);
            CollectPassWrites(loop.Body, writes, spoiled, exits: false);
            foreach (var (variable, resets) in writes)
            {
                if (spoiled.Contains(variable)
                    || ReferenceEquals(loop.Increment?.TempVariable, variable)
                    || ReferenceEquals(loop.Initializer?.TempVariable, variable)
                    || EntryConstant(body, index, variable) is not ConstantNode entry
                    || !resets.All(reset => Unmoved(reset.Assignment.Value) is ConstantNode constant
                        && SameConstant(constant, entry)))
                {
                    continue;
                }
                foreach ((IStatement statement, RegisterComponentKey key, TempAssignmentNode assignment) in resets)
                {
                    assignment.Replace(variable);
                    ReplaceAnyAssignment(key, assignment, variable);
                }
            }
        }
    }

    /// <summary>
    /// Drops a reassignment nothing reads before the variable is written again:
    /// `t4 = 0;` at the top of a loop body right before `t4 = c ? -1 : 0;`, fxc's
    /// value for the exit the for header's test now takes ahead of it. All of a
    /// statement's writes to a register or none, so a vector is not written in part.
    /// </summary>
    private void RemoveDeadReassignments()
    {
        bool removed = true;
        while (removed)
        {
            removed = false;
            VariableLiveness liveness = VariableLiveness.Analyze(_statements);
            new StatementVisitor(_statements).Visit(statement =>
            {
                if (statement is not AssignmentStatement)
                {
                    return;
                }
                var performed = statement.Outputs
                    .Where(output => output.Value is TempAssignmentNode
                        && !(statement.Inputs.TryGetValue(output.Key, out HlslTreeNode input)
                            && ReferenceEquals(input, output.Value)))
                    .Select(output => (output.Key, Assignment: (TempAssignmentNode)output.Value))
                    .ToList();
                foreach (var register in performed.GroupBy(output => output.Key.RegisterKey))
                {
                    if (!register.Key.IsTempRegister
                        || !register.All(output => output.Assignment.IsReassignment
                            && output.Assignment.Outputs.Count == 0
                            && output.Assignment.NewValueReaders.Count == 0
                            && !IsLoopClauseVariable(output.Assignment.TempVariable)
                            && !liveness.MayBeReadAfter(output.Assignment.TempVariable, statement)))
                    {
                        continue;
                    }
                    foreach (var (key, assignment) in register)
                    {
                        assignment.Replace(assignment.TempVariable);
                        ReplaceAnyAssignment(key, assignment, assignment.TempVariable);
                    }
                    removed = true;
                }
            });
        }
    }

    // A body's writes by variable. One in an if side ending in a break or return
    // (`exits`) never reaches the next pass and is left out; one that cannot be
    // told apart (a nested loop or switch, an atomic) spoils its variable.
    private static void CollectPassWrites(IList<IStatement> body,
        Dictionary<TempVariableNode, List<(IStatement, RegisterComponentKey, TempAssignmentNode)>> writes,
        HashSet<TempVariableNode> spoiled, bool exits)
    {
        foreach (IStatement statement in body)
        {
            switch (statement)
            {
                case IfStatement ifStatement:
                    CollectPassWrites(ifStatement.TrueBody, writes, spoiled, exits || EndsInExit(ifStatement.TrueBody));
                    if (ifStatement.FalseBody != null)
                    {
                        CollectPassWrites(ifStatement.FalseBody, writes, spoiled, exits || EndsInExit(ifStatement.FalseBody));
                    }
                    break;
                case LoopStatement or SwitchStatement:
                    new StatementVisitor([statement]).Visit(inner => spoiled.UnionWith(VariableLiveness.Writes(inner)));
                    if (statement is LoopStatement { Initializer: not null } inner)
                    {
                        spoiled.Add(inner.Initializer.TempVariable);
                    }
                    if (statement is LoopStatement { Increment: not null } innerLoop)
                    {
                        spoiled.Add(innerLoop.Increment.TempVariable);
                    }
                    break;
                case AssignmentStatement when !exits:
                    foreach (var output in statement.Outputs)
                    {
                        if (output.Value is TempAssignmentNode assignment
                            && !(statement.Inputs.TryGetValue(output.Key, out HlslTreeNode input)
                                && ReferenceEquals(input, assignment)))
                        {
                            if (!writes.TryGetValue(assignment.TempVariable, out var list))
                            {
                                writes[assignment.TempVariable] = list = [];
                            }
                            list.Add((statement, output.Key, assignment));
                        }
                    }
                    break;
                case AssignmentStatement:
                    break;
                default:
                    if (!exits)
                    {
                        spoiled.UnionWith(VariableLiveness.Writes(statement));
                    }
                    break;
            }
        }
    }

    private static bool EndsInExit(IList<IStatement> body)
    {
        return body.Count != 0 && body[^1] is BreakStatement { Comparison: null } or ReturnStatement { Comparison: null };
    }

    // The constant a variable holds entering the statement at index: its last
    // write before it in the same body, if nothing compound between writes it.
    private static ConstantNode EntryConstant(IList<IStatement> body, int index, TempVariableNode variable)
    {
        for (int i = index - 1; i >= 0; i--)
        {
            IStatement statement = body[i];
            if (statement is IfStatement or LoopStatement or SwitchStatement)
            {
                bool writes = false;
                new StatementVisitor([statement]).Visit(inner => writes |= VariableLiveness.Writes(inner).Contains(variable));
                if (writes || statement is LoopStatement loop
                    && (ReferenceEquals(loop.Initializer?.TempVariable, variable)
                        || ReferenceEquals(loop.Increment?.TempVariable, variable)))
                {
                    return null;
                }
                continue;
            }
            if (!VariableLiveness.Writes(statement).Contains(variable))
            {
                continue;
            }
            return statement is AssignmentStatement
                && statement.Outputs.Values.OfType<TempAssignmentNode>()
                    .Where(assignment => ReferenceEquals(assignment.TempVariable, variable))
                    .Select(assignment => Unmoved(assignment.Value))
                    .Distinct(ReferenceEqualityComparer.Instance)
                    .ToList() is [ConstantNode constant]
                ? constant
                : null;
        }
        return null;
    }

    private static bool SameConstant(ConstantNode a, ConstantNode b)
    {
        return BitConverter.SingleToInt32Bits(a.Value) == BitConverter.SingleToInt32Bits(b.Value)
            && a.IntegerValue == b.IntegerValue;
    }

    // A variable's declaring assignments, in statement order.
    private List<(IStatement Statement, TempAssignmentNode Assignment)> Declarations(TempVariableNode variable)
    {
        List<(IStatement, TempAssignmentNode)> declarations = [];
        new StatementVisitor(_statements).Visit(statement =>
        {
            foreach (var output in statement.Outputs)
            {
                if (output.Value is TempAssignmentNode { IsReassignment: false } assignment
                    && ReferenceEquals(assignment.TempVariable, variable)
                    && !(statement.Inputs.TryGetValue(output.Key, out HlslTreeNode input)
                        && ReferenceEquals(input, assignment))
                    && !declarations.Any(d => ReferenceEquals(d.Item2, assignment)))
                {
                    declarations.Add((statement, assignment));
                }
            }
        });
        return declarations;
    }

    // Merged into its source, a copy's assignments all became reassignments. Where
    // the copy was declared first (`t = 0;` before a loop whose `int t = c;` it
    // copied), that declaration stays and the later ones in its scope become
    // assignments: else the earlier uses name the variable before it is declared.
    private void DeclareFirst(TempVariableNode variable, (IStatement Statement, TempAssignmentNode Assignment) first)
    {
        List<(IStatement Statement, TempAssignmentNode Assignment)> declarations = Declarations(variable);
        if (declarations.Count == 0
            || FindPlace(_statements, first.Statement) is not (IList<IStatement> body, int index)
            || !first.Statement.Outputs.Values.Any(value => ReferenceEquals(value, first.Assignment)))
        {
            return;
        }
        List<IStatement> order = [];
        new StatementVisitor(_statements).Visit(order.Add);
        int firstAt = order.IndexOf(first.Statement);
        HashSet<IStatement> inScope = new(ReferenceEqualityComparer.Instance);
        new StatementVisitor([.. body.Skip(index)]).Visit(statement => inScope.Add(statement));
        // Only when it comes first and covers every other declaration.
        if (declarations.Any(d => order.IndexOf(d.Statement) < firstAt || !inScope.Contains(d.Statement)))
        {
            return;
        }
        foreach ((_, TempAssignmentNode assignment) in declarations)
        {
            assignment.IsReassignment = true;
        }
        first.Assignment.IsReassignment = false;
    }

    // The body holding a statement, at any depth, and its index there.
    private static (IList<IStatement> Body, int Index)? FindPlace(IList<IStatement> body, IStatement statement)
    {
        for (int i = 0; i < body.Count; i++)
        {
            if (ReferenceEquals(body[i], statement))
            {
                return (body, i);
            }
            IEnumerable<IList<IStatement>> inner = body[i] switch
            {
                IfStatement ifStatement => [ifStatement.TrueBody, ifStatement.FalseBody ?? []],
                LoopStatement loop => [loop.Body],
                SwitchStatement switchStatement => switchStatement.Cases.Select(c => c.Body),
                _ => [],
            };
            foreach (IList<IStatement> nested in inner)
            {
                if (FindPlace(nested, statement) is (IList<IStatement>, int) found)
                {
                    return found;
                }
            }
        }
        return null;
    }

    // Whether one instruction elsewhere assigns these lanes together with others of
    // its register: merging only some leaves a vector named in two parts.
    private static bool SplitsAVector(HashSet<TempVariableNode> variables, IStatement copyStatement,
        List<IStatement> statements)
    {
        return statements.Any(statement =>
        {
            if (ReferenceEquals(statement, copyStatement))
            {
                return false;
            }
            List<KeyValuePair<RegisterComponentKey, TempAssignmentNode>> assignments = [.. statement.Outputs
                .Where(output => output.Value is TempAssignmentNode)
                .Select(output => KeyValuePair.Create(output.Key, (TempAssignmentNode)output.Value))];
            return assignments.Any(inside => variables.Contains(inside.Value.TempVariable)
                && assignments.Any(outside => !variables.Contains(outside.Value.TempVariable)
                    && outside.Key.RegisterKey.Equals(inside.Key.RegisterKey)
                    && OneInstruction(Unmoved(inside.Value.Value), Unmoved(outside.Value.Value))));
        });
    }

    // Immediates are not stamped with their instruction; a register's two lanes of
    // immediates in one statement are taken as one mov.
    private static bool OneInstruction(HlslTreeNode a, HlslTreeNode b)
    {
        return HlslTreeNode.IsSameInstruction(a, b) || (a is ConstantNode && b is ConstantNode);
    }

    // Through moves, and a double put back together from its own two words
    // (`dmov r0.zw, r1.xyxy` of a loop-carried double).
    private static HlslTreeNode Unmoved(HlslTreeNode node)
    {
        while (true)
        {
            if (node is MoveOperation move)
            {
                node = move.Inputs[0];
            }
            else if (node is BitsToDoubleOperation join
                && TemplateMatch.DoubleRejoinTemplate.Rejoined(join) is HlslTreeNode value)
            {
                node = value;
            }
            else
            {
                return node;
            }
        }
    }

    private bool CanCoalesce(TempVariableNode copy, TempVariableNode source, IStatement copyStatement,
        List<IStatement> statements, VariableLiveness liveness)
    {
        if (copy.IsInteger != source.IsInteger || copy.IsUnsigned != source.IsUnsigned
            || copy.IsBits != source.IsBits || copy.IsDouble != source.IsDouble
            || copy.IsBool != source.IsBool || copy.IsHalf != source.IsHalf
            || IsLoopClauseVariable(copy)
            // A loop counter's copy that nothing writes again reads the counter.
            || IsLoopClauseVariable(source) && statements.Any(s => !ReferenceEquals(s, copyStatement)
                && VariableLiveness.Writes(s).Contains(copy))
            // An atomic's out variable is declared at the call: merged with a
            // loop's `cur = prev`, the call redeclared cur inside the loop.
            || statements.Any(s => s is AtomicStatement atomic
                && (ReferenceEquals(atomic.Original, copy) || ReferenceEquals(atomic.Original, source))))
        {
            return false;
        }
        foreach (IStatement statement in statements)
        {
            HashSet<TempVariableNode> writes = VariableLiveness.Writes(statement);
            // Another `copy = source` beside it: merged, it assigns nothing.
            if (writes.Contains(copy) && !ReferenceEquals(statement, copyStatement)
                && liveness.MayBeLiveAfter(source, statement)
                && !(CopiesBack(statement, copy, source) && !VariableLiveness.Reads(statement).Contains(copy)))
            {
                return false;
            }
            // A copy back assigns the same value either way.
            if (writes.Contains(source) && !CopiesBack(statement, source, copy)
                && liveness.MayBeLiveAfter(copy, statement)
                && !(ReadsOnlyIntoSource(statement, copy, source) && !liveness.MayBeReadAfter(copy, statement)))
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// Whether the statement reads the copy only to assign the source lane it merges
    /// with: `t1 = 0.9 * t2 + x` after `t2 = t1` at the top of a loop body. That
    /// lane is read before it is written however the writer splits the lanes, so
    /// merged it reads the old value, as the copy did.
    /// Or into another variable's assignment the writer can put first: it writes
    /// a read of a variable's old value before the reassignment
    /// (TempAssignmentOrder), so `v = v * 0.5 + t[i]; int j = i + 1;` merges into
    /// `v = ...; i++;` as long as nothing orders it the other way: it reads not the
    /// source, and the source's value reads not its variable.
    /// </summary>
    private static bool ReadsOnlyIntoSource(IStatement statement, TempVariableNode copy, TempVariableNode source)
    {
        if (statement is not AssignmentStatement)
        {
            return false;
        }
        List<HlslTreeNode> performed = [.. statement.Outputs
            .Where(output => !(statement.Inputs.TryGetValue(output.Key, out HlslTreeNode input)
                && ReferenceEquals(input, output.Value)))
            .Select(output => output.Value)];
        List<TempAssignmentNode> intoSource = [.. performed.OfType<TempAssignmentNode>()
            .Where(assignment => ReferenceEquals(assignment.TempVariable, source))];
        foreach (HlslTreeNode value in performed)
        {
            if (intoSource.Contains(value) || !copy.IsInputOf(value))
            {
                continue;
            }
            if (value is not TempAssignmentNode other
                || ReferenceEquals(other.TempVariable, copy)
                || source.IsInputOf(other)
                || intoSource.Any(assignment => assignment.IsInputOf(other)
                    || other.TempVariable.IsInputOf(assignment)))
            {
                return false;
            }
        }
        return true;
    }

    private static bool CopiesBack(IStatement statement, TempVariableNode variable, TempVariableNode from)
    {
        return statement.Outputs.Values.OfType<TempAssignmentNode>()
            .Where(assignment => ReferenceEquals(assignment.TempVariable, variable))
            .All(assignment => ReferenceEquals(Unmoved(assignment.Value), from));
    }

    private bool IsLoopClauseVariable(TempVariableNode variable)
    {
        bool found = false;
        new StatementVisitor(_statements).Visit(statement =>
        {
            if (statement is LoopStatement loop
                && (ReferenceEquals(loop.Initializer?.TempVariable, variable)
                    || ReferenceEquals(loop.Increment?.TempVariable, variable)))
            {
                found = true;
            }
        });
        return found;
    }

    // After coalescing, the copies are `t = t`; drop them.
    private void RemoveSelfCopies(TempVariableNode variable)
    {
        new StatementVisitor(_statements).Visit(statement =>
        {
            foreach (var output in statement.Outputs.ToList())
            {
                if (output.Value is TempAssignmentNode assignment
                    && ReferenceEquals(assignment.TempVariable, variable)
                    && ReferenceEquals(Unmoved(assignment.Value), variable))
                {
                    assignment.Replace(variable);
                    ReplaceAnyAssignment(output.Key, assignment, variable);
                }
            }
        });
    }

    /// <summary>
    /// Replaces a join phi whose leaves are all one variable with that variable.
    /// Catches phis of phis (nested joins) that branch lowering leaves behind.
    /// </summary>
    private void LowerResolvedPhis()
    {
        new StatementVisitor(_statements).Visit(statement =>
        {
            foreach (var entry in statement.Outputs.Concat(statement.Inputs)
                .Where(e => e.Value is PhiNode { IsLoopHeader: false })
                .Distinct()
                .ToList())
            {
                TempVariableNode variable = GetExistingVariable(entry.Value);
                if (variable == null)
                {
                    continue;
                }
                foreach (var reader in entry.Value.Outputs.ToList())
                {
                    for (int j = 0; j < reader.Inputs.Count; j++)
                    {
                        if (ReferenceEquals(reader.Inputs[j], entry.Value))
                        {
                            reader.Inputs[j] = variable;
                        }
                    }
                    variable.Outputs.Add(reader);
                }
                entry.Value.Outputs.Clear();
                ReplaceInStatementNodes(entry.Value, variable);
            }
        });
    }

    private void RemoveUnusedAssignmentInputOutput()
    {
        new StatementVisitor(_statements).Visit(statement =>
        {
            var inputsToRemove = statement.Inputs
                .Where(i => !(i.Key.RegisterKey.IsTempRegister || i.Key.RegisterKey.IsOutput))
                .ToList();
            foreach (var output in inputsToRemove)
            {
                statement.Inputs.Remove(output.Key);
            }

            var outputsToRemove = statement.Outputs
                .Where(o => !(o.Key.RegisterKey.IsTempRegister || o.Key.RegisterKey.IsOutput))
                .ToList();
            foreach (var output in outputsToRemove)
            {
                statement.Outputs.Remove(output.Key);
                // An unread mova would keep its operand alive as a variable.
                if (output.Key.RegisterKey is D3D9RegisterKey { Type: RegisterType.Addr }
                    && output.Value is MoveOperation && output.Value.Outputs.Count == 0)
                {
                    output.Value.Remove();
                }
            }
        });

        // Unread phis, from any block, keep inputs alive for nothing. A phi a
        // statement holds (e.g. a store) is still read, though not via the graph.
        // Removing a later join can leave an earlier one unread (a register
        // rewritten under several ifs in turn), so until none is left.
        bool removed;
        do
        {
            removed = false;
            new StatementVisitor(_statements).Visit(statement =>
            {
                var outputsToRemove = statement.Outputs
                    .Where(o => o.Value is PhiNode && o.Value.Outputs.Count == 0)
                    .Where(o => !IsRenderedByAnyStatement(o.Value))
                    .Where(o => !_returnedOutputJoins.ContainsKey((PhiNode)o.Value))
                    .ToList();
                foreach (var output in outputsToRemove)
                {
                    statement.Outputs.Remove(output.Key);
                    output.Value.Remove();
                    removed = true;
                }
            });
        }
        while (removed);
    }

    // A join nothing reads or renders: an if's, or a loop's for its start value.
    private bool IsUnreadJoin(HlslTreeNode reader, HlslTreeNode value)
    {
        return reader is PhiNode { Outputs.Count: 0 } phi
            && (!phi.IsLoopHeader || ReferenceEquals(phi.PreLoopValue, value))
            && !IsRenderedByAnyStatement(phi)
            || reader is PhiNode join && (!join.IsLoopHeader || ReferenceEquals(join.PreLoopValue, value))
                && FeedsOnlyUnreadJoins(join);
    }

    // An if's join that only joins and loops on through joins nothing reads: a
    // register a loop body leaves behind (tile_luminance's `ld r1.z` of g1[i],
    // read by the add beside it and never again) carries no value out.
    private bool FeedsOnlyUnreadJoins(PhiNode join)
    {
        var seen = HlslTreeNode.NewNodeSet();
        var pending = new Stack<PhiNode>([join]);
        while (pending.Count != 0)
        {
            PhiNode phi = pending.Pop();
            if (!seen.Add(phi))
            {
                continue;
            }
            if (IsRenderedByAnyStatement(phi))
            {
                return false;
            }
            foreach (HlslTreeNode output in phi.Outputs)
            {
                if (output is not PhiNode next)
                {
                    return false;
                }
                pending.Push(next);
            }
        }
        return true;
    }

    private void RemoveUnusedAssignments(IList<IStatement> statements)
    {
        for (int i = 0; i < statements.Count; i++)
        {
            RemoveUnusedAssignments(statements, i);
        }
    }

    private void RemoveUnusedAssignments(IList<IStatement> statements, int i)
    {
        if (statements[i] is AssignmentStatement assignment)
        {
            // Only computed values: a carried one belongs to the statement that
            // computed it, and judging it here would inline loop invariants.
            var assignmentOutputs = assignment.Outputs
                .Where(o => o.Key.RegisterKey.IsTempRegister)
                .Where(o => !(assignment.Inputs.TryGetValue(o.Key, out var input) && ReferenceEquals(input, o.Value)))
                // Read by the caller (fcall), invisible here.
                .Where(o => !_liveOut.Contains(o.Key.RegisterKey))
                .ToDictionary();
            // By register, not component: of a load's four components only the one a
            // condition reads looks shared.
            HashSet<RegisterComponentKey> sharedRegisters = SharedWithHoldingStatement(assignmentOutputs);
            // What the statement's outputs read, walked once when first asked rather
            // than per reader.
            // The next statement's condition or clip values do not change here.
            ReadThrough written = null;
            // Values written here that went inline into the next statement, read
            // there once: a value they read goes along, as it would had it been
            // asked first (`ld r0.y` beside `add r0.x, r0.y, r0.x`, stored next).
            // Read more than once, it would be written out at each.
            HashSet<HlslTreeNode> inlinedOnce = HlslTreeNode.NewNodeSet();
            HashSet<HlslTreeNode> belowInlinedOnce = null;
            // A value reading a load lane beside a lane already read inline (its
            // register written again here) goes inline too when read once, by the
            // next statement: a variable for it alone would load the memory twice.
            HashSet<HlslTreeNode> valuesAtStart = HlslTreeNode.NewNodeSet();
            valuesAtStart.UnionWith(assignment.Outputs.Values);
            HashSet<HlslTreeNode> nextHeld = null;
            ReadThrough readPastEmits = null;
            HashSet<HlslTreeNode> belowStaying = null;
            HashSet<HlslTreeNode> nextReads = null;
            foreach (var assignmentOutput in assignmentOutputs)
            {
                var assignmentNode = assignmentOutput.Value;

                // A constant or input read is never worth a variable, unless a phi
                // reads it (a loop's start value) or a statement holds it (e.g. a
                // flag a break carries out of the loop).
                if (IsFreeToRead(assignmentNode) && assignmentNode.Outputs.All(v => v is not PhiNode)
                    && FindHoldingStatements(assignmentNode).Length == 0)
                {
                    RemoveAnyAssignment(assignmentNode);
                    continue;
                }

                // Read only within this statement; a phi reader means it leaves,
                // unless it is a phi nothing reads: the register is written again
                // after the if, or by the loop before reading it, so fxc only reused it.
                if (assignmentNode.Outputs.All(v => IsUnreadJoin(v, assignmentNode)
                    || (v is not PhiNode && ((written ??= new ReadThrough(assignment.Outputs)).Contains(v)
                        || (belowInlinedOnce ??= Below(inlinedOnce)).Contains(v))))
                    || (i < statements.Count - 1
                        && OneInstructionsLanes(assignmentNode.Outputs) is [var reader, ..] readers
                        && (readers.Length == 1 || assignmentNode is LoadStructuredNode)
                        && readers.All(r => r is not PhiNode
                            && !(written ??= new ReadThrough(assignment.Outputs)).Contains(r)
                            && (nextHeld ??= Below(statements[i + 1].HeldNodes.Where(n => n != null))).Contains(r))
                        && IsReadBesideInlineLane(assignmentNode, reader, valuesAtStart, sameElement: readers.Length > 1)))
                {
                    // A local array store may inline the value only if it is the very
                    // next statement; a store between could change what it reads.
                    IStatement[] holders = FindHoldingStatements(assignmentNode);
                    if ((holders.Length == 0 && !sharedRegisters.Contains(assignmentOutput.Key))
                        || (holders.Length == 1 && i < statements.Count - 1
                            && ReferenceEquals(holders[0], statements[i + 1])
                            && statements[i + 1] is IndexableTempStoreStatement
                            && !IsSiblingHeldLater(assignmentNode, assignmentOutputs.Values, statements[i + 1])))
                    {
                        // A barrier between changes no value it reads (the writer
                        // names it before the barrier when it reads memory).
                        int next = i + 1;
                        while (next < statements.Count - 1 && statements[next] is SyncStatement)
                        {
                            next++;
                        }
                        if (valuesAtStart.Contains(assignmentNode) && next < statements.Count
                            && IsReachedOnce(statements[next].HeldNodes.Where(n => n != null), assignmentNode))
                        {
                            inlinedOnce.Add(assignmentNode);
                            belowInlinedOnce = null;
                        }
                        RemoveAnyAssignment(assignmentNode);
                        continue;
                    }
                }

                // Read only by the next assignment past emits: an Append or a
                // RestartStrip changes no value, so the value goes inline there as it
                // would into its own statement (struct_stream's vertex offset after
                // the emit before it). Not into two later statements: that would
                // write it out at each.
                if (NextPastEmits(statements, i) is AssignmentStatement pastEmits
                    && assignmentNode.Outputs.Count != 0
                    && assignmentNode.Outputs.All(v => v is not PhiNode
                        && (readPastEmits ??= new ReadThrough(pastEmits.Outputs)).Contains(v))
                    && FindHoldingStatements(assignmentNode).Length == 0
                    && !sharedRegisters.Contains(assignmentOutput.Key)
                    && !HasKeptSiblingLane(assignmentNode, assignment.Outputs.Values,
                        sibling => sibling.Outputs.Count != 0 && sibling.Outputs.All(readPastEmits.Contains))
                    && !IsReadByStayingValue(assignmentNode,
                        belowStaying ??= Below(assignment.Outputs.Values.Where(value => value != null
                            && !(value.Outputs.Count != 0 && value.Outputs.All(readPastEmits.Contains)))))
                    // Nor what reads a select a staying value reads too: both `p - d`
                    // and `p + d` reading it, it would be written out twice.
                    && !SharesComputationWithStaying(assignmentNode, belowStaying))
                {
                    RemoveAnyAssignment(assignmentNode);
                    continue;
                }

                // Check if assignment output goes only into the next statement
                if (i < statements.Count - 1)
                {
                    IStatement nextStatement = statements[i + 1];
                    if (nextStatement is ClipStatement clip)
                    {
                        // Only when the clip is its sole reader.
                        nextReads ??= Below(clip.Values);
                        if (nextReads.Contains(assignmentNode)
                            && assignmentNode.Outputs.All(o => o is not PhiNode && nextReads.Contains(o)))
                        {
                            assignment.Outputs.Remove(assignmentOutput.Key);
                            clip.Inputs.Remove(assignmentOutput.Key);
                        }
                    }
                    else if (nextStatement is IfStatement ifStatement)
                    {
                        // The condition inlines a value only it reads. A phi reader is
                        // the value leaving: a loop's header phi is upstream of the
                        // condition too, through the loop, so IsInputOf counts it in.
                        nextReads ??= Below(ifStatement.Comparison);
                        if (nextReads.Contains(assignmentNode)
                            && assignmentNode.Outputs.All(o => o is not PhiNode && nextReads.Contains(o))
                            && !sharedRegisters.Contains(assignmentOutput.Key))
                        {
                            assignment.Outputs.Remove(assignmentOutput.Key);
                            ifStatement.Inputs.Remove(assignmentOutput.Key);
                            if (ifStatement.Outputs.TryGetValue(assignmentOutput.Key, out var ifOutput)
                                && ifOutput == assignmentNode)
                            {
                                ifStatement.Outputs.Remove(assignmentOutput.Key);
                            }
                        }
                    }
                }
            }
        }
        else if (statements[i] is IfStatement ifStatement)
        {
            RemoveUnusedAssignments(ifStatement.TrueBody);
            if (ifStatement.FalseBody != null)
            {
                RemoveUnusedAssignments(ifStatement.FalseBody);
                if (ifStatement.IsZeroElse && ifStatement.FalseBody.All(statement =>
                    statement.Outputs.All(output => statement.Inputs.TryGetValue(output.Key, out HlslTreeNode input)
                        && ReferenceEquals(input, output.Value))))
                {
                    ifStatement.FalseBody = null;
                }
            }
        }
        else if (statements[i] is LoopStatement loopStatement)
        {
            RemoveUnusedAssignments(loopStatement.Body);
        }
        else if (statements[i] is SwitchStatement switchStatement)
        {
            foreach (SwitchCase switchCase in switchStatement.Cases)
            {
                RemoveUnusedAssignments(switchCase.Body);
            }
        }
    }

    private void InsertTempVariableAssignments(IList<IStatement> statements)
    {
        for (int i = 0; i < statements.Count; i++)
        {
            InsertTempVariableAssignments(statements, i);
        }
    }

    /// <summary>
    /// Lanes of one instruction computing one value, as fxc's `ftou r0.xyzw,
    /// v0.xyyy` for a coordinate a load reads as r0.xw and a store as r0.xy: the
    /// later lanes' readers read the first, and the register keeps only it. Else
    /// the variable holds each copy, `int4 t0; t0.xy = ...; t0.zw = ...;`.
    /// </summary>
    private void MergeEqualLanes(IStatement statement)
    {
        // A return hands its register on whole: a linkage method's result.
        if (statement is ReturnStatement)
        {
            return;
        }
        foreach (var register in statement.Outputs
            // Not a register a linkage body hands its caller, which reads it whole.
            .Where(o => o.Key.RegisterKey is D3D10RegisterKey && o.Key.RegisterKey.IsTempRegister
                && !_liveOut.Contains(o.Key.RegisterKey)
                && o.Value is Operation { SourceInstruction: > 0 })
            .GroupBy(o => o.Key.RegisterKey)
            .ToList())
        {
            var lanes = register.OrderBy(o => o.Key.ComponentIndex).ToList();
            for (int k = 1; k < lanes.Count; k++)
            {
                HlslTreeNode value = lanes[k].Value;
                HlslTreeNode twin = lanes.Take(k).Select(l => l.Value).FirstOrDefault(earlier =>
                    !ReferenceEquals(earlier, value) && earlier.SourceInstruction == value.SourceInstruction
                    && earlier.GetType() == value.GetType() && NodeGrouper.AreNodesEquivalent(earlier, value));
                if (twin == null || value.Outputs.Any(reader => reader is PhiNode)
                    || twin.Outputs.Any(reader => reader is PhiNode)
                    || statement.Inputs.ContainsKey(lanes[k].Key)
                    || FindHoldingStatements(value).Length != 0)
                {
                    continue;
                }
                foreach (HlslTreeNode reader in value.Outputs.ToList())
                {
                    for (int j = 0; j < reader.Inputs.Count; j++)
                    {
                        if (ReferenceEquals(reader.Inputs[j], value))
                        {
                            reader.Inputs[j] = twin;
                            twin.Outputs.Add(reader);
                        }
                    }
                }
                value.Outputs.Clear();
                ReplaceInStatementNodes(value, twin);
                statement.Outputs.Remove(lanes[k].Key);
            }
        }
    }

    private void InsertTempVariableAssignments(IList<IStatement> statements, int i)
    {
        IStatement statement = statements[i];

        if (statement is AssignmentStatement)
        {
            MergeEqualLanes(statement);
            var newAssignments = statement.Outputs
                .Where(o => o.Key.RegisterKey.IsTempRegister)
                .Where(o => !statement.Inputs.ContainsKey(o.Key) || statement.Inputs[o.Key] != statement.Outputs[o.Key])
                .ToList();
            // Which value feeds which, taken before lowering makes new and old value
            // the same name.
            var feeds = new Dictionary<RegisterComponentKey, List<RegisterComponentKey>>();
            // A reader of a stepped value that also reads the value before the step
            // (`iadd r0.y, r0.y, 1` then `movc r0.x, (cb[r0.y_old] < x), r0.y, r0.x`)
            // cannot be ordered: lowering names both values the same variable. It
            // keeps the step's expression instead, all its reads then of the old value.
            var mixedReaders = new Dictionary<RegisterComponentKey, List<HlslTreeNode>>();
            foreach (var reader in newAssignments)
            {
                feeds[reader.Key] = [];
                foreach (var fed in newAssignments)
                {
                    if (ReferenceEquals(fed.Value, reader.Value) || !fed.Value.IsInputOf(reader.Value))
                    {
                        continue;
                    }
                    // The old value is what the step reads of its own register: its
                    // input node, or - loop-carried, where a header phi was lowered
                    // already - the variable the step reads. A step into a register
                    // it does not also read from is no step, and conflicts with nothing.
                    statement.Inputs.TryGetValue(fed.Key, out HlslTreeNode oldInput);
                    List<HlslTreeNode> oldValues = [];
                    if (oldInput != null && oldInput.IsInputOf(fed.Value))
                    {
                        oldValues.Add(oldInput);
                    }
                    if (oldInput is PhiNode { IsLoopHeader: true }
                        || (oldInput != null && GetExistingVariable(oldInput) is TempVariableNode))
                    {
                        // The register's own variable read anywhere in the value, not
                        // only by the step itself: `n = f(sqrt(i - x))` written over x.
                        TempVariableNode own = GetExistingVariable(oldInput);
                        if (own != null)
                        {
                            if (own.IsInputOf(fed.Value))
                            {
                                oldValues.Add(own);
                            }
                        }
                        // The variable the loop is entered with, where the step reads
                        // it; not every variable the step reads, or a step size read
                        // beside it (`t5 - t1 * t0`) makes a reader of the size mixed.
                        else if (GetExistingVariable(((PhiNode)oldInput).PreLoopValue) is TempVariableNode entered
                            && fed.Value.Inputs.Contains(entered))
                        {
                            oldValues.Add(entered);
                        }
                        else
                        {
                            oldValues.AddRange(fed.Value.Inputs.OfType<TempVariableNode>());
                        }
                    }
                    if (oldValues.Any(old => ReadsAvoiding(reader.Value, old, fed.Value)))
                    {
                        if (!mixedReaders.TryGetValue(fed.Key, out List<HlslTreeNode> readers))
                        {
                            mixedReaders[fed.Key] = readers = [];
                        }
                        readers.Add(reader.Value);
                        continue;
                    }
                    feeds[reader.Key].Add(fed.Key);
                }
            }
            // A statement holding a mixed reader by value (a store of
            // `and(ult(r0.y, x), 1) + umin(x, r0.y)`) is one too; no register keeps it.
            // What it reads of another value this statement assigns, it reads through
            // that value's variable, not as the old value under it.
            HashSet<HlslTreeNode> assignedValues = HlslTreeNode.NewNodeSet();
            foreach (var assigned in newAssignments)
            {
                assignedValues.Add(assigned.Value);
            }
            foreach (var fed in newAssignments)
            {
                statement.Inputs.TryGetValue(fed.Key, out HlslTreeNode oldInput);
                TempVariableNode own = oldInput is TempAssignmentNode assigned
                    ? assigned.TempVariable
                    : GetExistingVariable(oldInput);
                HlslTreeNode old = own != null && Reads(fed.Value, own) ? own
                    : oldInput != null && oldInput.IsInputOf(fed.Value) ? oldInput
                    : null;
                if (old == null)
                {
                    continue;
                }
                // Asked of every held node in the shader: found from the values up,
                // through their readers, rather than from each node down.
                // The old value first: usually only the step reads it, and then
                // nothing reads both, without walking everything the new value feeds.
                HashSet<HlslTreeNode> readersOfOld = ReadersOf(old,
                    node => ReferenceEquals(node, fed.Value) || (!ReferenceEquals(node, old) && assignedValues.Contains(node)));
                if (readersOfOld.Count == 1 && !fed.Value.IsInputOf(old))
                {
                    continue;
                }
                HashSet<HlslTreeNode> readersOfNew = ReadersOf(fed.Value, _ => false);
                if (!readersOfOld.Any(node => !ReferenceEquals(node, fed.Value) && readersOfNew.Contains(node)))
                {
                    continue;
                }
                // Statements without a slot hold nothing.
                VisitSlotHolders(holder =>
                {
                    foreach (HlslTreeNode root in holder.HeldNodes)
                    {
                        if (root != null && !ReferenceEquals(root, fed.Value)
                            && readersOfNew.Contains(root) && readersOfOld.Contains(root))
                        {
                            if (!mixedReaders.TryGetValue(fed.Key, out List<HlslTreeNode> readers))
                            {
                                mixedReaders[fed.Key] = readers = [];
                            }
                            readers.Add(root);
                        }
                    }
                });
            }
            // Likewise for output registers. An output whose value is the temp's own
            // is excluded; the sort's overwrite rule handles it.
            var outputFeeds = new Dictionary<RegisterComponentKey, List<RegisterComponentKey>>();
            foreach (var output in statement.Outputs.Where(o => !o.Key.RegisterKey.IsTempRegister))
            {
                outputFeeds[output.Key] = [.. newAssignments
                    .Where(fed => !ReferenceEquals(fed.Value, output.Value)
                        && fed.Value.IsInputOf(output.Value))
                    .Select(fed => fed.Key)];
            }
            HashSet<RegisterComponentKey> sharedRegisters = SharedWithHoldingStatement(newAssignments);
            var assignmentByKey = new Dictionary<RegisterComponentKey, TempAssignmentNode>();
            foreach (var newAssignment in newAssignments)
            {
                HlslTreeNode tempValue = newAssignment.Value;

                // A lane twin nothing reads only looks like a reader outside the
                // statement; it would name the value and cut the sum it starts.
                foreach (HlslTreeNode dead in tempValue.Outputs
                    .Where(v => !v.IsInputOf(statement.Outputs.Values) && IsDeadLane(v, tempValue.Outputs)).ToList())
                {
                    dead.Remove();
                }
                // Read outside this statement, including by a holding statement.
                bool doesOutputExitStatement = tempValue.Outputs.Any(v => !v.IsInputOf(statement.Outputs.Values))
                    || FindHoldingStatements(tempValue).Length != 0
                    || sharedRegisters.Contains(newAssignment.Key);
                statement.Inputs.TryGetValue(newAssignment.Key, out var inputAssignment);
                var tempInputAssignment = inputAssignment as TempAssignmentNode;
                TempVariableNode tempInputVariable = GetExistingVariable(inputAssignment)
                    ?? CarriedVariable(inputAssignment);
                // A value that is already a variable (an atomic's out parameter) needs
                // no copy, unless the register had a variable or a phi reads it.
                if (tempValue is TempVariableNode && tempInputAssignment == null && tempInputVariable == null
                    && !tempValue.Outputs.Any(usage => usage is PhiNode))
                {
                    continue;
                }
                // Written again where it is read: nothing can change it in between.
                if ((IsGroupSharedDwordOffset(tempValue) || IsThreadIdCopy(tempValue)) && inputAssignment == null
                    && !tempValue.Outputs.Any(usage => usage is PhiNode))
                {
                    statement.Outputs.Remove(newAssignment.Key);
                    continue;
                }
                // Read only by mixed readers, which keep the expression: assigning it
                // would overwrite the old value they still read.
                if (mixedReaders.TryGetValue(newAssignment.Key, out List<HlslTreeNode> mixedRoots)
                    && tempValue.Outputs.Count != 0
                    && tempValue.Outputs.All(usage => usage is not PhiNode
                        && mixedRoots.Any(root => ReferenceEquals(root, usage) || usage.IsInputOf(root)))
                    && !IsRenderedByAnyStatement(tempValue))
                {
                    statement.Outputs.Remove(newAssignment.Key);
                    continue;
                }
                if (doesOutputExitStatement || tempInputAssignment != null)
                {
                    List<HlslTreeNode> tempUsages = tempValue.Outputs.ToList();
                    // Before the readers move to the variable: they are what types it.
                    // Moved only into outputs, the signature types it before the register.
                    // A double instruction's write is a double, its literal too (`dmov
                    // r0.xy, d(0)` before a loop read as an int 0).
                    bool? isIntegerValue = _doubleValues.Contains(tempValue)
                        ? false
                        : ValueTypes.IsIntegerValue(tempValue) ?? OutputTypeHolding(tempValue)
                            // Joined into what an output holds, the output's type:
                            // a switch's `mov r0, v0` case beside an add's, all
                            // written to a float4 target, whatever r0 held before.
                            ?? JoinedOutputType(tempUsages)
                            // Of no type itself, a register an earlier integer used
                            // would type it: a fraction, here or joined, is a float
                            // (`t = 0` / `t = 0.25` after a loop counter).
                            ?? (IsFraction(tempValue) || JoinsAFraction(tempUsages) ? false : (bool?)null)
                            // Else what the values it is joined with make: a float
                            // `best = 0` beside int indices, all from one `mov r1,
                            // l(0, -1, -1, 0)`, later takes a float texel.
                            ?? JoinedMadeType(tempUsages);
                    bool? isUnsignedValue = ValueTypes.IsUnsignedValue(tempValue);
                    bool isInteger = isIntegerValue
                        ?? (_integerOperandAnalysis?.IsIntegerRegister(newAssignment.Key) == true);
                    bool isBits = ValueTypes.IsBitsVariable(tempValue, isInteger);
                    tempValue.Outputs.Clear();
                    // No value before it here (an outer write's lanes both branches overwrite
                    // drop as dead), yet joined after the if with the register's variable.
                    TempVariableNode existing = tempInputAssignment?.TempVariable ?? tempInputVariable
                        ?? (inputAssignment == null ? JoinedVariable(tempUsages) : null);
                    // A reused register is a new variable when the type differs, or
                    // when the value does not read the old one (`t = t + x` does),
                    // unless it feeds a phi over the existing variable.
                    // A value into a join a bool already took over (its readers now
                    // read the bool): the branch's write is to that variable. A mask
                    // is the bool's value; anything else makes it an int holding the
                    // mask and the value's bits.
                    bool joinsTakenBool = existing is { IsBool: true }
                        && tempUsages.Any(u => u is PhiNode { IsLoopHeader: false, Outputs.Count: 0 } phi
                            && Merges(phi, existing));
                    if (joinsTakenBool && !IsMask(tempValue, HlslTreeNode.NewNodeSet(), out _))
                    {
                        existing.IsBool = false;
                        existing.IsInteger = true;
                    }
                    // Declared by a zero only joins read (a register read before any
                    // write, 0 in either type): it takes the joined value's type.
                    if (existing != null && isIntegerValue is bool joinedType && existing.IsInteger != joinedType
                        && !existing.IsBool
                        && _zeroDeclared.TryGetValue(existing, out TempAssignmentNode zero)
                        && zero.NewValueReaders.All(reader => reader is PhiNode { IsLoopHeader: false })
                        && tempUsages.Any(u => u is PhiNode { IsLoopHeader: false } phi && JoinsWith(phi, existing)))
                    {
                        existing.IsInteger = joinedType;
                        existing.IsUnsigned = false;
                    }
                    if (existing != null && !joinsTakenBool
                        && ((isIntegerValue != null && existing.IsInteger != isIntegerValue
                                // A loop carries the variable; a branch join takes the
                                // branches' values, whatever the register held before.
                                && !tempUsages.Any(u => u is PhiNode { IsLoopHeader: true }))
                            // A select on a condition overwriting it holds a value.
                            || (existing.IsBool && !HoldsOnlyACondition(tempValue, tempUsages))
                            || (!(Reads(tempValue, existing)
                                    && SiblingLanesReadTheirOldValues(newAssignment, newAssignments, statement))
                                && !tempUsages.Any(u => u is PhiNode phi && JoinsWith(phi, existing))
                                // Nor through the writes reading it: a nested if overwriting
                                // it on both sides joins it with the register there.
                                && !tempUsages.Any(u => u is not PhiNode && u.Outputs.Any(reader =>
                                    reader is PhiNode { IsLoopHeader: false } join && JoinsWith(join, existing))))))
                    {
                        existing = null;
                        tempInputAssignment = null;
                        tempInputVariable = null;
                    }
                    TempVariableNode tempVariable = existing
                        ?? new TempVariableNode
                        {
                            IsInteger = isInteger,
                            IsBits = isBits,
                            IsUnsigned = isInteger && !isBits && isUnsignedValue == true,
                            // Only the writing instruction knows a double.
                            IsDouble = !isInteger && _doubleValues.Contains(tempValue),
                            IsBool = HoldsOnlyACondition(tempValue, tempUsages),
                        };
                    var tempAssignment = new TempAssignmentNode(tempVariable, tempValue);
                    if (existing == null && tempValue is ConstantNode { Value: 0 }
                        && tempUsages.Count != 0 && tempUsages.All(u => u is PhiNode { IsLoopHeader: false }))
                    {
                        _zeroDeclared[tempVariable] = tempAssignment;
                    }
                    if (existing != null)
                    {
                        RecordOldValueReadsAfter((AssignmentStatement)statement, statements.Skip(i + 1).ToList(),
                            existing, tempValue);
                    }
                    // Only the pre-loop value declares; other phi feeds reassign.
                    bool declaresLoopVariable = tempUsages.Count != 0
                        && tempUsages.All(u => u is PhiNode phi
                            && phi.IsLoopHeader
                            && ReferenceEquals(phi.PreLoopValue, tempValue));
                    // No readers at all (held only) is a declaration, not "all phis".
                    if ((tempUsages.Count != 0 && tempUsages.All(u => u is PhiNode) && !declaresLoopVariable)
                        || tempInputAssignment != null
                        || tempInputVariable != null)
                    {
                        tempAssignment.IsReassignment = true;
                    }
                    foreach (var tempUsage in tempUsages)
                    {
                        if (tempUsage is PhiNode)
                        {
                            // The body reads a loop header's value before its backedge
                            // reassigns it: taken before the first feed moves the readers.
                            if (tempUsage is PhiNode { IsLoopHeader: true } header)
                            {
                                if (!_headerReaders.TryGetValue(header, out HashSet<HlslTreeNode> headerReaders))
                                {
                                    headerReaders = HlslTreeNode.NewNodeSet();
                                    headerReaders.UnionWith(header.Outputs.Where(reader => reader is not (PhiNode or TempAssignmentNode)));
                                    _headerReaders[header] = headerReaders;
                                }
                                if (ReferenceEquals(header.BackedgeValue, tempValue))
                                {
                                    tempAssignment.OldValueReaders.UnionWith(headerReaders.Where(reader => !ReferenceEquals(reader, tempValue)));
                                    // Read by a later statement of the body too (`iadd
                                    // r1.xy, r1.xxxx, l(-1, 1)`, then a store at r1.y):
                                    // written after `b--`, `b + 1` would read the new b.
                                    RecordOldValueReadsAfter((AssignmentStatement)statement, statements.Skip(i + 1).ToList(),
                                        headerReaders, tempValue);
                                }
                            }
                            foreach (var output in tempUsage.Outputs)
                            {
                                for (int j = 0; j < output.Inputs.Count; j++)
                                {
                                    if (output.Inputs[j] == tempUsage)
                                    {
                                        output.Inputs[j] = tempVariable;
                                    }
                                }
                                tempVariable.Outputs.Add(output);
                            }
                            // Else a second visit of the phi rewires readers again.
                            tempUsage.Outputs.Clear();
                            ReplaceInStatementNodes(tempUsage, tempVariable);
                        }
                        // A mixed reader keeps the expression (see mixedReaders).
                        else if (mixedReaders.TryGetValue(newAssignment.Key, out List<HlslTreeNode> mixed)
                            && mixed.Any(root => ReferenceEquals(root, tempUsage) || tempUsage.IsInputOf(root)))
                        {
                            tempValue.Outputs.Add(tempUsage);
                            continue;
                        }
                        // Kept so later rewiring (branch unification) finds the phi too.
                        tempVariable.Outputs.Add(tempUsage);
                        int index = tempUsage.Inputs.IndexOf(tempValue);
                        tempUsage.Inputs[index] = tempVariable;
                        tempAssignment.NewValueReaders.Add(tempUsage);
                    }
                    ReplaceInStatementNodes(tempValue, tempVariable);
                    ReplaceAnyAssignment(newAssignment.Key, tempValue, tempAssignment);
                    assignmentByKey[newAssignment.Key] = tempAssignment;
                }
            }

            // Recorded by assignment, not variable: unification re-points variables.
            foreach ((RegisterComponentKey key, TempAssignmentNode assignment) in assignmentByKey)
            {
                foreach (RegisterComponentKey fed in feeds[key])
                {
                    if (assignmentByKey.TryGetValue(fed, out TempAssignmentNode feeder))
                    {
                        assignment.DependsOnNewValueOf.Add(feeder);
                    }
                }
            }
            var assignmentStatement = (AssignmentStatement)statement;
            foreach ((RegisterComponentKey key, List<RegisterComponentKey> fedBy) in outputFeeds)
            {
                List<TempAssignmentNode> feeders = [.. fedBy
                    .Where(assignmentByKey.ContainsKey)
                    .Select(fed => assignmentByKey[fed])];
                if (feeders.Count != 0)
                {
                    assignmentStatement.OutputDependsOnNewValueOf[key] = feeders;
                }
            }
        }
        else if (statement is IfStatement ifStatement)
        {
            InsertTempVariableAssignments(ifStatement.TrueBody);
            if (ifStatement.FalseBody != null)
            {
                InsertTempVariableAssignments(ifStatement.FalseBody);
            }
            UnifyBranchVariables(ifStatement);
        }
        else if (statement is SwitchStatement switchStatement)
        {
            foreach (SwitchCase switchCase in switchStatement.Cases)
            {
                InsertTempVariableAssignments(switchCase.Body);
            }
            UnifyCaseVariables(switchStatement);
        }
        else if (statement is LoopStatement loopStatement)
        {
            // An assignment before the loop moves its header phi's readers onto
            // its variable (see the phi readers above); a join entering the loop
            // has no assignment, so its variable takes them here.
            foreach (PhiNode header in loopStatement.Outputs.Values.OfType<PhiNode>()
                .Where(phi => phi.IsLoopHeader && phi.Outputs.Count != 0).ToList())
            {
                // By now the join is lowered to its variable.
                if (GetExistingVariable(header.PreLoopValue) is TempVariableNode variable)
                {
                    foreach (var reader in header.Outputs)
                    {
                        for (int j = 0; j < reader.Inputs.Count; j++)
                        {
                            if (ReferenceEquals(reader.Inputs[j], header))
                            {
                                reader.Inputs[j] = variable;
                            }
                        }
                        variable.Outputs.Add(reader);
                    }
                    header.Outputs.Clear();
                    ReplaceInStatementNodes(header, variable);
                    ReplaceInStatementMaps(header, variable);
                }
            }
            InsertTempVariableAssignments(loopStatement.Body);

            if (i >= 1 && statements[i - 1] is AssignmentStatement preLoopStatement)
            {
                UseLoopVariablesInBody(loopStatement, preLoopStatement.Outputs, preLoopStatement);
            }
            else
            {
                // First in a branch, or after an if or another loop: what enters
                // was assigned further up.
                UseLoopVariablesInBody(loopStatement, loopStatement.Inputs, null);
            }
        }
    }

    /// <summary>
    /// The readers of a variable's old value that statements after the one
    /// reassigning it reach: an expression no register keeps (`s = t + x; t = s / 4;
    /// store(s)`), written out after the reassignment, would read the new value.
    /// Only the statements following in the same body: at their place the variable
    /// read is the value before the reassignment.
    /// </summary>
    private static void RecordOldValueReadsAfter(AssignmentStatement statement, List<IStatement> following,
        TempVariableNode variable, HlslTreeNode newValue)
    {
        RecordOldValueReadsAfter(statement, following, variable.Outputs, newValue);
    }

    private static void RecordOldValueReadsAfter(AssignmentStatement statement, List<IStatement> following,
        IEnumerable<HlslTreeNode> readers, HlslTreeNode newValue)
    {
        HashSet<HlslTreeNode> oldReaders = HlslTreeNode.NewNodeSet();
        foreach (HlslTreeNode reader in readers)
        {
            if (!ReferenceEquals(reader, newValue) && reader is not (PhiNode or TempAssignmentNode))
            {
                oldReaders.Add(reader);
            }
        }
        if (oldReaders.Count == 0 || following.Count == 0)
        {
            return;
        }
        var roots = new List<HlslTreeNode>();
        new StatementVisitor(following).Visit(later =>
        {
            roots.AddRange(later.HeldNodes);
            roots.AddRange(later.Outputs
                .Where(o => !(later.Inputs.TryGetValue(o.Key, out HlslTreeNode input) && ReferenceEquals(input, o.Value)))
                .Select(o => o.Value));
        });
        var seen = HlslTreeNode.NewNodeSet();
        var pending = new Stack<HlslTreeNode>(roots.Where(root => root != null));
        while (pending.Count != 0)
        {
            HlslTreeNode node = pending.Pop();
            if (!seen.Add(node) || ReferenceEquals(node, newValue) || node is TempVariableNode or PhiNode)
            {
                continue;
            }
            if (oldReaders.Contains(node))
            {
                if (!statement.OldValueReadsAfter.Any(n => ReferenceEquals(n, node)))
                {
                    statement.OldValueReadsAfter.Add(node);
                }
                continue;
            }
            foreach (HlslTreeNode input in node.Inputs)
            {
                pending.Push(input);
            }
        }
    }

    /// <summary>
    /// Whether the other lanes one instruction writes to the register here each
    /// read the variable they overwrite, as this lane does. Else the lanes would
    /// split between the old variable and a new one: a sprite's corner `mad
    /// r1.xy` over a register whose y it reads and x it does not came back as
    /// `float t5 = ...` and `t0.y = ...`. They are a new variable together.
    /// </summary>
    private static bool SiblingLanesReadTheirOldValues(KeyValuePair<RegisterComponentKey, HlslTreeNode> lane,
        IEnumerable<KeyValuePair<RegisterComponentKey, HlslTreeNode>> assignments, IStatement statement)
    {
        if (lane.Value.SourceInstruction == 0)
        {
            return true;
        }
        foreach (var other in assignments)
        {
            if (ReferenceEquals(other.Value, lane.Value)
                || !other.Key.RegisterKey.Equals(lane.Key.RegisterKey)
                || !HlslTreeNode.IsSameInstruction(other.Value, lane.Value))
            {
                continue;
            }
            statement.Inputs.TryGetValue(other.Key, out HlslTreeNode input);
            TempVariableNode old = (input as TempAssignmentNode)?.TempVariable
                ?? GetExistingVariable(input) ?? CarriedVariable(input);
            if (old == null || !Reads(other.Value, old))
            {
                return false;
            }
        }
        return true;
    }

    // The variable an if hands out, directly or via its join phi, so reassigning it
    // does not declare a second one.
    private static TempVariableNode GetExistingVariable(HlslTreeNode inputAssignment)
    {
        if (inputAssignment is TempVariableNode variable)
        {
            return variable;
        }
        // Not loop header phis. A phi of phis is one variable when every leaf is.
        if (inputAssignment is PhiNode phi && !phi.IsLoopHeader && phi.Inputs.Count != 0)
        {
            TempVariableNode merged = null;
            foreach (HlslTreeNode input in phi.Inputs)
            {
                TempVariableNode leaf = GetExistingVariable(input);
                if (leaf == null || (merged != null && !ReferenceEquals(leaf, merged)))
                {
                    return null;
                }
                merged = leaf;
            }
            return merged;
        }
        return null;
    }

    // A loop header phi whose values both went into one variable, as one entering
    // the loop in an assignment does: what follows the loop holds that variable.
    // The body's value may still be the join of a nested if, over that variable.
    private static TempVariableNode CarriedVariable(HlslTreeNode value)
    {
        if (value is not PhiNode { IsLoopHeader: true } header || header.Inputs.Count == 0)
        {
            return null;
        }
        TempVariableNode carried = GetExistingVariable(header.Inputs[0]);
        return carried != null && header.Inputs.All(input => ReferenceEquals(GetExistingVariable(input), carried))
            ? carried
            : null;
    }

    // A nested if's merged variable, where statements after the if in the branch
    // still carry the join it replaced (`if (..) y = a; else y = b; x = c;`).
    private static TempVariableNode NestedIfVariable(IList<IStatement> body,
        KeyValuePair<RegisterComponentKey, HlslTreeNode> output)
    {
        if (output.Value is not PhiNode)
        {
            return null;
        }
        for (int i = body.Count - 1; i >= 0; i--)
        {
            if (!body[i].Outputs.TryGetValue(output.Key, out HlslTreeNode value))
            {
                return null;
            }
            if (!ReferenceEquals(value, output.Value))
            {
                return body[i] is IfStatement ? value as TempVariableNode : null;
            }
        }
        return null;
    }

    // A branch whose loop hands out its header phi, the statements after the loop
    // carrying it through (`for (..) e += ..; mode = 6;`): the loop carries the
    // variable that enters it, which the body reassigns.
    private static TempVariableNode LoopCarriedVariable(IList<IStatement> body,
        KeyValuePair<RegisterComponentKey, HlslTreeNode> output)
    {
        if (output.Value is not PhiNode { IsLoopHeader: true })
        {
            return null;
        }
        for (int i = body.Count - 1; i >= 0; i--)
        {
            if (!body[i].Outputs.TryGetValue(output.Key, out HlslTreeNode value)
                || !ReferenceEquals(value, output.Value))
            {
                return null;
            }
            if (body[i] is LoopStatement loop)
            {
                return loop.Inputs.TryGetValue(output.Key, out HlslTreeNode entering)
                    ? (entering as TempAssignmentNode)?.TempVariable ?? GetExistingVariable(entering)
                    : null;
            }
        }
        return null;
    }

    /// <summary>
    /// Puts both branches' assignments of a register on one variable declared above
    /// the if; the first branch's variable wins and all become reassignments.
    /// </summary>
    private void UnifyBranchVariables(IfStatement ifStatement)
    {
        var variableByRegister = new Dictionary<RegisterComponentKey, TempVariableNode>();

        foreach (IList<IStatement> body in new[] { ifStatement.TrueBody, ifStatement.FalseBody })
        {
            if (body == null || body.Count == 0)
            {
                continue;
            }
            foreach (var output in body.Last().Outputs)
            {
                // Either an assignment, a nested if's merged variable, or what a loop
                // that ends the branch carries.
                var assignment = output.Value as TempAssignmentNode;
                // A loop's counter leaving the branch is no output of the if when
                // nothing after it reads the register: it stays the loop's own.
                TempVariableNode branchVariable =
                    assignment?.TempVariable ?? output.Value as TempVariableNode
                    ?? (ifStatement.Outputs.ContainsKey(output.Key) ? LoopCarriedVariable(body, output) : null)
                    ?? NestedIfVariable(body, output);
                if (branchVariable == null)
                {
                    continue;
                }
                // Carried through unchanged: not the branch's to assign.
                if (ifStatement.Inputs.TryGetValue(output.Key, out HlslTreeNode entryValue)
                    && ReferenceEquals(entryValue, output.Value))
                {
                    continue;
                }
                if (variableByRegister.TryGetValue(output.Key, out TempVariableNode variable))
                {
                    // May already be shared (two ifs in a row on one register).
                    if (assignment == null)
                    {
                        // A nested if's variable: its assignments are deeper in the body.
                        ReplaceTempVariable(branchVariable, variable);
                    }
                    else if (!ReferenceEquals(branchVariable, variable))
                    {
                        // A write updating the register's entry value (`cmp r0.w,
                        // -r0.w, a, b` names itself) holds the entry's variable,
                        // which reads above the if also read; renaming it would
                        // move those reads onto the join's variable, which they
                        // precede. Only the reads after the if follow the
                        // assignment onto the new variable.
                        if (Reads(assignment.Value, branchVariable))
                        {
                            ReplaceReadsAfter(ifStatement, branchVariable, variable);
                        }
                        else
                        {
                            branchVariable.Replace(variable);
                            // Replace does not reach held references.
                            ReplaceInStatementNodes(branchVariable, variable);
                        }
                        assignment.TempVariable = variable;
                    }
                }
                else
                {
                    variable = branchVariable;
                    variableByRegister.Add(output.Key, variable);
                }
                if (assignment != null)
                {
                    assignment.IsReassignment = true;
                }
                SetInMap(ifStatement.Outputs, output.Key, variable);
            }
        }
    }

    /// <summary>
    /// Moves the reads of a variable that follow an if onto another. Reads above
    /// the if and in its bodies keep the variable, as does a node computed on both
    /// sides of it.
    /// </summary>
    private void ReplaceReadsAfter(IfStatement ifStatement, TempVariableNode from, TempVariableNode to)
    {
        var inside = new HashSet<IStatement>(ReferenceEqualityComparer.Instance);
        foreach (IList<IStatement> body in new[] { ifStatement.TrueBody, ifStatement.FalseBody })
        {
            if (body != null)
            {
                new StatementVisitor(body).Visit(statement => inside.Add(statement));
            }
        }

        HashSet<HlslTreeNode> before = HlslTreeNode.NewNodeSet();
        HashSet<HlslTreeNode> after = HlslTreeNode.NewNodeSet();
        var afterStatements = new List<IStatement>();
        bool passed = false;
        new StatementVisitor(_statements).Visit(statement =>
        {
            if (ReferenceEquals(statement, ifStatement))
            {
                passed = true;
                return;
            }
            if (inside.Contains(statement))
            {
                return;
            }
            if (passed)
            {
                afterStatements.Add(statement);
            }
            foreach (HlslTreeNode root in statement.Outputs.Values.Concat(statement.HeldNodes))
            {
                CollectExpression(root, passed ? after : before);
            }
        });

        foreach (HlslTreeNode reader in from.Outputs.Distinct().ToList())
        {
            if (!after.Contains(reader) || before.Contains(reader))
            {
                continue;
            }
            for (int i = 0; i < reader.Inputs.Count; i++)
            {
                if (ReferenceEquals(reader.Inputs[i], from))
                {
                    reader.Inputs[i] = to;
                    from.Outputs.Remove(reader);
                    to.Outputs.Add(reader);
                }
            }
        }
        foreach (IStatement statement in afterStatements)
        {
            statement.ReplaceHeldNode(from, to);
        }
    }

    private static void CollectExpression(HlslTreeNode root, HashSet<HlslTreeNode> nodes)
    {
        var pending = new Stack<HlslTreeNode>();
        pending.Push(root);
        while (pending.Count != 0)
        {
            HlslTreeNode node = pending.Pop();
            if (node == null || !nodes.Add(node))
            {
                continue;
            }
            foreach (HlslTreeNode input in HlslTreeNode.TraversableInputs(node))
            {
                pending.Push(input);
            }
        }
    }

    /// <summary>
    /// <see cref="UnifyBranchVariables"/> for switch cases.
    /// </summary>
    private void UnifyCaseVariables(SwitchStatement switchStatement)
    {
        var variableByRegister = new Dictionary<RegisterComponentKey, TempVariableNode>();

        foreach (SwitchCase switchCase in switchStatement.Cases)
        {
            if (switchCase.Body.Count == 0)
            {
                continue;
            }
            foreach (var caseOutput in switchCase.Body.Last().Outputs)
            {
                if (caseOutput.Value is not TempAssignmentNode caseAssignment)
                {
                    continue;
                }
                if (variableByRegister.TryGetValue(caseOutput.Key, out var sharedVariable))
                {
                    caseAssignment.TempVariable = sharedVariable;
                }
                else
                {
                    variableByRegister[caseOutput.Key] = caseAssignment.TempVariable;
                }
                // The declaration is hoisted above the switch, so every case reassigns.
                caseAssignment.IsReassignment = true;
            }
        }

        // A case ending in a nested if/switch carries out a join phi; its variable is
        // what the case assigns. Done after the plain assignments so that one of
        // theirs, which the enclosing scope reads, owns the register.
        foreach (SwitchCase switchCase in switchStatement.Cases)
        {
            if (switchCase.Body.Count == 0)
            {
                continue;
            }
            foreach (var caseOutput in switchCase.Body.Last().Outputs)
            {
                if (caseOutput.Value is not PhiNode
                    || VariableAssignedInBody(switchCase.Body, caseOutput.Key)
                        is not TempVariableNode nested)
                {
                    continue;
                }
                if (variableByRegister.TryGetValue(caseOutput.Key, out var owner))
                {
                    Reassign(switchCase.Body, nested, owner);
                }
                else
                {
                    variableByRegister[caseOutput.Key] = nested;
                }
            }
        }

        // A break nested in an if carries that if's join variable out of the case
        // even when the case ends with a plain assignment after the if. It must
        // share the case's variable, or the enclosing scope reads an unset one.
        foreach (SwitchCase switchCase in switchStatement.Cases)
        {
            foreach (IfStatement bodyIf in switchCase.Body.OfType<IfStatement>())
            {
                foreach (var ifOutput in bodyIf.Outputs.ToList())
                {
                    if (ifOutput.Value is not TempVariableNode carried
                        || !variableByRegister.TryGetValue(ifOutput.Key, out var owner)
                        || ReferenceEquals(carried, owner)
                        || (bodyIf.Inputs.TryGetValue(ifOutput.Key, out HlslTreeNode entryValue)
                            && ReferenceEquals(entryValue, carried)))
                    {
                        continue;
                    }
                    Reassign(switchCase.Body, carried, owner);
                }
            }
        }

        // The first case's variable may have taken the register's type for a literal
        // (`r0.x` held the selector, an int, before `mov r0.x, l(1.0)`); the
        // values the cases assign say what the variable holds.
        foreach (var entry in variableByRegister)
        {
            List<bool?> kinds = [.. switchStatement.Cases
                .Where(c => c.Body.Count != 0)
                .Select(c => c.Body.Last().Outputs.TryGetValue(entry.Key, out HlslTreeNode value)
                        && value is TempAssignmentNode assigned
                    ? ValueTypes.IsIntegerValue(assigned.Value)
                    : null)];
            if (entry.Value.IsInteger && kinds.Contains(false) && !kinds.Contains(true))
            {
                entry.Value.IsInteger = false;
                entry.Value.IsBits = false;
                entry.Value.IsUnsigned = false;
            }
        }

        foreach (var entry in variableByRegister)
        {
            SetInMap(switchStatement.Outputs, entry.Key, entry.Value);
        }
    }

    /// <summary>
    /// The variable the case last put the register in, looking back past the break.
    /// </summary>
    private static TempVariableNode VariableAssignedInBody(
        IList<IStatement> body, RegisterComponentKey key)
    {
        for (int i = body.Count - 1; i >= 0; i--)
        {
            if (!body[i].Outputs.TryGetValue(key, out HlslTreeNode output))
            {
                continue;
            }
            if (output is TempVariableNode variable)
            {
                return variable;
            }
            if (output is TempAssignmentNode assignment)
            {
                return assignment.TempVariable;
            }
        }
        return null;
    }

    /// <summary>
    /// Points every assignment and read of one variable in the body at another.
    /// </summary>
    private void Reassign(
        IList<IStatement> body, TempVariableNode from, TempVariableNode to)
    {
        if (ReferenceEquals(from, to))
        {
            return;
        }

        // Graph reads (e.g. a nested loop's backedge) and held reads (a store's
        // operands) as well as assignments, or they name an undeclared variable.
        from.Replace(to);
        ReplaceInStatementNodes(from, to);

        new StatementVisitor(body).Visit(statement =>
        {
            foreach (var output in statement.Outputs.ToList())
            {
                if (output.Value is TempAssignmentNode assignment
                    && ReferenceEquals(assignment.TempVariable, from))
                {
                    assignment.TempVariable = to;
                    assignment.IsReassignment = true;
                }
                else if (ReferenceEquals(output.Value, from))
                {
                    SetInMap(statement.Outputs, output.Key, to);
                }
            }
            foreach (var input in statement.Inputs
                .Where(i => ReferenceEquals(i.Value, from)).ToList())
            {
                SetInMap(statement.Inputs, input.Key, to);
            }
        });
    }

    private void SetReturnStatement(IList<IStatement> statements)
    {
        IStatement lastStatement = statements.LastOrDefault();

        if (lastStatement is null or ReturnStatement)
        {
            return;
        }

        // Geometry and compute shaders return void.
        if (!_hasReturnValue)
        {
            return;
        }

        if (lastStatement is AssignmentStatement)
        {
            statements[statements.Count - 1] =
                new ReturnStatement(lastStatement.Inputs, lastStatement.Outputs);
            return;
        }
        if (lastStatement is IfStatement ifStatement)
        {
            // One return after the if where possible: a return per branch costs fxc
            // a ret instruction apiece.
            if (ifStatement.FalseBody != null && !_hasOutputStruct
                && !ReturnOnceAfter(statements, ifStatement))
            {
                SetReturnStatement(ifStatement.TrueBody);
                SetReturnStatement(ifStatement.FalseBody);
            }
            else
            {
                statements.Add(new ReturnStatement(ifStatement.Outputs));
            }
            return;
        }
        if (lastStatement is LoopStatement || lastStatement is ClipStatement
            || lastStatement is DiscardStatement
            || lastStatement is BreakStatement || lastStatement is ContinueStatement
            || lastStatement is SwitchStatement
            // A side-effect statement can still precede a returned value.
            || lastStatement is AppendStatement
            || lastStatement is StoreStructuredStatement
            || lastStatement is StoreTypedStatement
            || lastStatement is BufferAppendStatement
            || lastStatement is AtomicStatement
            || lastStatement is CounterCallStatement
            || lastStatement is IndexableTempStoreStatement
            || lastStatement is RestartStripStatement
            || lastStatement is SyncStatement)
        {
            statements.Add(new ReturnStatement(lastStatement.Outputs));
            return;
        }
        throw new NotImplementedException(lastStatement.GetType().Name);
    }

    /// <summary>
    /// For an if/else whose branches both end by writing the whole single output,
    /// gives the output a variable both assign so the caller returns once after the
    /// if, matching the bytecode's single ret.
    /// </summary>
    private bool ReturnOnceAfter(IList<IStatement> statements, IfStatement ifStatement)
    {
        if (FallThroughPaths(ifStatement).Count != 2)
        {
            return false;
        }
        // An output assignment holds every active lane.
        AssignmentStatement written = null;
        new StatementVisitor(ifStatement.TrueBody).Visit(statement =>
        {
            if (statement is AssignmentStatement assignment && assignment.Outputs.Keys
                .Any(key => key.RegisterKey.IsOutput && !IsCarried(assignment, key)))
            {
                written = assignment;
            }
        });
        List<RegisterComponentKey> outputs = [.. (written?.Outputs.Keys ?? [])
            .Where(key => key.RegisterKey.IsOutput)
            .OrderBy(key => key.ComponentIndex)];
        // SM4+ only; a ps_3_0 return per branch costs nothing.
        if (outputs.Count == 0
            || outputs[0].RegisterKey is not D3D10RegisterKey
            || outputs.Select(key => key.RegisterKey).Distinct().Count() != 1
            // Written in every path, not carried in from before the if.
            || !outputs.All(key => LastWrite(ifStatement.TrueBody, key) != null
                && LastWrite(ifStatement.FalseBody, key) != null))
        {
            return false;
        }
        foreach (RegisterComponentKey key in outputs)
        {
            var variable = new TempVariableNode
            {
                IsInteger = _integerOperandAnalysis?.IsIntegerOutputSignature(key) == true,
            };
            AssignJoinedOutput(ifStatement, key, variable);
            SetInMap(ifStatement.Outputs, key, variable);
        }
        return true;
    }

    // The branches that reach the end of the if (an absent else is an empty one).
    private static List<IList<IStatement>> FallThroughPaths(IfStatement ifStatement)
    {
        return [.. new[] { ifStatement.TrueBody, ifStatement.FalseBody ?? [] }
            .Where(body => body.Count == 0 || body[^1] is not
                (ReturnStatement or DiscardStatement or BreakStatement or ContinueStatement))];
    }

    // The body's last write of the lane when every path through it writes the lane:
    // an assignment, or an if whose branches each write it. Null otherwise.
    private static IStatement LastWrite(IList<IStatement> body, RegisterComponentKey key)
    {
        for (int i = body.Count - 1; i >= 0; i--)
        {
            IStatement statement = body[i];
            if (statement is AssignmentStatement assignment)
            {
                if (assignment.Outputs.ContainsKey(key) && !IsCarried(assignment, key))
                {
                    return assignment;
                }
            }
            else if (statement is IfStatement nested)
            {
                List<IList<IStatement>> paths = FallThroughPaths(nested);
                int writing = paths.Count(path => Writes(path, key));
                if (writing != 0)
                {
                    return writing == paths.Count && paths.All(path => LastWrite(path, key) != null)
                        ? nested : null;
                }
            }
            else if (Writes([statement], key))
            {
                return null;
            }
        }
        return null;
    }

    private static bool Writes(IList<IStatement> statements, RegisterComponentKey key)
    {
        bool writes = false;
        new StatementVisitor(statements).Visit(statement => writes |= statement is AssignmentStatement
            && statement.Outputs.ContainsKey(key) && !IsCarried(statement, key));
        return writes;
    }

    // An if writing some output lanes, then later statements and the return: the
    // single-value return reads those lanes from the if's join. An if at the end
    // returns in its branches instead (or via ReturnOnceAfter), but still returns
    // lanes earlier ifs joined. A ret inside a block reads them the same way.
    private void FindReturnedOutputJoins()
    {
        if (!_hasReturnValue || _hasOutputStruct || _statements.Count == 0)
        {
            return;
        }
        List<IStatement> returns = [];
        if (_statements[^1] is not ReturnStatement)
        {
            returns.Add(_statements[^1]);
        }
        new StatementVisitor(_statements).Visit(statement =>
        {
            if (statement is ReturnStatement)
            {
                returns.Add(statement);
            }
        });
        new StatementVisitor(_statements).Visit(statement =>
        {
            if (statement is not IfStatement ifStatement || ReferenceEquals(statement, _statements[^1]))
            {
                return;
            }
            foreach (var output in ifStatement.Outputs)
            {
                if (output.Key.RegisterKey.IsOutput
                    && output.Value is PhiNode { IsLoopHeader: false } join
                    && !(ifStatement.Inputs.TryGetValue(output.Key, out HlslTreeNode entry)
                        && ReferenceEquals(entry, join))
                    && returns.Any(r => r.Outputs.TryGetValue(output.Key, out HlslTreeNode returned)
                        && ReferenceEquals(returned, join)))
                {
                    _returnedOutputJoins[join] = ifStatement;
                }
            }
        });
    }

    // Each joined lane becomes a variable every branch assigns.
    private void LowerReturnedOutputJoins()
    {
        foreach ((PhiNode join, IfStatement ifStatement) in _returnedOutputJoins)
        {
            RegisterComponentKey key = ifStatement.Outputs.First(o => ReferenceEquals(o.Value, join)).Key;
            var variable = new TempVariableNode
            {
                IsInteger = _integerOperandAnalysis?.IsIntegerOutputSignature(key) == true,
            };
            AssignJoinedOutput(ifStatement, key, variable);
            new StatementVisitor(_statements).Visit(statement =>
            {
                foreach (var map in new[] { statement.Outputs, statement.Inputs })
                {
                    if (map.TryGetValue(key, out HlslTreeNode held) && ReferenceEquals(held, join))
                    {
                        SetInMap(map, key, variable);
                    }
                }
            });
            ReplaceInStatementNodes(join, variable);
        }
    }

    private void AssignJoinedOutput(IfStatement ifStatement, RegisterComponentKey key,
        TempVariableNode variable)
    {
        foreach (IList<IStatement> body in FallThroughPaths(ifStatement))
        {
            IStatement write = LastWrite(body, key);
            if (write is IfStatement nested)
            {
                AssignJoinedOutput(nested, key, variable);
            }
            else if (write != null)
            {
                SetInMap(write.Outputs, key, new TempAssignmentNode(variable, write.Outputs[key]) { IsReassignment = true });
            }
            else
            {
                // A lane one branch leaves as it was before the if.
                throw new NotImplementedException("An output lane assigned in only some branches of an if.");
            }
        }
    }

    private static bool IsCarried(IStatement statement, RegisterComponentKey key)
    {
        return statement.Inputs.TryGetValue(key, out HlslTreeNode input)
            && ReferenceEquals(input, statement.Outputs[key]);
    }

    /// <summary>
    /// A register assigned before the loop reuses that variable wherever the body
    /// assigns it, including inside branches and before a <c>continue</c>.
    /// </summary>
    private void UseLoopVariablesInBody(LoopStatement loopStatement,
        IDictionary<RegisterComponentKey, HlslTreeNode> preLoopValues, IStatement preLoopStatement)
    {
        new StatementVisitor(loopStatement.Body).Visit(bodyStatement =>
        {
            foreach (var bodyOutput in bodyStatement.Outputs.ToList())
            {
                if (!preLoopValues.TryGetValue(bodyOutput.Key, out var preLoopValue)
                    || ((preLoopValue as TempAssignmentNode)?.TempVariable ?? GetExistingVariable(preLoopValue))
                        is not TempVariableNode loopVariable)
                {
                    continue;
                }

                if (bodyOutput.Value is TempAssignmentNode bodyAssignment)
                {
                    // Readers too, not just the assignment's property.
                    ReplaceLoopVariable(bodyAssignment.TempVariable, loopVariable, loopStatement, preLoopStatement);
                }
                else if (bodyOutput.Value is TempVariableNode joinVariable)
                {
                    // A branch join's own variable is the loop-carried one.
                    ReplaceLoopVariable(joinVariable, loopVariable, loopStatement, preLoopStatement);
                }
                else if (bodyOutput.Value is PhiNode joinPhi && !joinPhi.IsLoopHeader)
                {
                    // Unlowered join phi: its operands are the shared variable.
                    foreach (var branchVariable in joinPhi.Inputs.OfType<TempVariableNode>().ToList())
                    {
                        ReplaceTempVariable(branchVariable, loopVariable);
                    }
                }
            }
        });
    }

    // A loop header's readers as the body has them, before a feed rewires them.
    private readonly Dictionary<PhiNode, HashSet<HlslTreeNode>> _headerReaders = new(ReferenceEqualityComparer.Instance);

    // Variables a zero declares that only joins read: a temp read before any
    // write, which has no type of its own.
    private readonly Dictionary<TempVariableNode, TempAssignmentNode> _zeroDeclared =
        new(ReferenceEqualityComparer.Instance);

    // Merges, for SplitUncarriedLoopValues to revisit.
    private readonly List<(LoopStatement Loop, IStatement PreLoop, TempVariableNode Carried,
        TempVariableNode Own, List<TempAssignmentNode> Assignments)> _loopMerges = [];

    private void ReplaceLoopVariable(TempVariableNode from, TempVariableNode to,
        LoopStatement loop, IStatement preLoop)
    {
        if (!ReferenceEquals(from, to))
        {
            List<TempAssignmentNode> assignments = [];
            new StatementVisitor(loop.Body).Visit(statement =>
            {
                assignments.AddRange(statement.Outputs.Values.OfType<TempAssignmentNode>()
                    .Where(a => ReferenceEquals(a.TempVariable, from) && !assignments.Contains(a)));
            });
            _loopMerges.Add((loop, preLoop, to, from, assignments));
        }
        ReplaceTempVariable(from, to);
    }

    /// <summary>
    /// Undoes a merge from <see cref="UseLoopVariablesInBody"/> where the variable
    /// is dead at the loop head and after the loop: fxc only reused the register,
    /// so e.g. an int load need not live in a float variable.
    /// </summary>
    private void SplitUncarriedLoopValues()
    {
        foreach (var carry in _loopMerges.Where(c => c.PreLoop != null))
        {
            VariableLiveness liveness = VariableLiveness.Analyze(_statements, exact: true);
            if (liveness.MayBeReadAfter(carry.Carried, carry.PreLoop)
                || liveness.MayBeLiveAfter(carry.Carried, carry.Loop))
            {
                continue;
            }
            // Every in-loop assignment must be of the other type, or it would be
            // renamed too.
            List<TempAssignmentNode> inLoop = [];
            new StatementVisitor(carry.Loop.Body).Visit(statement =>
            {
                inLoop.AddRange(statement.Outputs.Values.OfType<TempAssignmentNode>()
                    .Where(a => ReferenceEquals(a.TempVariable, carry.Carried) && !inLoop.Contains(a)));
            });
            if (inLoop.Count == 0 || !inLoop.All(carry.Assignments.Contains))
            {
                continue;
            }
            TempVariableNode own = carry.Own;
            own.Outputs.Clear();
            HashSet<HlslTreeNode> seen = HlslTreeNode.NewNodeSet();
            var pending = new Stack<HlslTreeNode>();
            // Walk from computed (not carried) values, stopping at other assignments.
            new StatementVisitor(carry.Loop.Body).Visit(statement =>
            {
                foreach (var output in statement.Outputs.ToList())
                {
                    if (ReferenceEquals(output.Value, carry.Carried))
                    {
                        SetInMap(statement.Outputs, output.Key, own);
                    }
                    else if (statement is not (IfStatement or LoopStatement or SwitchStatement)
                        && !(statement.Inputs.TryGetValue(output.Key, out HlslTreeNode input)
                            && ReferenceEquals(input, output.Value)))
                    {
                        pending.Push(output.Value);
                    }
                }
                foreach (HlslTreeNode held in statement.HeldNodes)
                {
                    pending.Push(held);
                }
                statement.ReplaceHeldNode(carry.Carried, own);
            });
            HashSet<HlslTreeNode> roots = HlslTreeNode.NewNodeSet();
            foreach (HlslTreeNode root in pending)
            {
                roots.Add(root);
            }
            while (pending.Count != 0)
            {
                HlslTreeNode node = pending.Pop();
                if (node == null || node is TempVariableNode || !seen.Add(node))
                {
                    continue;
                }
                if (node is TempAssignmentNode assignment)
                {
                    if (!roots.Contains(node))
                    {
                        continue;
                    }
                    if (ReferenceEquals(assignment.TempVariable, carry.Carried))
                    {
                        assignment.TempVariable = own;
                    }
                }
                for (int i = 0; i < node.Inputs.Count; i++)
                {
                    if (ReferenceEquals(node.Inputs[i], carry.Carried))
                    {
                        node.Inputs[i] = own;
                        carry.Carried.Outputs.Remove(node);
                        own.Outputs.Add(node);
                    }
                    else
                    {
                        pending.Push(node.Inputs[i]);
                    }
                }
            }
        }
    }

    /// <summary>
    /// Rewrites every reference to a variable: graph edges, held nodes, statement
    /// maps and <see cref="TempAssignmentNode.TempVariable"/>, none of which Replace
    /// alone reaches.
    /// </summary>
    private void ReplaceTempVariable(TempVariableNode from, TempVariableNode to)
    {
        if (ReferenceEquals(from, to))
        {
            return;
        }

        from.Replace(to);
        ReplaceInStatementNodes(from, to);

        new StatementVisitor(_statements).Visit(statement =>
        {
            foreach (var output in statement.Outputs.Where(o => ReferenceEquals(o.Value, from)).ToList())
            {
                SetInMap(statement.Outputs, output.Key, to);
            }
            foreach (var input in statement.Inputs.Where(i => ReferenceEquals(i.Value, from)).ToList())
            {
                SetInMap(statement.Inputs, input.Key, to);
            }
            foreach (var assignment in statement.Outputs.Values
                .Concat(statement.Inputs.Values)
                .OfType<TempAssignmentNode>())
            {
                if (ReferenceEquals(assignment.TempVariable, from))
                {
                    assignment.TempVariable = to;
                    assignment.IsReassignment = true;
                }
            }
        });
    }

    /// <summary>
    /// Registers with a component a statement holds and something else also reads.
    /// By register, since components are named together or not at all.
    /// </summary>
    private HashSet<RegisterComponentKey> SharedWithHoldingStatement(
        IEnumerable<KeyValuePair<RegisterComponentKey, HlslTreeNode>> assignments)
    {
        List<KeyValuePair<RegisterComponentKey, HlslTreeNode>> all = [.. assignments];
        var shared = new HashSet<RegisterComponentKey>();
        foreach (var assignment in all)
        {
            if (!IsSharedWithHoldingStatement(assignment.Value))
            {
                continue;
            }
            shared.Add(assignment.Key);
            // Plus sibling components from the same instruction only.
            foreach (var sibling in all)
            {
                if (!sibling.Key.RegisterKey.Equals(assignment.Key.RegisterKey)
                    || ReferenceEquals(sibling.Value, assignment.Value))
                {
                    continue;
                }
                if (IsSameValue(sibling.Value, assignment.Value))
                {
                    shared.Add(sibling.Key);
                }
            }
        }
        return shared;
    }

    /// <summary>
    /// A load lane, or a value reading one, whose reader also reads another lane of
    /// that load inline: through operations with no output of their own, the lane's
    /// register written again. With <paramref name="sameElement"/>, for a value
    /// broadcast to an instruction's lanes, another member of the load's structured
    /// element counts too.
    /// </summary>
    private static bool IsReadBesideInlineLane(HlslTreeNode value, HlslTreeNode reader,
        HashSet<HlslTreeNode> outputValues, bool sameElement = false)
    {
        HlslTreeNode[] lanes = value is LoadStructuredNode load ? [load] : [.. value.Inputs.OfType<LoadStructuredNode>()];
        if (lanes.Length == 0)
        {
            return false;
        }
        HashSet<HlslTreeNode> seen = HlslTreeNode.NewNodeSet();
        var pending = new Stack<HlslTreeNode>(reader.Inputs);
        while (pending.Count != 0)
        {
            HlslTreeNode node = pending.Pop();
            if (ReferenceEquals(node, value) || outputValues.Contains(node) || !seen.Add(node))
            {
                continue;
            }
            if (node is LoadStructuredNode)
            {
                if (lanes.Any(lane => !ReferenceEquals(lane, node)
                    && (IsSameValue(lane, node) || sameElement && IsSameElement(lane, node))))
                {
                    return true;
                }
            }
            else if (node is Operation)
            {
                foreach (HlslTreeNode input in node.Inputs)
                {
                    pending.Push(input);
                }
            }
        }
        return false;
    }

    /// <summary>
    /// Written by the same instruction, so components of one value.
    /// </summary>
    private static bool IsSameValue(HlslTreeNode a, HlslTreeNode b)
    {
        return HlslTreeNode.IsSameInstruction(a, b);
    }

    /// <summary>
    /// The readers when there is one, or when they are lanes of one instruction
    /// (a value broadcast to `v * w.xxxx`): read once either way. Otherwise empty.
    /// </summary>
    private static HlslTreeNode[] OneInstructionsLanes(IList<HlslTreeNode> readers)
    {
        if (readers.Count == 1)
        {
            return [readers[0]];
        }
        HlslTreeNode[] distinct = [.. readers.Distinct(ReferenceEqualityComparer.Instance).Cast<HlslTreeNode>()];
        return distinct.Length == readers.Count && distinct.Length > 1
            && distinct.All(r => HlslTreeNode.IsSameInstruction(r, distinct[0]))
            ? distinct
            : [];
    }

    /// <summary>
    /// Two members of one structured element (`src[i].v` and `src[i].w`), which fxc
    /// loads together in the order they are read.
    /// </summary>
    private static bool IsSameElement(HlslTreeNode a, HlslTreeNode b)
    {
        return a is LoadStructuredNode { IsRaw: false } first && b is LoadStructuredNode { IsRaw: false } second
            && ReferenceEquals(first.Address, second.Address)
            && first.Value is RegisterInputNode resource1 && second.Value is RegisterInputNode resource2
            && resource1.RegisterComponentKey.RegisterKey.Equals(resource2.RegisterComponentKey.RegisterKey);
    }

    /// <summary>
    /// A thread id in bytes, `gi << 2`, read only as the dword offset of groupshared
    /// elements, each written as its index, `g0[1][gi]`. Named, it read `g0[1][t0 /
    /// 4]`, and fxc computed the offset twice. The id never changes, so written
    /// again anywhere it is the same value.
    /// </summary>
    /// <summary>
    /// A copy of a thread's id, which fxc moves into a register an inner loop
    /// reads, through another register first: `uint t1 = sv_groupindex;` in the
    /// outer loop of a bitonic sort. The id is the same everywhere, so the loop
    /// reads it by its own name.
    /// </summary>
    private static bool IsThreadIdCopy(HlslTreeNode value)
    {
        if (value is not MoveOperation)
        {
            return false;
        }
        while (value is MoveOperation move)
        {
            value = move.Value;
        }
        return value is RegisterInputNode { RegisterComponentKey.RegisterKey: D3D10RegisterKey
            {
                OperandType: OperandType.InputThreadID or OperandType.InputThreadGroupID
                    or OperandType.InputThreadIDInGroup or OperandType.InputThreadIDInGroupFlattened,
            } };
    }

    private bool IsGroupSharedDwordOffset(HlslTreeNode value)
    {
        HlslTreeNode id = value switch
        {
            ShiftLeftOperation { Value: var shifted, Amount: ConstantNode { IntegerValue: 2 } } => shifted,
            MultiplyOperation { Inputs: [ConstantNode { IntegerValue: 4 }, var factor] } => factor,
            MultiplyOperation { Inputs: [var factor, ConstantNode { IntegerValue: 4 }] } => factor,
            _ => null,
        };
        if (id is not RegisterInputNode { RegisterComponentKey.RegisterKey: D3D10RegisterKey
            {
                OperandType: OperandType.InputThreadID or OperandType.InputThreadGroupID
                    or OperandType.InputThreadIDInGroup or OperandType.InputThreadIDInGroupFlattened,
            } })
        {
            return false;
        }
        if (!value.Outputs.All(reader => reader is LoadStructuredNode load
            && ReferenceEquals(load.ByteOffset, value) && !ReferenceEquals(load.Address, value)
            && IsGroupSharedMemory(load.Value)))
        {
            return false;
        }
        bool offsetOnly = true;
        bool held = false;
        new StatementVisitor(_statements).Visit(statement =>
        {
            if (!statement.HeldNodes.Contains(value))
            {
                return;
            }
            held = true;
            offsetOnly &= statement is StoreStructuredStatement store
                && ReferenceEquals(store.ByteOffset, value) && !ReferenceEquals(store.Address, value)
                && !store.Values.Contains(value) && IsGroupSharedMemory(store.Destination);
        });
        return offsetOnly && (held || value.Outputs.Count != 0);
    }

    private static bool IsGroupSharedMemory(HlslTreeNode node)
    {
        return node is RegisterInputNode { RegisterComponentKey.RegisterKey: D3D10RegisterKey
        {
            OperandType: OperandType.ThreadGroupSharedMemory,
        } };
    }

    /// <summary>
    /// Held and read elsewhere too, so inlining would compute it twice. A sole
    /// holder inlines the expression.
    /// </summary>
    private bool IsSharedWithHoldingStatement(HlslTreeNode node)
    {
        int holders = 0;
        if (_namedHolderCounts != null)
        {
            _namedHolderCounts.TryGetValue(node, out holders);
        }
        else
        {
            VisitNamedSlotHolders(statement =>
            {
                if (statement.NamedHeldNodes.Contains(node))
                {
                    holders++;
                }
            });
        }
        return holders > 1 || (holders == 1 && node.Outputs.Count != 0);
    }

    // Per node, how many statements hold it by name, while no statement's held
    // nodes change; null otherwise. Matched as Contains matches, a constant by value.
    private Dictionary<HlslTreeNode, int> _namedHolderCounts;

    private Dictionary<HlslTreeNode, int> CountNamedHolders()
    {
        var counts = new Dictionary<HlslTreeNode, int>();
        new StatementVisitor(_statements).Visit(statement =>
        {
            foreach (HlslTreeNode node in statement.NamedHeldNodes.Where(node => node != null).Distinct())
            {
                counts[node] = counts.GetValueOrDefault(node) + 1;
            }
        });
        return counts;
    }

    /// <summary>
    /// Whether an unread value is the one a break/continue carries out of the loop.
    /// No graph node reads it (the loop phi reads the end-of-body value), so it is
    /// decided by register: carried when the loop hands that register on to a
    /// reader. Not by node shape, which misses e.g. a sample taken before a break.
    /// </summary>
    private bool IsCarriedByJump(IStatement jump, HlslTreeNode node)
    {
        if (node.Outputs.Count != 0
            || !_carriedByJump.TryGetValue(jump, out HashSet<RegisterComponentKey> carried))
        {
            return false;
        }
        return jump.Outputs
            .Any(parting => ReferenceEquals(parting.Value, node) && carried.Contains(parting.Key));
    }

    /// <summary>
    /// Per break/continue, the keys its loop hands on to a reader. Computed once
    /// up front: <see cref="InsertTempVariableAssignments"/> clears the loop phi's
    /// readers, and the removal and insertion passes must agree. A break in a
    /// switch keeps the enclosing loop, erring towards observable.
    /// </summary>
    private void FindCarriedByJump()
    {
        FindCarriedByJump(_statements, null);
    }

    private void FindCarriedByJump(IList<IStatement> statements, LoopStatement loop)
    {
        foreach (IStatement statement in statements)
        {
            if (statement is BreakStatement or ContinueStatement && loop != null)
            {
                // Read through the graph, or held by a statement after the loop:
                // `outTex[i] = col` after fxc's `mov r2, 0` at the body's end has
                // left the header phi of a value set before a break no graph reader.
                _carriedByJump[statement] = [.. loop.Outputs
                    .Where(carried => carried.Value.Outputs.Count != 0
                        || carried.Value is PhiNode { IsLoopHeader: true }
                            && IsRenderedByAnyStatement(carried.Value))
                    .Select(carried => carried.Key)];
            }
            if (statement is IfStatement ifStatement)
            {
                FindCarriedByJump(ifStatement.TrueBody, loop);
                if (ifStatement.FalseBody != null)
                {
                    FindCarriedByJump(ifStatement.FalseBody, loop);
                }
            }
            else if (statement is LoopStatement inner)
            {
                FindCarriedByJump(inner.Body, inner);
            }
            else if (statement is SwitchStatement switchStatement)
            {
                foreach (SwitchCase switchCase in switchStatement.Cases)
                {
                    FindCarriedByJump(switchCase.Body, loop);
                }
            }
        }
    }

    /// <summary>
    /// An output read from a UAV or groupshared memory that a later statement writes
    /// is named where it is read: the return written after the store would read the
    /// stored value instead.
    /// </summary>
    private void NameOutputLoadsBeforeWrites()
    {
        // An output struct is assigned where the value is made, not at the return.
        if (!_hasReturnValue || _hasOutputStruct)
        {
            return;
        }
        List<IStatement> order = [];
        new StatementVisitor(_statements).Visit(order.Add);
        for (int i = 0; i < order.Count; i++)
        {
            if (order[i] is not AssignmentStatement statement)
            {
                continue;
            }
            HashSet<RegisterKey> writtenLater = [.. order.Skip(i + 1).SelectMany(WrittenMemory)];
            if (writtenLater.Count == 0)
            {
                continue;
            }
            foreach (var output in statement.Outputs.Where(o => o.Key.RegisterKey.IsOutput).ToList())
            {
                HlslTreeNode value = output.Value;
                if (value is TempAssignmentNode or TempVariableNode or ConstantNode
                    || IsCarried(statement, output.Key)
                    || !ReadMemory(value).Overlaps(writtenLater))
                {
                    continue;
                }
                var variable = new TempVariableNode
                {
                    IsInteger = _integerOperandAnalysis?.IsIntegerOutputSignature(output.Key) == true,
                };
                SetInMap(statement.Outputs, output.Key, new TempAssignmentNode(variable, value));
                foreach (IStatement later in order.Skip(i + 1))
                {
                    foreach (var map in new[] { later.Inputs, later.Outputs })
                    {
                        if (map.TryGetValue(output.Key, out HlslTreeNode held) && ReferenceEquals(held, value))
                        {
                            SetInMap(map, output.Key, variable);
                        }
                    }
                }
            }
        }
    }

    // The UAVs and groupshared memory a statement writes.
    private static IEnumerable<RegisterKey> WrittenMemory(IStatement statement)
    {
        HlslTreeNode destination = statement switch
        {
            StoreStructuredStatement store => store.Destination,
            StoreTypedStatement store => store.Destination,
            AtomicStatement atomic => atomic.Destination,
            _ => null,
        };
        return destination is RegisterInputNode register ? [register.RegisterComponentKey.RegisterKey] : [];
    }

    // The UAVs and groupshared memory an expression loads from, short of variables.
    private static HashSet<RegisterKey> ReadMemory(HlslTreeNode value)
    {
        var read = new HashSet<RegisterKey>();
        var seen = HlslTreeNode.NewNodeSet();
        var pending = new Stack<HlslTreeNode>();
        pending.Push(value);
        while (pending.Count != 0)
        {
            HlslTreeNode node = pending.Pop();
            if (!seen.Add(node) || node is TempVariableNode)
            {
                continue;
            }
            HlslTreeNode loaded = (node as LoadStructuredNode)?.Value ?? (node as ResourceLoadNode)?.Inputs[0];
            if (loaded is RegisterInputNode resource)
            {
                read.Add(resource.RegisterComponentKey.RegisterKey);
            }
            foreach (HlslTreeNode input in node.Inputs)
            {
                pending.Push(input);
            }
        }
        return read;
    }

    private bool? OutputTypeHolding(HlslTreeNode node)
    {
        if (_integerOperandAnalysis == null)
        {
            return null;
        }
        var types = new HashSet<bool>();
        new StatementVisitor(_statements).Visit(statement =>
        {
            foreach (var output in statement.Outputs)
            {
                HlslTreeNode value = output.Value;
                while (value is MoveOperation move)
                {
                    value = move.Inputs[0];
                }
                if (output.Key.RegisterKey.IsOutput && ReferenceEquals(value, node)
                    && !IsCarried(statement, output.Key))
                {
                    types.Add(_integerOperandAnalysis.IsIntegerOutputSignature(output.Key));
                }
            }
        });
        return types.Count == 1 ? types.Single() : null;
    }

    // The stores and jumps, and the statements with a named slot (fixed by the
    // statement's kind), in visiting order, while no statement is added or
    // removed; null otherwise.
    private List<IStatement> _storesAndJumps;
    private List<IStatement> _slotHolders;
    private List<IStatement> _namedSlotHolders;

    private List<IStatement> FindStatements(Func<IStatement, bool> predicate)
    {
        var found = new List<IStatement>();
        new StatementVisitor(_statements).Visit(statement =>
        {
            if (predicate(statement))
            {
                found.Add(statement);
            }
        });
        return found;
    }

    private void VisitSlotHolders(Action<IStatement> visit)
    {
        if (_slotHolders != null)
        {
            _slotHolders.ForEach(visit);
        }
        else
        {
            new StatementVisitor(_statements).Visit(visit);
        }
    }

    private void VisitNamedSlotHolders(Action<IStatement> visit)
    {
        if (_namedSlotHolders != null)
        {
            _namedSlotHolders.ForEach(visit);
        }
        else
        {
            new StatementVisitor(_statements).Visit(visit);
        }
    }

    // Another lane of the same instruction that a statement after the next one
    // holds, and so keeps a variable: fxc would compute this lane apart from it
    // (`add r0, v0, v0` with x stored next and yzw later is two adds).
    private bool IsSiblingHeldLater(HlslTreeNode lane, IEnumerable<HlslTreeNode> written, IStatement next)
    {
        return lane.SourceInstruction != 0 && written.Any(sibling => !ReferenceEquals(sibling, lane)
            && sibling.SourceInstruction == lane.SourceInstruction
            && FindHoldingStatements(sibling).Any(holder => !ReferenceEquals(holder, next)));
    }

    /// <summary>
    /// A lane its instruction computed again beside an equal one, which readers
    /// read instead: nothing reads it, though it still reads its inputs (`mad r0,
    /// r0.y, r0.x, r2.x` read whole, only one of its lanes is read).
    /// </summary>
    private bool IsDeadLane(HlslTreeNode node, IEnumerable<HlslTreeNode> siblings)
    {
        if (node.Outputs.Count != 0 || node.SourceInstruction == 0 || FindHoldingStatements(node).Length != 0
            || IsRenderedByAnyStatement(node)
            || !siblings.Any(twin => !ReferenceEquals(twin, node) && twin.Outputs.Count != 0
                && twin.SourceInstruction == node.SourceInstruction && twin.GetType() == node.GetType()
                && NodeGrouper.AreNodesEquivalent(twin, node)))
        {
            return false;
        }
        bool mapped = false;
        new StatementVisitor(_statements).Visit(statement =>
        {
            mapped |= statement.Outputs.Values.Contains(node) || statement.Inputs.Values.Contains(node)
                || statement.HeldNodes.Contains(node);
        });
        return !mapped;
    }

    private IStatement[] FindHoldingStatements(HlslTreeNode node)
    {
        var holders = new List<IStatement>();
        Action<IStatement> visit = statement =>
        {
            if (statement is IndexableTempStoreStatement store
                && (store.Index == node || store.Values.Contains(node)))
            {
                holders.Add(statement);
            }
            else if (statement is BreakStatement or ContinueStatement
                && IsCarriedByJump(statement, node))
            {
                holders.Add(statement);
            }
        };
        if (_storesAndJumps != null)
        {
            _storesAndJumps.ForEach(visit);
        }
        else
        {
            new StatementVisitor(_statements).Visit(visit);
        }
        return [.. holders];
    }

    /// <summary>
    /// Whether some statement holds the node by name. Same slot set as
    /// <see cref="ReplaceInStatementNodes"/>, both derived from HeldSlots.
    /// </summary>
    private bool IsRenderedByAnyStatement(HlslTreeNode node)
    {
        if (_namedHolderCounts != null)
        {
            return _namedHolderCounts.ContainsKey(node);
        }
        bool rendered = false;
        VisitNamedSlotHolders(statement =>
        {
            rendered |= statement.NamedHeldNodes.Contains(node);
        });
        return rendered;
    }

    /// <summary>
    /// Replace for held references, which are not graph edges. Only named slots
    /// can be replaced.
    /// </summary>
    private void ReplaceInStatementNodes(HlslTreeNode node, HlslTreeNode replacement)
    {
        VisitNamedSlotHolders(statement => statement.ReplaceHeldNode(node, replacement));
    }

    /// <summary>
    /// Replace for what statements hand on: an if after a loop must see the
    /// variable the loop carries, which it may leave unchanged.
    /// </summary>
    private void ReplaceInStatementMaps(HlslTreeNode node, HlslTreeNode replacement)
    {
        new StatementVisitor(_statements).Visit(statement =>
        {
            foreach (var map in new[] { statement.Inputs, statement.Outputs })
            {
                foreach (var key in map.Where(e => ReferenceEquals(e.Value, node))
                    .Select(e => e.Key).ToList())
                {
                    SetInMap(map, key, replacement);
                }
            }
        });
    }

    /// <summary>
    /// Whether <paramref name="root"/> reads <paramref name="target"/> along some
    /// path that does not pass through <paramref name="avoid"/>: a read of a value
    /// of its own, not only the one inside it.
    /// </summary>
    private static bool ReadsAvoiding(HlslTreeNode root, HlslTreeNode target, HlslTreeNode avoid)
    {
        var visited = HlslTreeNode.NewNodeSet();
        var stack = new Stack<HlslTreeNode>();
        stack.Push(root);
        while (stack.Count != 0)
        {
            HlslTreeNode node = stack.Pop();
            if (ReferenceEquals(node, avoid) || !visited.Add(node))
            {
                continue;
            }
            if (ReferenceEquals(node, target))
            {
                return true;
            }
            foreach (HlslTreeNode input in HlslTreeNode.TraversableInputs(node))
            {
                stack.Push(input);
            }
        }
        return false;
    }

    /// <summary>
    /// The value and every node reading it, along readers not through <paramref name="avoid"/>:
    /// the nodes <see cref="ReadsAvoiding"/> finds it from, walking up instead of down.
    /// A phi reads its inputs only as a loop-carried update, which walks down stop at.
    /// </summary>
    private static HashSet<HlslTreeNode> ReadersOf(HlslTreeNode value, System.Func<HlslTreeNode, bool> avoid)
    {
        HashSet<HlslTreeNode> readers = HlslTreeNode.NewNodeSet();
        var stack = new Stack<HlslTreeNode>();
        stack.Push(value);
        while (stack.Count != 0)
        {
            HlslTreeNode node = stack.Pop();
            if (avoid(node) || !readers.Add(node))
            {
                continue;
            }
            foreach (HlslTreeNode reader in node.Outputs)
            {
                if (reader is not PhiNode)
                {
                    stack.Push(reader);
                }
            }
        }
        return readers;
    }

    /// <summary>
    /// The roots and every node they read: the nodes <see cref="HlslTreeNode.IsInputOf(IEnumerable{HlslTreeNode})"/>
    /// finds an input of the roots among.
    /// </summary>
    // Whether exactly one path leads from the roots down to the target: inline,
    // it is written out once.
    private static bool IsReachedOnce(IEnumerable<HlslTreeNode> roots, HlslTreeNode target)
    {
        var paths = new Dictionary<HlslTreeNode, int>(ReferenceEqualityComparer.Instance);
        int Count(HlslTreeNode node)
        {
            if (ReferenceEquals(node, target))
            {
                return 1;
            }
            if (paths.TryGetValue(node, out int count))
            {
                return count;
            }
            paths[node] = 0;
            count = 0;
            foreach (HlslTreeNode input in HlslTreeNode.TraversableInputs(node))
            {
                count = Math.Min(2, count + Count(input));
            }
            paths[node] = count;
            return count;
        }
        int total = 0;
        foreach (HlslTreeNode root in roots)
        {
            total = Math.Min(2, total + Count(root));
        }
        return total == 1;
    }

    private static HashSet<HlslTreeNode> Below(IEnumerable<HlslTreeNode> roots)
    {
        HashSet<HlslTreeNode> below = HlslTreeNode.NewNodeSet();
        var stack = new Stack<HlslTreeNode>(roots);
        while (stack.Count != 0)
        {
            HlslTreeNode node = stack.Pop();
            if (!below.Add(node))
            {
                continue;
            }
            foreach (HlslTreeNode input in HlslTreeNode.TraversableInputs(node))
            {
                stack.Push(input);
            }
        }
        return below;
    }

    /// <summary>
    /// <see cref="Below"/> of a map's values, kept exact while entries are only
    /// removed: each node counts the values and the readers in the set holding it,
    /// and leaves with the last.
    /// </summary>
    private sealed class ReadThrough
    {
        private readonly IDictionary<RegisterComponentKey, HlslTreeNode> _map;
        private readonly Dictionary<RegisterComponentKey, HlslTreeNode> _held;
        private readonly Dictionary<HlslTreeNode, int> _holders = new(ReferenceEqualityComparer.Instance);

        public ReadThrough(IDictionary<RegisterComponentKey, HlslTreeNode> map)
        {
            _map = map;
            _held = new Dictionary<RegisterComponentKey, HlslTreeNode>(map);
            foreach (HlslTreeNode value in _held.Values)
            {
                Hold(value);
            }
        }

        public bool Contains(HlslTreeNode node)
        {
            if (_map.Count != _held.Count)
            {
                foreach (RegisterComponentKey key in _held.Keys.Where(key => !_map.ContainsKey(key)).ToList())
                {
                    Release(_held[key]);
                    _held.Remove(key);
                }
            }
            return _holders.ContainsKey(node);
        }

        private void Hold(HlslTreeNode value)
        {
            var stack = new Stack<HlslTreeNode>();
            stack.Push(value);
            while (stack.Count != 0)
            {
                HlslTreeNode node = stack.Pop();
                if (_holders.TryGetValue(node, out int count))
                {
                    _holders[node] = count + 1;
                    continue;
                }
                _holders[node] = 1;
                foreach (HlslTreeNode input in HlslTreeNode.TraversableInputs(node))
                {
                    stack.Push(input);
                }
            }
        }

        private void Release(HlslTreeNode value)
        {
            var stack = new Stack<HlslTreeNode>();
            stack.Push(value);
            while (stack.Count != 0)
            {
                HlslTreeNode node = stack.Pop();
                int count = _holders[node] - 1;
                if (count != 0)
                {
                    _holders[node] = count;
                    continue;
                }
                _holders.Remove(node);
                foreach (HlslTreeNode input in HlslTreeNode.TraversableInputs(node))
                {
                    stack.Push(input);
                }
            }
        }
    }

    /// <summary>
    /// A mask read only as a condition, so it can be a bool. Every reader must only
    /// test for zero (select, if, break): a bool converts to 1, a mask is all ones.
    /// Predicates written out again count as conditions; named held values do not.
    /// </summary>
    private bool HoldsOnlyACondition(HlslTreeNode value, IEnumerable<HlslTreeNode> readers)
    {
        // A mask joined by an if/else (`t = a <= 1` / `t = -1`) and read only as a
        // condition; either branch's value may be the declaring one.
        // A join nothing reads, the register rewritten under an if, reads nothing.
        readers = readers.Where(reader => reader is not PhiNode { Outputs.Count: 0 }).ToList();
        HashSet<HlslTreeNode> seen = HlslTreeNode.NewNodeSet();
        if (readers.Any() && readers.All(reader => reader is PhiNode)
            && IsMask(value, seen, out bool compares)
            && readers.All(reader => IsMaskJoin(reader, seen, ref compares)) && compares)
        {
            return true;
        }
        // A comparison, or comparisons combined with && / ||.
        if (value is not (ComparisonNode or LogicalAndOperation or LogicalOrOperation))
        {
            return false;
        }
        // Or compared with another mask, `ieq r0.w, r0.w, r0.y`: as a bool, since
        // an int holds true as 1, not -1.
        if (!readers.All(reader => (reader is MoveConditionalOperation select
                && ReferenceEquals(select.Condition, value))
            || reader is LogicalAndOperation or LogicalOrOperation
            || (reader is ComparisonNode { Comparison: IfComparison.EQ or IfComparison.NE } masks
                && (ReferenceEquals(masks.Left, value) ? masks.Right : masks.Left)
                    is ComparisonNode or ConstantNode { Value: 0 })))
        {
            return false;
        }
        bool named = false;
        bool tested = false;
        new StatementVisitor(_statements).Visit(statement =>
        {
            named |= statement.NamedHeldNodes.Contains(value);
            tested |= statement.HeldNodes.Contains(value);
        });
        return !named && (tested || readers.Any());
    }

    // A float constant with a fractional part: no integer's bits read as one.
    private static bool IsFraction(HlslTreeNode value)
    {
        while (value is MoveOperation move)
        {
            value = move.Inputs[0];
        }
        return value is ConstantNode { IntegerValue: null } constant
            && float.IsFinite(constant.Value) && constant.Value != MathF.Floor(constant.Value);
    }

    /// <summary>
    /// The type of the output a branch join the readers include, or a join of it,
    /// is written to, where that is one type; null otherwise.
    /// </summary>
    private bool? JoinedOutputType(IEnumerable<HlslTreeNode> readers)
    {
        HashSet<HlslTreeNode> seen = HlslTreeNode.NewNodeSet();
        var pending = new Stack<HlslTreeNode>(readers.OfType<PhiNode>());
        var types = new HashSet<bool>();
        while (pending.Count != 0)
        {
            HlslTreeNode node = pending.Pop();
            if (node is not PhiNode { IsLoopHeader: false } phi || !seen.Add(phi))
            {
                continue;
            }
            if (OutputTypeHolding(phi) is bool type)
            {
                types.Add(type);
            }
            foreach (HlslTreeNode reader in phi.Outputs)
            {
                pending.Push(reader);
            }
        }
        return types.Count == 1 ? types.Single() : null;
    }

    // The one type the values joined with these readers' joins are made as, through
    // copies; null if none says or they disagree.
    private static bool? JoinedMadeType(IEnumerable<HlslTreeNode> readers)
    {
        HashSet<HlslTreeNode> seen = HlslTreeNode.NewNodeSet();
        var pending = new Stack<HlslTreeNode>(readers.OfType<PhiNode>());
        var types = new HashSet<bool>();
        while (pending.Count != 0)
        {
            HlslTreeNode joined = pending.Pop();
            if (!seen.Add(joined))
            {
                continue;
            }
            foreach (HlslTreeNode node in joined.Inputs.Concat(joined.Outputs))
            {
                if (node is PhiNode or MoveOperation)
                {
                    pending.Push(node);
                }
                else if (node is not ConstantNode && ValueTypes.ComputesInIntegers(node) is bool type)
                {
                    types.Add(type);
                }
            }
        }
        return types.Count == 1 ? types.Single() : null;
    }

    // Whether a join the readers include, or a join of it, takes a fraction.
    private static bool JoinsAFraction(IEnumerable<HlslTreeNode> readers)
    {
        HashSet<HlslTreeNode> seen = HlslTreeNode.NewNodeSet();
        var pending = new Stack<HlslTreeNode>(readers.OfType<PhiNode>());
        while (pending.Count != 0)
        {
            HlslTreeNode phi = pending.Pop();
            if (!seen.Add(phi))
            {
                continue;
            }
            foreach (HlslTreeNode node in phi.Inputs.Concat(phi.Outputs))
            {
                if (node is PhiNode)
                {
                    pending.Push(node);
                }
                else if (IsFraction(node))
                {
                    return true;
                }
            }
        }
        return false;
    }

    // A comparison, or a constant all ones or all zeroes.
    private static bool IsMask(HlslTreeNode value, HashSet<HlslTreeNode> seen, out bool compares)
    {
        while (value is MoveOperation move)
        {
            value = move.Inputs[0];
        }
        compares = value is ComparisonNode or LogicalAndOperation or LogicalOrOperation;
        return compares
            || value is ConstantNode { IntegerValue: -1 or 0 }
            || value is ConstantNode { IntegerValue: null, Value: 0 };
    }

    // A join of masks read only by zero tests, select conditions or such joins.
    private static bool IsMaskJoin(HlslTreeNode phi, HashSet<HlslTreeNode> seen, ref bool compares)
    {
        if (phi is not PhiNode)
        {
            return false;
        }
        if (!seen.Add(phi))
        {
            return true;
        }
        foreach (HlslTreeNode input in phi.Inputs)
        {
            if (input is PhiNode)
            {
                if (!IsMaskJoin(input, seen, ref compares))
                {
                    return false;
                }
            }
            else if (IsMask(input, seen, out bool inputCompares))
            {
                compares |= inputCompares;
            }
            else
            {
                return false;
            }
        }
        if (phi.Outputs.Count == 0)
        {
            return false;
        }
        foreach (HlslTreeNode reader in phi.Outputs)
        {
            bool ok = reader switch
            {
                PhiNode => IsMaskJoin(reader, seen, ref compares),
                MoveConditionalOperation select => ReferenceEquals(select.Condition, phi),
                ComparisonNode { Comparison: IfComparison.EQ or IfComparison.NE } test =>
                    ReferenceEquals(test.Left, phi) && test.Right is ConstantNode { Value: 0 },
                _ => false,
            };
            if (!ok)
            {
                return false;
            }
        }
        return true;
    }

    private static bool IsFreeToRead(HlslTreeNode node)
    {
        return node is ConstantNode or RegisterInputNode
            || (node is MoveOperation move && move.Inputs[0] is ConstantNode or RegisterInputNode
                // A negated input is a source modifier, as free as the input:
                // `-texel.x` needs no variable for a discard between it and its reader.
                or NegateOperation { Inputs: [RegisterInputNode] });
    }

    // Per node, the statements whose input or output maps held it, while only
    // removals change the maps; null otherwise.
    private Dictionary<HlslTreeNode, List<IStatement>> _mapHolders;

    private Dictionary<HlslTreeNode, List<IStatement>> StatementsByMapValue()
    {
        var holders = new Dictionary<HlslTreeNode, List<IStatement>>(ReferenceEqualityComparer.Instance);
        new StatementVisitor(_statements).Visit(statement =>
        {
            foreach (HlslTreeNode value in statement.Inputs.Values.Concat(statement.Outputs.Values))
            {
                if (value == null)
                {
                    continue;
                }
                if (!holders.TryGetValue(value, out List<IStatement> list))
                {
                    holders[value] = list = [];
                }
                if (list.Count == 0 || !ReferenceEquals(list[^1], statement))
                {
                    list.Add(statement);
                }
            }
        });
        return holders;
    }

    /// <summary>
    /// Whether another lane of the instruction that computed a value stays in the
    /// statement, not read past the emits as well, and the two lanes share work
    /// beyond reading inputs. fxc computed them as one vector (`div r0.xz`, a
    /// wireframe's two edge heights over one area); moved past an emit, the lane
    /// takes its share of the work with it, and the two blocks compute that
    /// twice. Lanes of an input's bits (`bfi` of a vertex id) share nothing worth
    /// keeping, and go each to its vertex.
    /// </summary>
    private static bool HasKeptSiblingLane(HlslTreeNode value, IEnumerable<HlslTreeNode> kept,
        Func<HlslTreeNode, bool> movesToo)
    {
        if (value.SourceInstruction == 0)
        {
            return false;
        }
        HashSet<HlslTreeNode> own = null;
        foreach (HlslTreeNode sibling in kept)
        {
            if (sibling == null || ReferenceEquals(sibling, value)
                || !HlslTreeNode.IsSameInstruction(sibling, value) || movesToo(sibling))
            {
                continue;
            }
            own ??= ComputedBelow(value);
            if (ComputedBelow(sibling).Overlaps(own))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Whether a value is read here too, by a value that stays in the statement,
    /// and computes on values computed before it. fxc held it in a register
    /// across the emit (a wireframe's edge differences, read by the area before
    /// and by the heights after); moved past the emits, it would be written out
    /// in both blocks. A product of inputs (a particle's `psize * up`) is no
    /// work worth a name, and goes inline in each.
    /// </summary>
    private static bool SharesComputationWithStaying(HlslTreeNode value, HashSet<HlslTreeNode> belowStaying)
    {
        // Only a select: arithmetic written out at each (`p - r * s - u * s`, then
        // `p - r * s + u * s`) reads as the source did, a ternary twice does not.
        return ComputedBelow(value).Any(node => node is MoveConditionalOperation && belowStaying.Contains(node));
    }

    private static bool IsReadByStayingValue(HlslTreeNode value, HashSet<HlslTreeNode> belowStaying)
    {
        return value.Outputs.Any(belowStaying.Contains) && ComputedBelow(value).Count != 0;
    }

    /// <summary>
    /// The operations a value's inputs compute, down to the values free to read.
    /// </summary>
    private static HashSet<HlslTreeNode> ComputedBelow(HlslTreeNode value)
    {
        HashSet<HlslTreeNode> computed = HlslTreeNode.NewNodeSet();
        var stack = new Stack<HlslTreeNode>(HlslTreeNode.TraversableInputs(value));
        while (stack.Count != 0)
        {
            HlslTreeNode node = stack.Pop();
            if (IsFreeToRead(node) || node is ConstantNode || !computed.Add(node))
            {
                continue;
            }
            foreach (HlslTreeNode input in HlslTreeNode.TraversableInputs(node))
            {
                stack.Push(input);
            }
        }
        computed.RemoveWhere(node => node is not Operation);
        return computed;
    }

    /// <summary>
    /// The statement after statement i and the emits that directly follow it, when
    /// there is at least one emit; otherwise null.
    /// </summary>
    private static IStatement NextPastEmits(IList<IStatement> statements, int i)
    {
        int next = i + 1;
        while (next < statements.Count && statements[next] is AppendStatement or RestartStripStatement)
        {
            next++;
        }
        return next > i + 1 && next < statements.Count ? statements[next] : null;
    }

    private void RemoveAnyAssignment(HlslTreeNode node)
    {
        if (_mapHolders != null)
        {
            if (_mapHolders.TryGetValue(node, out List<IStatement> holders))
            {
                holders.ForEach(statement => RemoveFromMaps(statement, node));
            }
            return;
        }
        new StatementVisitor(_statements).Visit(statement => RemoveFromMaps(statement, node));
    }

    private static void RemoveFromMaps(IStatement statement, HlslTreeNode node)
    {
        if (statement.Inputs.Values.Contains(node))
        {
            foreach (var item in statement.Inputs.Where(o => o.Value == node).ToList())
            {
                statement.Inputs.Remove(item.Key);
            }
        }

        if (statement.Outputs.Values.Contains(node))
        {
            foreach (var item in statement.Outputs.Where(o => o.Value == node).ToList())
            {
                statement.Outputs.Remove(item.Key);
            }
        }
    }

    /// <summary>
    /// Whether an input of the phi, or of a nested join, is the variable or its assignment.
    /// </summary>
    private static bool Merges(PhiNode phi, TempVariableNode variable)
    {
        return Merges(phi, variable, HlslTreeNode.NewNodeSet());
    }

    private static bool Merges(PhiNode phi, TempVariableNode variable, HashSet<HlslTreeNode> seen)
    {
        if (!seen.Add(phi))
        {
            return false;
        }
        foreach (HlslTreeNode input in phi.Inputs)
        {
            if (ReferenceEquals(input, variable)
                || (input is TempAssignmentNode assignment && ReferenceEquals(assignment.TempVariable, variable))
                || (input is PhiNode inner && Merges(inner, variable, seen)))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Whether the phi, or a join it feeds, merges the variable: a nested if whose
    /// branches both overwrite the register joins the variable at the outer if.
    /// </summary>
    private static bool JoinsWith(PhiNode phi, TempVariableNode variable)
    {
        return JoinsWith(phi, variable, HlslTreeNode.NewNodeSet());
    }

    private static bool JoinsWith(PhiNode phi, TempVariableNode variable, HashSet<HlslTreeNode> seen)
    {
        return seen.Add(phi)
            && (Merges(phi, variable) || phi.Outputs.OfType<PhiNode>().Any(outer => JoinsWith(outer, variable, seen)));
    }

    // The one variable the joins a value feeds merge it with, if only one.
    private static TempVariableNode JoinedVariable(List<HlslTreeNode> usages)
    {
        var variables = new HashSet<TempVariableNode>(ReferenceEqualityComparer.Instance);
        HashSet<HlslTreeNode> seen = HlslTreeNode.NewNodeSet();
        var pending = new Stack<PhiNode>(usages.OfType<PhiNode>());
        while (pending.Count != 0)
        {
            PhiNode phi = pending.Pop();
            if (phi.IsLoopHeader || !seen.Add(phi))
            {
                continue;
            }
            foreach (HlslTreeNode input in phi.Inputs)
            {
                if (input is TempVariableNode variable)
                {
                    variables.Add(variable);
                }
                else if (input is TempAssignmentNode assignment)
                {
                    variables.Add(assignment.TempVariable);
                }
                else if (input is PhiNode inner)
                {
                    pending.Push(inner);
                }
            }
            foreach (PhiNode outer in phi.Outputs.OfType<PhiNode>())
            {
                pending.Push(outer);
            }
        }
        return variables.Count == 1 ? variables.First() : null;
    }

    /// <summary>
    /// Whether a value reads the variable through arithmetic only: not through
    /// another variable, and not through a load (a sample's coordinate does not make
    /// the result a continuation of it).
    /// </summary>
    private static bool Reads(HlslTreeNode value, TempVariableNode variable)
    {
        HashSet<HlslTreeNode> seen = HlslTreeNode.NewNodeSet();
        var pending = new Stack<HlslTreeNode>();
        pending.Push(value);
        while (pending.Count != 0)
        {
            HlslTreeNode node = pending.Pop();
            if (!seen.Add(node))
            {
                continue;
            }
            if (ReferenceEquals(node, variable))
            {
                return true;
            }
            if (node is TempVariableNode || node is PhiNode
                || (node is not Operation && node is not GroupNode && node is not ComparisonNode))
            {
                continue;
            }
            foreach (HlslTreeNode input in node.Inputs)
            {
                pending.Push(input);
            }
        }
        return false;
    }

    private void ReplaceAnyAssignment(RegisterComponentKey componentKey, HlslTreeNode node, HlslTreeNode replacement)
    {
        if (_mapsByValue != null)
        {
            if (_mapsByValue.TryGetValue(node, out var maps))
            {
                foreach (var map in maps.ToList())
                {
                    if (map.TryGetValue(componentKey, out var held) && held == node)
                    {
                        SetInMap(map, componentKey, replacement);
                    }
                }
            }
            return;
        }
        new StatementVisitor(_statements).Visit(s =>
        {
            if (s.Inputs.TryGetValue(componentKey, out var input) && input == node)
            {
                SetInMap(s.Inputs, componentKey, replacement);
            }
            if (s.Outputs.TryGetValue(componentKey, out var output) && output == node)
            {
                SetInMap(s.Outputs, componentKey, replacement);
            }
        });
    }

    // Per node, every input or output map it was ever put in, while the maps are
    // only written through SetInMap; null otherwise. By map, not statement, in
    // case statements share one.
    private Dictionary<HlslTreeNode, List<IDictionary<RegisterComponentKey, HlslTreeNode>>> _mapsByValue;

    private void IndexMapsByValue()
    {
        _mapsByValue = new(ReferenceEqualityComparer.Instance);
        new StatementVisitor(_statements).Visit(statement =>
        {
            foreach (var map in new[] { statement.Inputs, statement.Outputs })
            {
                foreach (HlslTreeNode value in map.Values)
                {
                    RecordInMap(map, value);
                }
            }
        });
    }

    /// <summary>
    /// Every write of a value into a statement's input or output map, so that
    /// <see cref="_mapsByValue"/> sees it.
    /// </summary>
    private void SetInMap(IDictionary<RegisterComponentKey, HlslTreeNode> map,
        RegisterComponentKey key, HlslTreeNode value)
    {
        map[key] = value;
        RecordInMap(map, value);
    }

    private void RecordInMap(IDictionary<RegisterComponentKey, HlslTreeNode> map, HlslTreeNode value)
    {
        if (_mapsByValue == null || value == null)
        {
            return;
        }
        if (!_mapsByValue.TryGetValue(value, out var maps))
        {
            _mapsByValue[value] = maps = [];
        }
        if (!maps.Any(held => ReferenceEquals(held, map)))
        {
            maps.Add(map);
        }
    }
}
