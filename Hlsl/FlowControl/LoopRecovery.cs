using HlslDecompiler.DirectXShaderModel;
using System.Collections.Generic;
using System.Linq;

namespace HlslDecompiler.Hlsl.FlowControl;

/// <summary>
/// Turns <c>t = init; while (true) { if (t &gt;= limit) break; ...; t += step; }</c>
/// back into a <c>for</c> loop. Only unbounded loops: a <c>rep</c> has its own count.
/// </summary>
public static class LoopRecovery
{
    public static void Recover(IList<IStatement> statements)
    {
        for (int i = 0; i < statements.Count; i++)
        {
            switch (statements[i])
            {
                case LoopStatement loop:
                    Recover(loop.Body);
                    TryRecoverForLoop(statements, i, loop);
                    TryRecoverRepeatCounter(statements, i, loop);
                    TryRecoverCounterTwin(statements, i, loop);
                    break;
                case IfStatement ifStatement:
                    Recover(ifStatement.TrueBody);
                    if (ifStatement.FalseBody != null)
                    {
                        Recover(ifStatement.FalseBody);
                    }
                    break;
                case SwitchStatement switchStatement:
                    foreach (SwitchCase switchCase in switchStatement.Cases)
                    {
                        Recover(switchCase.Body);
                    }
                    break;
            }
        }
    }

    private static void TryRecoverForLoop(IList<IStatement> statements, int index, LoopStatement loop)
    {
        if (loop.RepeatCount != null || loop.Body.Count < 2 || index < 1)
        {
            return;
        }

        // Assignments before the guard compute its comparison.
        int guardIndex = 0;
        while (guardIndex < loop.Body.Count && loop.Body[guardIndex] is AssignmentStatement)
        {
            guardIndex++;
        }
        if (guardIndex >= loop.Body.Count
            || TryGetBreakCondition(loop.Body[guardIndex]) is not ComparisonNode breakCondition)
        {
            return;
        }
        // A break on a mask the statement before computes, `t = i < 7 && i < n` then
        // `breakc_z t`: the mask's value is the condition, and its statement goes.
        AssignmentStatement maskStatement = null;
        RegisterComponentKey maskKey = default;
        HlslTreeNode logicalContinue = null;
        if (breakCondition is { Left: TempVariableNode mask, Right: ConstantNode { Value: 0 },
                Comparison: IfComparison.EQ or IfComparison.NE }
            && guardIndex >= 1
            && loop.Body[guardIndex - 1] is AssignmentStatement maskAssignmentStatement
            && maskAssignmentStatement.Outputs.SingleOrDefault(o => o.Value is TempAssignmentNode { IsReassignment: false } a
                && ReferenceEquals(a.TempVariable, mask)) is { Value: TempAssignmentNode maskAssignment } maskOutput
            && maskAssignment.Value is LogicalAndOperation or LogicalOrOperation or BitwiseAndOperation or BitwiseOrOperation
            && !IsReadBesides(loop.Body, mask, maskAssignmentStatement, loop.Body[guardIndex])
            && !IsUsedAfter(statements, index, mask))
        {
            breakCondition = new ComparisonNode(maskAssignment.Value, breakCondition.Right, breakCondition.Comparison,
                breakCondition.IsInteger, breakCondition.IsUnsigned);
            maskStatement = maskAssignmentStatement;
            maskKey = maskOutput.Key;
            // Breaking once the mask is clear, the loop runs while it holds: `i < 7 && i < n`.
            if (breakCondition.Comparison == IfComparison.EQ && maskAssignment.Value is LogicalAndOperation or LogicalOrOperation)
            {
                logicalContinue = maskAssignment.Value;
            }
        }

        // Before anything moves: not every comparison inverts.
        ComparisonNode continueCondition = breakCondition.Inverted();
        if (continueCondition == null)
        {
            return;
        }

        if (loop.Body[loop.Body.Count - 1] is not AssignmentStatement lastStatement)
        {
            return;
        }

        // `v = v op const` (add, shift or multiply) on a variable the break tests,
        // perhaps moved into place (`iadd r0.y, r0.y, 1` then `mov r0.xy, r0.zy`).
        var increment = lastStatement.Outputs
            .Where(o => o.Value is TempAssignmentNode assignment
                && Unmoved(assignment.Value) is AddOperation or ShiftRightOperation or ShiftLeftOperation or MultiplyOperation
                && Unmoved(assignment.Value).Inputs.Any(a => ReferenceEquals(a, assignment.TempVariable))
                && Unmoved(assignment.Value).Inputs.Any(a => a is ConstantNode))
            .Select(o => (Key: o.Key, Assignment: (TempAssignmentNode)o.Value))
            .FirstOrDefault(o => IsTestedBy(o.Assignment.TempVariable, breakCondition));
        // fxc may compute the step early (`w = v + 1`, fused into another iadd) and
        // end the body on `v = w`; that is still a for loop.
        AssignmentStatement stepStatement = null;
        RegisterComponentKey stepKey = default;
        if (increment.Assignment == null)
        {
            foreach (var copy in lastStatement.Outputs)
            {
                if (copy.Value is not TempAssignmentNode copied
                    || CopiedVariable(copied.Value) is not TempVariableNode stepVariable
                    || !IsTestedBy(copied.TempVariable, breakCondition))
                {
                    continue;
                }
                foreach (IStatement statement in loop.Body)
                {
                    // The step can be in the copy's own statement (one iadd writes both).
                    if (statement is not AssignmentStatement step)
                    {
                        continue;
                    }
                    var stepped = step.Outputs.FirstOrDefault(o =>
                        !ReferenceEquals(o.Value, copied)
                        && o.Value is TempAssignmentNode assignment
                        && ReferenceEquals(assignment.TempVariable, stepVariable)
                        && assignment.Value is AddOperation or ShiftRightOperation
                            or ShiftLeftOperation or MultiplyOperation
                        && assignment.Value.Inputs.Any(a => a is ConstantNode)
                        && assignment.Value.Inputs.Any(a =>
                            ReferenceEquals(a, copied.TempVariable) || ReferenceEquals(a, stepVariable)));
                    if (stepped.Value == null
                        || IsReadElsewhere(loop.Body, stepVariable, copied))
                    {
                        continue;
                    }
                    // The counter takes the step expression; the temp register goes.
                    increment = (copy.Key, new TempAssignmentNode(
                        copied.TempVariable, ((TempAssignmentNode)stepped.Value).Value)
                    {
                        IsReassignment = true,
                    });
                    stepStatement = step;
                    stepKey = stepped.Key;
                    break;
                }
                if (stepStatement != null)
                {
                    break;
                }
            }
        }
        if (increment.Assignment == null
            || (stepStatement == null && IsSteppedValueRead(loop.Body, guardIndex, increment.Assignment)))
        {
            return;
        }

        // A for loop's `continue` runs the increment; the bytecode's skips it, so
        // each continue must take the same step itself just before: `t0++; continue;`.
        List<(AssignmentStatement Statement, RegisterComponentKey Key)> continueSteps = [];
        if (ContainsContinue(loop.Body)
            && (stepStatement != null
                || !FindContinueSteps(loop.Body, increment.Key, increment.Assignment, continueSteps)))
        {
            return;
        }

        TempVariableNode inductionVariable = increment.Assignment.TempVariable;

        // Initialized right before the loop and unread after it: the for header
        // narrows its scope.
        if (statements[index - 1] is not AssignmentStatement initializerStatement
            || !initializerStatement.Outputs.TryGetValue(increment.Key, out var initialValue)
            || initialValue is not TempAssignmentNode initializer
            || !ReferenceEquals(initializer.TempVariable, inductionVariable)
            || initializer.IsReassignment)
        {
            return;
        }
        if (IsUsedAfter(statements, index, inductionVariable))
        {
            return;
        }

        loop.Initializer = initializer;
        loop.ContinueCondition = logicalContinue ?? continueCondition;
        loop.Increment = increment.Assignment;

        initializerStatement.Outputs.Remove(increment.Key);
        lastStatement.Outputs.Remove(increment.Key);
        stepStatement?.Outputs.Remove(stepKey);
        foreach ((AssignmentStatement continueStep, RegisterComponentKey key) in continueSteps)
        {
            continueStep.Outputs.Remove(key);
            // The other lanes of a vector step (`t0 = t0 + int2(0, 1)`) keep their value.
            foreach (var lane in continueStep.Outputs.ToList())
            {
                if (lane.Value is TempAssignmentNode { IsReassignment: true } kept
                    && ReferenceEquals(Unmoved(kept.Value), kept.TempVariable)
                    && kept.Outputs.Count == 0)
                {
                    continueStep.Outputs.Remove(lane.Key);
                }
            }
        }
        loop.Body.RemoveAt(guardIndex);
        if (maskStatement != null)
        {
            maskStatement.Outputs.Remove(maskKey);
            if (maskStatement.Outputs.Count == 0)
            {
                loop.Body.Remove(maskStatement);
            }
        }
    }

    // Whether a statement but the two given reads the variable.
    private static bool IsReadBesides(IList<IStatement> body, TempVariableNode variable, IStatement first, IStatement second)
    {
        bool read = false;
        new StatementVisitor(body).Visit(statement =>
        {
            if (ReferenceEquals(statement, first) || ReferenceEquals(statement, second))
            {
                return;
            }
            foreach (HlslTreeNode value in statement.Outputs.Values.Concat(statement.Inputs.Values)
                .Concat(statement.HeldNodes))
            {
                if (ReferenceEquals(value, variable) || variable.IsInputOf(value))
                {
                    read = true;
                }
            }
        });
        return read;
    }

    /// <summary>
    /// The loop's own continues (not an inner loop's), each unconditional and right
    /// after an assignment taking the increment's step, which nothing else there reads.
    /// </summary>
    private static bool FindContinueSteps(IList<IStatement> body, RegisterComponentKey key,
        TempAssignmentNode increment, List<(AssignmentStatement, RegisterComponentKey)> steps)
    {
        for (int i = 0; i < body.Count; i++)
        {
            switch (body[i])
            {
                case ContinueStatement continueStatement:
                    if (continueStatement.Comparison != null
                        || i == 0
                        || body[i - 1] is not AssignmentStatement before
                        || !before.Outputs.TryGetValue(key, out HlslTreeNode value)
                        || value is not TempAssignmentNode step
                        || !IsSameStep(step, increment)
                        || before.Outputs.Values.Any(other => !ReferenceEquals(other, step) && step.IsInputOf(other)))
                    {
                        return false;
                    }
                    steps.Add((before, key));
                    break;
                case IfStatement ifStatement:
                    if (!FindContinueSteps(ifStatement.TrueBody, key, increment, steps)
                        || (ifStatement.FalseBody != null
                            && !FindContinueSteps(ifStatement.FalseBody, key, increment, steps)))
                    {
                        return false;
                    }
                    break;
                case SwitchStatement switchStatement:
                    if (switchStatement.Cases.Any(c => !FindContinueSteps(c.Body, key, increment, steps)))
                    {
                        return false;
                    }
                    break;
            }
        }
        return true;
    }

    private static HlslTreeNode Unmoved(HlslTreeNode value)
    {
        while (value is MoveOperation move)
        {
            value = move.Value;
        }
        return value;
    }

    // The same operation on the variable by the same constants, operand for operand.
    // fxc may step into another register and move it back: `iadd r2.x, r0.x, 1`,
    // `mov r0.x, r2.x`.
    private static bool IsSameStep(TempAssignmentNode step, TempAssignmentNode increment)
    {
        HlslTreeNode stepValue = Unmoved(step.Value);
        HlslTreeNode incrementValue = Unmoved(increment.Value);
        if (!ReferenceEquals(step.TempVariable, increment.TempVariable)
            || stepValue.GetType() != incrementValue.GetType()
            || stepValue.Inputs.Count != incrementValue.Inputs.Count)
        {
            return false;
        }
        for (int i = 0; i < stepValue.Inputs.Count; i++)
        {
            HlslTreeNode a = stepValue.Inputs[i];
            HlslTreeNode b = incrementValue.Inputs[i];
            bool same = ReferenceEquals(a, step.TempVariable) && ReferenceEquals(b, increment.TempVariable)
                || a is ConstantNode ca && b is ConstantNode cb && ca.Value == cb.Value;
            if (!same)
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// A <c>rep</c> stepping a variable by one each time round counts with it:
    /// <c>for (float t0 = 0; t0 &lt; 16; t0 = t0 + 1)</c>, not a second counter
    /// beside the loop's own (`steps[t0]` read in a loop over `i`). ps_3_0 has no
    /// loop register to index with, so fxc counts in a temp. Not the 255 of a
    /// while loop, whose break is its condition.
    /// </summary>
    private static void TryRecoverRepeatCounter(IList<IStatement> statements, int index, LoopStatement loop)
    {
        if (loop.IsCountedLoop || loop.HasLoopCounter || loop.RepeatCount is not uint count
            || count == WhileRepeatCount || loop.Body.Count == 0 || index < 1
            || ContainsContinue(loop.Body)
            || loop.Body[^1] is not AssignmentStatement lastStatement
            || statements[index - 1] is not AssignmentStatement initializerStatement)
        {
            return;
        }
        foreach (var output in lastStatement.Outputs)
        {
            if (output.Value is not TempAssignmentNode { Value: AddOperation step } increment
                || !step.Inputs.Any(input => ReferenceEquals(input, increment.TempVariable))
                || !step.Inputs.Any(input => input is ConstantNode { Value: 1 })
                || !initializerStatement.Outputs.TryGetValue(output.Key, out HlslTreeNode initialValue)
                || initialValue is not TempAssignmentNode { IsReassignment: false } initializer
                || (initializer.Value is MoveOperation move ? move.Value : initializer.Value) is not ConstantNode start
                || !ReferenceEquals(initializer.TempVariable, increment.TempVariable)
                || IsWrittenElsewhere(loop.Body, increment)
                || IsSteppedValueRead(loop.Body, -1, increment)
                || IsUsedAfter(statements, index, increment.TempVariable))
            {
                continue;
            }
            // Declared int, as the source had it, where an int reads the same:
            // not divided by or taken a modulus of.
            if (start.Value == (int)start.Value
                && !increment.TempVariable.Outputs.Any(reader => reader
                    is DivisionOperation or ReciprocalOperation or FloatingModuloOperation or ModuloOperation))
            {
                increment.TempVariable.IsCounter = true;
            }
            loop.Initializer = initializer;
            loop.ContinueCondition = new ComparisonNode(
                increment.TempVariable, new ConstantNode(start.Value + count), IfComparison.LT);
            loop.Increment = increment;
            initializerStatement.Outputs.Remove(output.Key);
            lastStatement.Outputs.Remove(output.Key);
            return;
        }
    }

    // The count fxc gives the rep it makes of a while loop.
    private const uint WhileRepeatCount = 255;

    /// <summary>
    /// A float stepped beside a rep's or loop's counter, from 0 by 1 at the end of
    /// the body, is the counter converted: fxc keeps `(i + 0.5) / 4` as a float of
    /// its own, there being no reading aL or a rep's count as a number. Read as
    /// `(float)i`, it is one variable fewer and costs fxc the same.
    /// </summary>
    private static void TryRecoverCounterTwin(IList<IStatement> statements, int index, LoopStatement loop)
    {
        if (loop.IsCountedLoop || !loop.CountsFromZeroByOne
            || !(loop.RepeatCount is uint count && count != WhileRepeatCount || loop.RepeatCountNode != null)
            || loop.Body.Count == 0 || index < 1
            || ContainsContinue(loop.Body)
            || loop.Body[^1] is not AssignmentStatement lastStatement
            || statements[index - 1] is not AssignmentStatement initializerStatement)
        {
            return;
        }
        foreach (var output in lastStatement.Outputs)
        {
            if (output.Value is not TempAssignmentNode { Value: AddOperation step } increment
                || !step.Inputs.Any(input => ReferenceEquals(input, increment.TempVariable))
                || !step.Inputs.Any(input => input is ConstantNode { Value: 1 })
                || increment.TempVariable.IsInteger || increment.TempVariable.IsCounter
                || !initializerStatement.Outputs.TryGetValue(output.Key, out HlslTreeNode initialValue)
                || initialValue is not TempAssignmentNode { IsReassignment: false } initializer
                || (initializer.Value is MoveOperation move ? move.Value : initializer.Value) is not ConstantNode { Value: 0 }
                || !ReferenceEquals(initializer.TempVariable, increment.TempVariable)
                || IsWrittenElsewhere(loop.Body, increment)
                || IsSteppedValueRead(loop.Body, -1, increment)
                || IsUsedAfter(statements, index, increment.TempVariable)
                || IsReadInInnerLoop(loop.Body, increment.TempVariable))
            {
                continue;
            }
            TempVariableNode twin = increment.TempVariable;
            // Not the header's phis: nothing after the loop reads the register.
            HlslTreeNode[] readers = [.. twin.Outputs.Where(reader => !ReferenceEquals(reader, step)
                && !ReferenceEquals(reader, increment) && !ReferenceEquals(reader, initializer)
                && reader is not PhiNode)];
            if (readers.Length == 0 || readers.Any(reader => reader is TempAssignmentNode))
            {
                continue;
            }
            foreach (HlslTreeNode reader in readers)
            {
                for (int i = 0; i < reader.Inputs.Count; i++)
                {
                    if (ReferenceEquals(reader.Inputs[i], twin))
                    {
                        var counter = new ConvertOperation(new LoopCounterNode(), "float") { SourceUnsigned = false };
                        reader.Inputs[i] = counter;
                        counter.Outputs.Add(reader);
                        twin.Outputs.Remove(reader);
                    }
                }
            }
            loop.ReadsCounter = true;
            initializerStatement.Outputs.Remove(output.Key);
            lastStatement.Outputs.Remove(output.Key);
            return;
        }
    }

    // Whether a loop inside the body reads the variable: its counter there is the
    // inner loop's.
    private static bool IsReadInInnerLoop(IList<IStatement> body, TempVariableNode variable)
    {
        bool read = false;
        new StatementVisitor(body).Visit(statement =>
        {
            if (statement is LoopStatement inner)
            {
                read |= IsUsedAfter([inner], -1, variable);
            }
        });
        return read;
    }

    // Whether the body assigns the variable other than by the step.
    private static bool IsWrittenElsewhere(IList<IStatement> body, TempAssignmentNode step)
    {
        bool written = false;
        new StatementVisitor(body).Visit(statement =>
        {
            foreach (HlslTreeNode value in statement.Outputs.Values.Concat(statement.HeldNodes))
            {
                if (value is TempAssignmentNode other && !ReferenceEquals(other, step)
                    && ReferenceEquals(other.TempVariable, step.TempVariable))
                {
                    written = true;
                }
            }
        });
        return written;
    }

    /// <summary>
    /// The exit condition of a <c>breakc</c> or an <c>if</c> around a <c>break</c>.
    /// </summary>
    private static HlslTreeNode TryGetBreakCondition(IStatement statement)
    {
        if (statement is BreakStatement conditionalBreak)
        {
            return conditionalBreak.Comparison;
        }

        if (statement is IfStatement ifStatement
            && ifStatement.FalseBody == null
            && ifStatement.TrueBody.Count == 1
            && ifStatement.TrueBody[0] is BreakStatement { Comparison: null }
            && ifStatement.Comparison.Length == 1)
        {
            return ifStatement.Comparison[0];
        }

        return null;
    }

    private static bool IsTestedBy(TempVariableNode variable, ComparisonNode comparison)
    {
        return variable != null
            && (ReferenceEquals(comparison.Left, variable) || ReferenceEquals(comparison.Right, variable)
                // A mask of tests, `i < 7 && i < n`, tests it in any of them.
                || comparison.Left is LogicalAndOperation or LogicalOrOperation or BitwiseAndOperation or BitwiseOrOperation
                    && variable.IsInputOf(comparison.Left));
    }

    private static bool ContainsContinue(IList<IStatement> statements)
    {
        bool found = false;
        new StatementVisitor(statements).Visit(statement =>
        {
            if (statement is ContinueStatement)
            {
                found = true;
            }
        });
        return found;
    }



    private static TempVariableNode CopiedVariable(HlslTreeNode value)
    {
        return value switch
        {
            TempVariableNode variable => variable,
            MoveOperation move => move.Inputs[0] as TempVariableNode,
            _ => null,
        };
    }

    /// <summary>
    /// Whether anything but the copy reads the step's register, which must then stay.
    /// What a statement holds counts: an atomic's operands are in no register map.
    /// </summary>
    private static bool IsReadElsewhere(
        IList<IStatement> body, TempVariableNode variable, TempAssignmentNode copy)
    {
        bool read = false;
        new StatementVisitor(body).Visit(statement =>
        {
            foreach (HlslTreeNode value in statement.Outputs.Values.Concat(statement.Inputs.Values)
                .Concat(statement.HeldNodes))
            {
                if (ReferenceEquals(value, copy))
                {
                    continue;
                }
                if (ReferenceEquals(value, variable) || variable.IsInputOf(value))
                {
                    read = true;
                }
            }
        });
        return read;
    }

    /// <summary>
    /// Whether the body reads the stepped value itself (`v >> 1`), not only the
    /// variable before the step: fxc can step first (`idx >>= 1; load(idx)`), and
    /// the for header's increment runs after the body. A read through the variable
    /// was recorded as the step's new value reader when it was rewired.
    /// </summary>
    private static bool IsSteppedValueRead(IList<IStatement> body, int guardIndex, TempAssignmentNode step)
    {
        if (step.NewValueReaders.Count == 0)
        {
            return false;
        }
        // The guard and what computes it read the step of the iteration before.
        List<HlslTreeNode> written = [];
        new StatementVisitor([.. body.Skip(guardIndex + 1)]).Visit(statement =>
        {
            foreach (var output in statement.Outputs)
            {
                // Carried on unchanged is not a read.
                if (output.Value == null || ReferenceEquals(output.Value, step)
                    || (statement.Inputs.TryGetValue(output.Key, out HlslTreeNode input)
                        && ReferenceEquals(input, output.Value)))
                {
                    continue;
                }
                written.Add(output.Value);
            }
            written.AddRange(statement.HeldNodes.Where(node => node != null));
        });
        return step.NewValueReaders.Any(reader => reader.IsInputOf(written));
    }

    private static bool IsUsedAfter(IList<IStatement> statements, int loopIndex, TempVariableNode variable)
    {
        var following = statements.Skip(loopIndex + 1).ToList();
        if (following.Count == 0)
        {
            return false;
        }

        bool used = false;
        new StatementVisitor(following).Visit(statement =>
        {
            foreach (HlslTreeNode value in statement.Outputs.Values.Concat(statement.Inputs.Values)
                .Concat(statement.HeldNodes))
            {
                if (ReferenceEquals(value, variable) || variable.IsInputOf(value))
                {
                    used = true;
                }
            }
        });
        return used;
    }
}
