using HlslDecompiler.DirectXShaderModel;
using HlslDecompiler.Hlsl.FlowControl;
using HlslDecompiler.Hlsl.TemplateMatch;
using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text.RegularExpressions;

namespace HlslDecompiler.Hlsl;

public partial class HlslAstWriter : HlslWriter
{
    private NodeCompiler _compiler;
    private NodeGrouper _grouper;
    private ISet<HlslTreeNode> _doubleValues = new HashSet<HlslTreeNode>();
    private TemplateMatcher _templateMatcher;
    private int _loopDepth;
    // The function's own statements, outside any branch or loop: a name hoisted
    // in one is in scope for every later statement.
    private HashSet<IStatement> _topLevelStatements = [];
    // Ifs the statement being written is in.
    private int _branchDepth;
    private readonly HashSet<HlslTreeNode> _declaredVariables = HlslTreeNode.NewNodeSet();

    // Declaration numbers taken so far, whatever nodes stand under them.
    private readonly HashSet<int> _declaredIndices = [];
    // Variables each Consume call was named into, keyed by its slot.
    private readonly Dictionary<HlslTreeNode, TempVariableNode[]> _consumeVariables =
        new(ReferenceEqualityComparer.Instance);
    // Variables each split double was named into, so both words share one call.
    private readonly Dictionary<HlslTreeNode, TempVariableNode[]> _doubleBitsVariables =
        new(ReferenceEqualityComparer.Instance);

    // Set while writing a linkage body: a return hands back this register.
    private RegisterKey _linkageReturnRegister;
    private int _linkageReturnComponents;

    // Statements of the function being written (main or one linkage method).
    private IList<IStatement> _functionStatements;
    private VariableLiveness _liveness;

    public HlslAstWriter(ShaderModel shader)
        : base(shader)
    {
    }

    // Statements fxc unrolled from a loop over literals are the loop again.
    // A structured element's matrix multiplied twice is named once. A loop's
    // value copied on both ways out is the carried variable assigned, and a sum
    // looped into a copy of a variable is looped into the variable. A loop counted
    // in a temp register is counted by i, j or k, and an else holding only an if
    // chain is `else if`, and a vector of one matrix row's elements is the row.
    protected override string Finish(string text) =>
        MatrixRowSwizzles.Swizzle(ElseIfChaining.Chain(CounterNaming.Name(AccumulatorFolding.Fold(BreakCopyFolding.Fold(
            StructuredMatrixNaming.Name(WithoutUnreadTables(StatementRerolling.Reroll(WithLiteralTables(text)))))))));

    protected override bool LoopsOverInstances => true;

    // Literal tables of rerolled loops, by the signature of the function reading them.
    private readonly List<(string Signature, LiteralTable Table)> _literalTables = [];

    // Tables made while writing the current function, before its signature is known.
    private readonly List<(LiteralTable Table, HlslTreeNode Anchor)> _pendingLiteralTables = [];

    /// <summary>
    /// Each rerolled loop's table of literals declared before the function reading
    /// it, named apart from every name declared there.
    /// </summary>
    private string WithLiteralTables(string text)
    {
        foreach (var function in _literalTables.GroupBy(entry => entry.Signature))
        {
            int at = text.IndexOf(function.Key + "\r\n{\r\n", StringComparison.Ordinal);
            if (at < 0)
            {
                continue;
            }
            // Above the function's attributes, `[numthreads(...)]`.
            while (at > 2 && text.LastIndexOf("\r\n", at - 3, StringComparison.Ordinal) is int line
                && line >= 0 && text[(line + 2)..].StartsWith('['))
            {
                at = line + 2;
            }
            int end = text.IndexOf("\r\n}\r\n", at, StringComparison.Ordinal);
            string before = text[..at];
            string body = text[at..(end < 0 ? text.Length : end)];
            var declarations = new System.Text.StringBuilder();
            foreach ((_, LiteralTable table) in function)
            {
                string name = table.Name;
                for (int n = 1; System.Text.RegularExpressions.Regex.IsMatch(before + declarations, $@"\b{name}\b"); n++)
                {
                    name = $"{table.Name}{n}";
                }
                if (name != table.Name)
                {
                    body = System.Text.RegularExpressions.Regex.Replace(body, $@"(?<![\w.]){table.Name}\[", name + "[");
                    table.Name = name;
                }
                declarations.Append(table.Declaration);
            }
            text = before + declarations + body + (end < 0 ? "" : text[end..]);
        }
        return text;
    }

    /// <summary>
    /// A literal table nothing reads any more: the identity rows of `v[i]`, which
    /// the writer may take only while writing the body, after the declarations.
    /// </summary>
    private static string WithoutUnreadTables(string text)
    {
        var table = new System.Text.RegularExpressions.Regex(
            @"^static const (?:float|int|uint|half|double)[1-4]? (\w+)\[\d+\] =\r\n\{\r\n(?:\t[^\r\n]*\r\n)*\};\r\n(?:\r\n)?",
            System.Text.RegularExpressions.RegexOptions.Multiline);
        foreach (System.Text.RegularExpressions.Match match in table.Matches(text).Reverse())
        {
            string rest = text[..match.Index] + text[(match.Index + match.Length)..];
            if (!System.Text.RegularExpressions.Regex.IsMatch(rest, $@"\b{match.Groups[1].Value}\b"))
            {
                text = rest;
            }
        }
        return text;
    }

    protected override void WriteMethodBody()
    {
        // Selects on one condition read back as the if/else fxc flattened (see
        // SelectRunWriter); shader model 3 is not measured.
        if (_shader.MajorVersion < 4)
        {
            WriteFunctionBody();
            return;
        }
        System.IO.TextWriter outer = internalWriter;
        var selects = new SelectRunWriter(outer);
        internalWriter = selects;
        try
        {
            WriteFunctionBody();
        }
        finally
        {
            selects.Flush();
            internalWriter = outer;
        }
    }

    private void WriteFunctionBody()
    {
        // A hull shader writes two functions through one writer; names are per function.
        _declaredVariables.Clear();
        _declaredIndices.Clear();
        _everDeclaredVariables.Clear();
        _consumeVariables.Clear();
        _doubleBitsVariables.Clear();
        _loopDepth = 0;

        if (HasOutputStruct && !_registers.NamesOutputsAsParameters)
        {
            // One vertex variable per stream: each stream has its own struct.
            foreach (int? stream in _registers.HasSeveralStreams
                ? _registers.Streams.Select(s => (int?)s)
                : [null])
            {
                WriteLine($"{(stream == null ? GetOutputStructureName() : StreamStructureName(stream))} "
                    + $"{_registers.StreamVariableName(stream)};");
            }
            WriteLine();
        }

        if (_registers.IndexableTemps.Count != 0)
        {
            WriteIndexableTempDeclarations(CreateIntegerOperandAnalysis());
            WriteLine();
        }

        WriteAst(_ast);
    }

    // Read only as an address: by subscripts, or the a0 move before they fold it.
    private static bool IsAddressOnly(HlslTreeNode node)
    {
        return node.Outputs.Count != 0 && node.Outputs.All(reader => reader is RelativeAddressNode or MatrixBlendNode
            || reader is MoveOperation && reader.Outputs.Count != 0
                && reader.Outputs.All(next => next is RelativeAddressNode or MatrixBlendNode));
    }

    /// <summary>
    /// `int4 blendindices = D3DCOLORtoUBYTE4(i.blendindices);` for an input whose
    /// lanes index several arrays, as skinning reads its bone indices: otherwise
    /// each subscript writes the intrinsic again. fxc scales the whole input in
    /// one instruction either way.
    /// </summary>
    private void WriteColorIndexVariables(IList<IStatement> statements)
    {
        _compiler.ColorIndexVariables.Clear();
        var seen = HlslTreeNode.NewNodeSet();
        var lanes = new Dictionary<string, HashSet<char>>();
        var pending = new Stack<HlslTreeNode>();
        new StatementVisitor(statements).Visit(statement =>
        {
            foreach (HlslTreeNode node in statement.Outputs.Values.Concat(statement.Inputs.Values)
                .Concat(statement.HeldNodes).Where(node => node != null))
            {
                pending.Push(node);
            }
        });
        while (pending.Count != 0)
        {
            HlslTreeNode node = pending.Pop();
            if (!seen.Add(node))
            {
                continue;
            }
            foreach (HlslTreeNode input in node.Inputs)
            {
                pending.Push(input);
            }
            if (IsAddressOnly(node) && _compiler.ColorIndexInput(node) is HlslTreeNode colorInput
                && System.Text.RegularExpressions.Regex.Match(_compiler.Compile([colorInput]),
                    @"^([A-Za-z_][\w.]*)\.([xyzw])$") is { Success: true } lane)
            {
                if (!lanes.TryGetValue(lane.Groups[1].Value, out HashSet<char> components))
                {
                    lanes[lane.Groups[1].Value] = components = [];
                }
                components.Add(lane.Groups[2].Value[0]);
            }
        }
        foreach ((string input, HashSet<char> components) in lanes.OrderBy(l => l.Key, StringComparer.Ordinal))
        {
            if (components.Count < 2)
            {
                continue;
            }
            string name = input[(input.LastIndexOf('.') + 1)..];
            // Not a global's name, which the local would shadow.
            if (name.Length < 2 || _compiler.ColorIndexVariables.ContainsValue(name)
                || _shader.ConstantDeclarations.Any(constant => constant.Name == name))
            {
                continue;
            }
            _compiler.ColorIndexVariables[input] = name;
            WriteLine($"int4 {name} = D3DCOLORtoUBYTE4({input});");
        }
    }

    private IntegerOperandAnalysis CreateIntegerOperandAnalysis()
    {
        return _phaseShader.Instructions.Count != 0 && _phaseShader.Instructions[0] is D3D10Instruction
            ? new IntegerOperandAnalysis(_phaseShader)
            : null;
    }

    private void WriteAst(HlslAst ast)
    {
        // Out parameters are written at the return like a returned struct.
        WriteFunctionStatements(ast.Statements,
            GetMethodReturnType() != "void" || _registers.NamesOutputsAsParameters,
            HasOutputStruct, returnRegister: null);
    }

    /// <summary>
    /// Writes one function (main or a linkage body) with the same lowering and folds.
    /// A body returns <paramref name="returnRegister"/> instead of the outputs.
    /// </summary>
    private void WriteFunctionStatements(IList<IStatement> statements, bool hasReturnValue,
        bool hasOutputStruct, RegisterKey returnRegister)
    {
        _doubleValues = _ast.DoubleValues;
        _functionStatements = statements;
        ResetNamedStructures(statements);
        _statementOrder = null;
        _laneUpdates = null;
        _statementReads.Clear();
        _shapes.Clear();
        _memoryWrittenAnywhere = null;
        _liveness = null;
        _declaredVariables.Clear();
        _declaredIndices.Clear();
        _everDeclaredVariables.Clear();
        _consumeVariables.Clear();
        _doubleBitsVariables.Clear();
        _loopDepth = 0;
        _compiler = new NodeCompiler(_registers, _doubleValues)
        {
            StructuredElementTypeName = resource => resource.ElementType?.MemberInfo is { Count: > 0 }
                ? GetStructuredElementTypeName(resource)
                : null,
            SingleAssignedValue = SingleAssignedValue,
            CompileLoopBody = CompileLoopBody,
        };
        _grouper = new NodeGrouper(_registers);
        _templateMatcher = new TemplateMatcher(_grouper)
        {
            DoubleValues = _doubleValues,
            // A pixel shader model 3 reads one by testing the index (see
            // ConstantArraySelectTemplate).
            IsConstantArray = (first, count) => _registers.ConstantDeclarations
                .OfType<D3D9ConstantDeclaration>()
                .Any(declaration => declaration.RegisterSet == RegisterSet.Float4
                    && declaration.RegisterIndex == first
                    && declaration.TypeInfo.NumElements == count
                    && declaration.RegisterCount == count),
        };

        // Before the finalizer, which takes readers away - see ValueTypes.Record.
        var values = new List<HlslTreeNode>();
        new StatementVisitor(statements).Visit(statement =>
        {
            values.AddRange(statement.Outputs.Values);
            values.AddRange(statement.Inputs.Values);
            values.AddRange(statement.HeldNodes);
        });
        ValueTypes.Record(values);
        _templateMatcher.InstructionProducts = IndexInstructionProducts(values);
        _templateMatcher.KeepsEveryLaneSums = _shader.MajorVersion >= 4;
        _templateMatcher.StatementValues = HlslTreeNode.NewNodeSet();
        _templateMatcher.StatementValues.UnionWith(values.Where(value => value != null));
        StatementFinalizer.Finalize(statements, hasReturnValue, hasOutputStruct,
            CreateIntegerOperandAnalysis(), _doubleValues,
            liveOut: returnRegister == null ? null : [returnRegister]);
        FindDeclaredVariables(statements);

        // A fold can empty a statement above the one it fires in, so all folds run
        // and unread names go before any line is written.
        TempResolver resolver = TempResolver.Build(statements);
        _templateMatcher.TempResolver = resolver;
        NameInstructionLanesReadLater(statements);
        ReduceAll(statements);
        resolver.RemoveUnreadAssignments(statements, _templateMatcher.Current);
        TypeUnsignedByValues(statements);
        TypeBoolByValues(statements);

        WriteColorIndexVariables(statements);
        _linkageReturnRegister = returnRegister;
        _topLevelStatements = [.. statements];
        if (_shader.Type == ShaderType.Geometry)
        {
            TextWriter outer = internalWriter;
            var body = new StringWriter { NewLine = outer.NewLine };
            internalWriter = body;
            try
            {
                WriteStatements(statements);
            }
            finally
            {
                internalWriter = outer;
            }
            // A for's counter is in scope after it (X3003): one the body names
            // anywhere is left alone.
            _blockCounters.Push([]);
            string counter = GetLoopVariableName(0);
            _blockCounters.Pop();
            string written = body.ToString();
            internalWriter.Write(Regex.IsMatch(written, $@"\b{Regex.Escape(counter)}\b")
                ? written
                : RerollAppends(written, body.NewLine, indent, counter));
        }
        else
        {
            WriteStatements(statements);
        }
        _linkageReturnRegister = null;
    }

    private static readonly Regex AppendLine = new(@"^\w+\.Append\(\w+\);$");
    private static readonly Regex IndexLiteral = new(@"\[(\d+)\]");

    /// <summary>
    /// A geometry shader's vertices written out one after another, alike but for
    /// the input they index, `[unroll] for` again: fxc unrolls a loop over the
    /// vertices to exactly these. Each block ends in an Append, and its indices
    /// step by one from zero from block to block; any other difference keeps them.
    /// </summary>
    private static string RerollAppends(string text, string newLine, string indent, string counter)
    {
        List<string> lines = [.. text.Split(newLine)];
        List<int> appends = [.. Enumerable.Range(0, lines.Count)
            .Where(k => lines[k].StartsWith(indent, StringComparison.Ordinal)
                && AppendLine.IsMatch(lines[k][indent.Length..]))];
        var output = new List<string>();
        int written = 0;
        for (int a = 0; a + 1 < appends.Count;)
        {
            int length = appends[a + 1] - appends[a];
            int start = appends[a] + 1 - length;
            int count = 1;
            while (start >= written
                && a + count < appends.Count
                && appends[a + count] - appends[a + count - 1] == length
                && AreSteppedBlocks(lines, start, length, count + 1, indent, counter))
            {
                count++;
            }
            if (count < 3 || start < written)
            {
                a++;
                continue;
            }
            output.AddRange(lines.Skip(written).Take(start - written));
            output.Add($"{indent}[unroll]");
            output.Add($"{indent}for (int {counter} = 0; {counter} < {count}; {counter}++) {{");
            List<int[]> indices = [.. Enumerable.Range(0, count).Select(k => Indices(lines, start + k * length, length))];
            int position = 0;
            for (int k = 0; k < length; k++)
            {
                string line = IndexLiteral.Replace(lines[start + k], match =>
                {
                    int p = position++;
                    return indices[1][p] == indices[0][p] ? match.Value : $"[{counter}]";
                });
                output.Add("\t" + line);
            }
            output.Add($"{indent}}}");
            written = start + count * length;
            a += count;
        }
        output.AddRange(lines.Skip(written));
        return string.Join(newLine, output);
    }

    private static int[] Indices(List<string> lines, int start, int length) =>
        [.. lines.Skip(start).Take(length)
            .SelectMany(line => IndexLiteral.Matches(line).Select(m => int.Parse(m.Groups[1].Value)))];

    // Whether the blocks read alike but for indices that step by one from zero, the
    // same in each block where they do not, all at the top level and loop-free.
    private static bool AreSteppedBlocks(List<string> lines, int start, int length, int count, string indent, string counter)
    {
        List<string> shapes = [];
        for (int k = 0; k < count; k++)
        {
            List<string> block = [.. lines.Skip(start + k * length).Take(length)];
            if (block.Count != length || !block[0].StartsWith(indent, StringComparison.Ordinal)
                || block[0].Length > indent.Length && char.IsWhiteSpace(block[0][indent.Length])
                || block.Any(line => line.Contains("for (") || line.Contains("while (")
                    || Regex.IsMatch(line, $@"\b{Regex.Escape(counter)}\b")))
            {
                return false;
            }
            shapes.Add(IndexLiteral.Replace(string.Join("\n", block), "[#]"));
        }
        if (shapes.Any(shape => shape != shapes[0]))
        {
            return false;
        }
        List<int[]> indices = [.. Enumerable.Range(0, count).Select(k => Indices(lines, start + k * length, length))];
        bool steps = false;
        for (int p = 0; p < indices[0].Length; p++)
        {
            if (Enumerable.Range(0, count).All(k => indices[k][p] == indices[0][p]))
            {
                continue;
            }
            if (!Enumerable.Range(0, count).All(k => indices[k][p] == k))
            {
                return false;
            }
            steps = true;
        }
        return steps;
    }

    /// <summary>
    /// An assignment that names some lanes of one instruction takes the lanes a
    /// later statement reads raw, so the vector is one variable. A 4x resolve's
    /// last `ftou r0.xyzw` kept .yzw in r0 for the store and its .x only in the
    /// store's sum, as the register was reused, which wrote the unpacks as a
    /// `float3` beside scalars, every step twice (37 instructions to 46). The
    /// variables only the moved lane reads are read as their values, so the
    /// cleanup after this drops them.
    /// </summary>
    private const int LanesReadLaterThreshold = 12;

    private void NameInstructionLanesReadLater(IList<IStatement> statements)
    {
        for (int index = 0; index < statements.Count; index++)
        {
            if (statements[index] is not AssignmentStatement statement)
            {
                continue;
            }
            List<(RegisterComponentKey Key, TempAssignmentNode Assignment)> fresh = [.. statement.Outputs
                .Where(o => o.Key.RegisterKey.IsTempRegister && o.Value is TempAssignmentNode
                    && !(statement.Inputs.TryGetValue(o.Key, out HlslTreeNode input) && ReferenceEquals(input, o.Value)))
                .Select(o => (o.Key, (TempAssignmentNode)o.Value))];
            foreach (var register in fresh.GroupBy(f => f.Key.RegisterKey).ToList())
            {
                List<(RegisterComponentKey Key, TempAssignmentNode Assignment)> lanes = [.. register];
                HlslTreeNode first = lanes[0].Assignment.Value;
                // A conversion: what it converts is a vector computed once, which the
                // lanes apart computed twice. A select's lanes read as well apart.
                if (lanes.Count >= 4 || first is not ConvertOperation || first.SourceInstruction == 0
                    || !lanes.All(l => l.Assignment.Value.GetType() == first.GetType()
                        && HlslTreeNode.IsSameInstruction(l.Assignment.Value, first)
                        && l.Assignment.Value.SourceComponent == l.Key.ComponentIndex
                        && l.Assignment.TempVariable.WritingInstructions.Count <= 1))
                {
                    continue;
                }
                List<IStatement> later = [.. statements.Skip(index + 1)];
                var missing = new Dictionary<int, HlslTreeNode>();
                var readers = new List<HlslTreeNode>();
                // Read here as well, the lane would be written twice: named, and in
                // this statement's own values (`t3.y * damping` beside `t4`).
                var here = new Dictionary<int, HlslTreeNode>();
                // Its other values: the named lanes' own subtrees hold no other lane.
                if (!FindRawLanes(fresh.Where(f => !f.Key.RegisterKey.Equals(register.Key)).Select(f => f.Assignment.Value),
                        first, lanes.Select(l => l.Key.ComponentIndex), here, [])
                    || here.Count != 0)
                {
                    continue;
                }
                // Only a sizeable computation: a lane of a short one (`id.y * 4`, a
                // load) reads as well written where it is read.
                if (!FindRawLanes(ComputedRoots(later), first, lanes.Select(l => l.Key.ComponentIndex), missing, readers)
                    || missing.Count == 0
                    || missing.Values.Any(node => SizeThrough(node, fresh) <= LanesReadLaterThreshold)
                    || missing.Keys.Any(lane => statement.Outputs.ContainsKey(new RegisterComponentKey(register.Key, lane))))
                {
                    continue;
                }
                foreach ((int lane, HlslTreeNode node) in missing)
                {
                    InlineVariablesOnlyReadBy(node, fresh.Select(f => f.Assignment), statements);
                    var variable = new TempVariableNode();
                    ApplyValueTypes([variable], [node]);
                    variable.WritingInstructions.UnionWith(lanes[0].Assignment.TempVariable.WritingInstructions);
                    foreach (HlslTreeNode reader in readers)
                    {
                        for (int i = 0; i < reader.Inputs.Count; i++)
                        {
                            if (ReferenceEquals(reader.Inputs[i], node))
                            {
                                reader.Inputs[i] = variable;
                                variable.Outputs.Add(reader);
                            }
                        }
                    }
                    foreach (IStatement next in later)
                    {
                        next.ReplaceHeldNode(node, variable);
                    }
                    statement.Outputs[new RegisterComponentKey(register.Key, lane)] = new TempAssignmentNode(variable, node);
                }
                DropOutputsOnlyTheseRead(statement, index, statements, missing.Values);
            }
        }
    }

    // The statement's other fresh outputs only the moved lanes read are no longer
    // named: their values are written inside the lanes.
    private static void DropOutputsOnlyTheseRead(IStatement statement, int index, IList<IStatement> statements,
        IEnumerable<HlslTreeNode> moved)
    {
        var inside = HlslTreeNode.NewNodeSet();
        var pending = new Stack<HlslTreeNode>(moved);
        while (pending.Count != 0)
        {
            HlslTreeNode node = pending.Pop();
            if (inside.Add(node))
            {
                foreach (HlslTreeNode input in node.Inputs)
                {
                    pending.Push(input);
                }
            }
        }
        // What everything else reads: later statements, and this one's other values.
        var movedSet = HlslTreeNode.NewNodeSet();
        movedSet.UnionWith(moved);
        var outside = HlslTreeNode.NewNodeSet();
        var roots = new Stack<HlslTreeNode>();
        foreach (IStatement other in statements.Skip(index + 1))
        {
            // What it computes, not the registers it carries through; a return
            // writes the outputs it carries.
            foreach (HlslTreeNode root in other.HeldNodes.Concat(other.Outputs
                .Where(o => !(other.Inputs.TryGetValue(o.Key, out HlslTreeNode carried) && ReferenceEquals(carried, o.Value))
                    || other is ReturnStatement && o.Key.RegisterKey.IsOutput)
                .Select(o => o.Value)))
            {
                if (root != null)
                {
                    roots.Push(root);
                }
            }
        }
        var candidates = new List<(RegisterComponentKey Key, TempAssignmentNode Assignment)>();
        foreach ((RegisterComponentKey key, HlslTreeNode value) in statement.Outputs)
        {
            if (value is TempAssignmentNode assignment && !movedSet.Contains(assignment.Value)
                && !(statement.Inputs.TryGetValue(key, out HlslTreeNode input) && ReferenceEquals(input, value)))
            {
                if (inside.Contains(assignment.Value) && assignment.Value is Operation)
                {
                    candidates.Add((key, assignment));
                }
                else
                {
                    roots.Push(assignment.Value);
                }
            }
        }
        // A kept output reads what it reads: walked again until nothing more is kept.
        bool IsKept((RegisterComponentKey Key, TempAssignmentNode Assignment) c) =>
            outside.Contains(c.Assignment.Value) || outside.Contains(c.Assignment.TempVariable)
            || c.Assignment.TempVariable.WritingInstructions.Count > 1;
        var kept = new HashSet<RegisterComponentKey>();
        while (true)
        {
            while (roots.Count != 0)
            {
                HlslTreeNode node = roots.Pop();
                if (movedSet.Contains(node) || !outside.Add(node))
                {
                    continue;
                }
                if (node is TempAssignmentNode assignment)
                {
                    roots.Push(assignment.TempVariable);
                    roots.Push(assignment.Value);
                    continue;
                }
                foreach (HlslTreeNode input in node.Inputs)
                {
                    roots.Push(input);
                }
            }
            var newlyKept = candidates.Where(c => !kept.Contains(c.Key) && IsKept(c)).ToList();
            if (newlyKept.Count == 0)
            {
                break;
            }
            foreach (var c in newlyKept)
            {
                kept.Add(c.Key);
                foreach (HlslTreeNode input in c.Assignment.Value.Inputs)
                {
                    roots.Push(input);
                }
            }
        }
        foreach ((RegisterComponentKey key, TempAssignmentNode assignment) in candidates)
        {
            if (!kept.Contains(key))
            {
                statement.Outputs.Remove(key);
            }
        }
    }

    // A value's node count, reading the statement's own variables as their values.
    private static int SizeThrough(HlslTreeNode value,
        List<(RegisterComponentKey Key, TempAssignmentNode Assignment)> fresh)
    {
        var values = new Dictionary<HlslTreeNode, HlslTreeNode>(ReferenceEqualityComparer.Instance);
        foreach ((_, TempAssignmentNode assignment) in fresh)
        {
            values.TryAdd(assignment.TempVariable, assignment.Value);
        }
        var seen = HlslTreeNode.NewNodeSet();
        var pending = new Stack<HlslTreeNode>([value]);
        while (pending.Count != 0)
        {
            HlslTreeNode node = pending.Pop();
            if (!seen.Add(node))
            {
                continue;
            }
            if (node is TempVariableNode && values.TryGetValue(node, out HlslTreeNode held))
            {
                pending.Push(held);
                continue;
            }
            foreach (HlslTreeNode input in node.Inputs)
            {
                pending.Push(input);
            }
        }
        return seen.Count;
    }

    // The raw lanes of an instruction, other than those given, that statements read,
    // and the nodes reading them; false where a lane is read through two nodes.
    // What statements compute: held nodes and fresh outputs, and the outputs a
    // return carries through.
    private static IEnumerable<HlslTreeNode> ComputedRoots(IEnumerable<IStatement> statements) =>
        statements.SelectMany(s => s.HeldNodes
            .Concat(s.Outputs.Where(o => !(s.Inputs.TryGetValue(o.Key, out HlslTreeNode input) && ReferenceEquals(input, o.Value))
                    || s is ReturnStatement && o.Key.RegisterKey.IsOutput)
                .Select(o => o.Value)))
            .Where(root => root != null);

    private static bool FindRawLanes(IEnumerable<HlslTreeNode> roots, HlslTreeNode instruction,
        IEnumerable<int> named, Dictionary<int, HlslTreeNode> missing, List<HlslTreeNode> readers)
    {
        var namedLanes = new HashSet<int>(named);
        var seen = HlslTreeNode.NewNodeSet();
        var pending = new Stack<HlslTreeNode>(roots);
        while (pending.Count != 0)
        {
            HlslTreeNode node = pending.Pop();
            if (!seen.Add(node) || node is TempVariableNode)
            {
                continue;
            }
            if (node.GetType() == instruction.GetType() && HlslTreeNode.IsSameInstruction(node, instruction))
            {
                if (namedLanes.Contains(node.SourceComponent)
                    || missing.TryGetValue(node.SourceComponent, out HlslTreeNode other) && !ReferenceEquals(other, node))
                {
                    return false;
                }
                missing[node.SourceComponent] = node;
                continue;
            }
            readers.Add(node);
            foreach (HlslTreeNode input in node.Inputs)
            {
                pending.Push(input);
            }
        }
        return true;
    }

    // Inside a value, a variable of the given assignments that nothing else reads
    // is read as the value it holds.
    private static void InlineVariablesOnlyReadBy(HlslTreeNode value, IEnumerable<TempAssignmentNode> assignments,
        IList<IStatement> statements)
    {
        // The nodes reading each variable, within the value and outside it; by
        // walking, as a variable's reader list keeps nodes folds replaced.
        var within = new Dictionary<HlslTreeNode, List<HlslTreeNode>>(ReferenceEqualityComparer.Instance);
        var seen = HlslTreeNode.NewNodeSet();
        var pending = new Stack<HlslTreeNode>([value]);
        while (pending.Count != 0)
        {
            HlslTreeNode node = pending.Pop();
            if (!seen.Add(node) || node is TempVariableNode)
            {
                continue;
            }
            foreach (HlslTreeNode input in node.Inputs)
            {
                if (input is TempVariableNode)
                {
                    if (!within.TryGetValue(input, out List<HlslTreeNode> list))
                    {
                        within[input] = list = [];
                    }
                    list.Add(node);
                }
                pending.Push(input);
            }
        }
        var outside = HlslTreeNode.NewNodeSet();
        var walked = HlslTreeNode.NewNodeSet();
        var roots = new Stack<HlslTreeNode>();
        new StatementVisitor(statements).Visit(statement =>
        {
            foreach (HlslTreeNode root in statement.HeldNodes.Concat(statement.Outputs.Values))
            {
                if (root != null)
                {
                    roots.Push(root is TempAssignmentNode assignment ? assignment.Value : root);
                }
            }
        });
        while (roots.Count != 0)
        {
            HlslTreeNode node = roots.Pop();
            if (seen.Contains(node) || !walked.Add(node))
            {
                continue;
            }
            if (node is TempVariableNode)
            {
                outside.Add(node);
                continue;
            }
            foreach (HlslTreeNode input in node.Inputs)
            {
                roots.Push(input);
            }
        }
        foreach (TempAssignmentNode assignment in assignments)
        {
            TempVariableNode variable = assignment.TempVariable;
            if (!within.TryGetValue(variable, out List<HlslTreeNode> inside) || outside.Contains(variable)
                || variable.WritingInstructions.Count > 1 || assignment.Value is not Operation)
            {
                continue;
            }
            foreach (HlslTreeNode reader in inside)
            {
                for (int i = 0; i < reader.Inputs.Count; i++)
                {
                    if (ReferenceEquals(reader.Inputs[i], variable))
                    {
                        reader.Inputs[i] = assignment.Value;
                        assignment.Value.Outputs.Add(reader);
                    }
                }
            }
            variable.Outputs.Clear();
        }
    }

    /// <summary>
    /// An int variable is a uint where every value it is assigned is one or a
    /// literal, one negative, and no reader takes it signed: a search's `found = -1` and later
    /// `found = j * 4 + k` of uint counters. Its first assignment, the literal,
    /// typed it int.
    /// </summary>
    private void TypeUnsignedByValues(IList<IStatement> statements)
    {
        var values = new Dictionary<TempVariableNode, List<HlslTreeNode>>(ReferenceEqualityComparer.Instance);
        new StatementVisitor(statements).Visit(statement =>
        {
            foreach (TempAssignmentNode assignment in statement.Outputs.Values.OfType<TempAssignmentNode>())
            {
                TempVariableNode variable = assignment.TempVariable;
                if (!values.TryGetValue(variable, out List<HlslTreeNode> assigned))
                {
                    values[variable] = assigned = [];
                }
                assigned.Add(assignment.Value);
            }
        });
        foreach ((TempVariableNode variable, List<HlslTreeNode> assigned) in values)
        {
            if (!variable.IsInteger || variable.IsUnsigned || variable.IsBool || variable.IsBits
                || variable.IsDouble || variable.VariableSize is > 1)
            {
                continue;
            }
            List<HlslTreeNode> computed = [.. assigned.Where(value => value is not ConstantNode)];
            if (computed.Count != 0
                && assigned.OfType<ConstantNode>().All(constant => constant.IntegerValue != null)
                // The literal that typed it: a 0 says nothing, and lanes of one
                // register retyped alike were joined into a vector.
                && assigned.OfType<ConstantNode>().Any(constant => constant.IntegerValue < 0)
                && computed.All(value => value is TempVariableNode { IsUnsigned: true }
                    || value is not TempVariableNode && ValueTypes.IsUnsignedValue(value) == true)
                && !ValueTypes.IsReadSigned(variable))
            {
                variable.IsUnsigned = true;
            }
            // Assigned once a bitwise operation of a declared uint input, which the
            // type pass cannot see: `uint t0 = id.x & 255;`.
            else if (assigned.Distinct(ReferenceEqualityComparer.Instance).Count() == 1
                && variable.WritingInstructions.Count <= 1
                && ValueTypes.IsUnsignedValue(assigned[0]) == null && IsUnsignedBitwiseText(assigned[0])
                && !ValueTypes.IsReadSigned(variable))
            {
                variable.IsUnsigned = true;
            }
            // Every value a uint, by its graph or its text, none a literal: the
            // arithmetic of uint inputs, `t0 = id.x * 64 + gi`, or an endian swap's
            // `t1 = (t0.x >> 16) | (t0.x << 16)` and `t1 = t0.x` of a uint4 texel.
            else if (computed.Count != 0 && computed.Count == assigned.Count
                && computed.All(value => value is TempVariableNode { IsUnsigned: true }
                    || value is not TempVariableNode
                        && (ValueTypes.IsUnsignedValue(value) == true
                            || ValueTypes.IsUnsignedValue(value) == null && _compiler.IsUnsignedText(value)))
                && !ValueTypes.IsReadSigned(variable))
            {
                variable.IsUnsigned = true;
            }
            // A select of a high bit or mask, combined bitwise with a uint: `uint t1
            // = a == b ? 0x80000000 : 0;` read by `t1 | g0`, not an int of
            // -2147483648.
            else if (assigned.All(value => value is MoveConditionalOperation select
                    && new[] { select.Source1, select.Source2 }.All(arm => arm is ConstantNode { IntegerValue: not null }))
                && assigned.SelectMany(value => value.Inputs.Skip(1)).Any(arm => ((ConstantNode)arm).IntegerValue < -65536)
                && variable.Outputs.Any(reader => reader is BitwiseAndOperation or BitwiseOrOperation or BitwiseXorOperation
                    && reader.Inputs.Any(operand => !ReferenceEquals(operand, variable)
                        && (operand is TempVariableNode { IsUnsigned: true }
                            || IsUnsignedGroupSharedLoad(operand)
                            || operand is not TempVariableNode && ValueTypes.IsUnsignedValue(operand) == true)))
                && !ValueTypes.IsReadSigned(variable))
            {
                variable.IsUnsigned = true;
            }
        }
    }

    // A read of groupshared memory declared uint.
    private bool IsUnsignedGroupSharedLoad(HlslTreeNode node)
    {
        return node is LoadStructuredNode { IsGroupShared: true } load
            && load.Inputs[2] is RegisterInputNode { RegisterComponentKey.RegisterKey: D3D10RegisterKey key }
            && CreateIntegerOperandAnalysis() is IntegerOperandAnalysis analysis
            && analysis.IsIntegerThreadGroupSharedMemory(key.Number)
            && analysis.IsUnsignedThreadGroupSharedMemory(key.Number);
    }

    // A bitwise operation whose text is a uint without a cast, as of a uint input,
    // that no reader takes signed.
    private bool IsUnsignedBitwiseText(HlslTreeNode node)
    {
        // Or arithmetic, which a uint operand makes uint as well: `i.blendindices * 2`.
        // Or a uint input's lane picked by index: `i.joints[j]`. Or a bit field
        // inserted, written as shifts and ors: `(i.blendindices << 1) | 1`.
        return node is BitwiseAndOperation or BitwiseOrOperation or BitwiseXorOperation
                or ShiftLeftOperation or AddOperation or MultiplyOperation or VectorComponentNode
                or BitFieldInsertOperation
            && _compiler.IsUnsignedText(node) && !ValueTypes.IsReadSigned(node);
    }

    /// <summary>
    /// A variable that only ever holds masks and is only tested is a bool: a
    /// function's early return in a loop leaves a flag fxc sets to 0 before the
    /// loop, -1 where it returns and a comparison where it goes on, read by the
    /// select after the loop. Its first value, the 0, typed it a float, which
    /// wrote `t0 = asfloat(c ? -1 : 0)` and tested it as a float.
    /// </summary>
    private void TypeBoolByValues(IList<IStatement> statements)
    {
        var values = new Dictionary<TempVariableNode, List<HlslTreeNode>>(ReferenceEqualityComparer.Instance);
        var held = HlslTreeNode.NewNodeSet();
        new StatementVisitor(statements).Visit(statement =>
        {
            foreach (TempAssignmentNode assignment in statement.Outputs.Values.OfType<TempAssignmentNode>())
            {
                TempVariableNode variable = assignment.TempVariable;
                if (!values.TryGetValue(variable, out List<HlslTreeNode> assigned))
                {
                    values[variable] = assigned = [];
                }
                assigned.Add(assignment.Value);
            }
            // A condition tests; anything else held (a store, a call) takes the value.
            if (statement is not IfStatement)
            {
                held.UnionWith(statement.HeldNodes.Where(node => node != null));
            }
        });
        foreach ((TempVariableNode variable, List<HlslTreeNode> assigned) in values)
        {
            if (variable.IsBool || variable.IsDouble || variable.VariableSize is > 1
                || held.Contains(variable)
                || !assigned.All(IsMaskValue)
                || !assigned.Any(value => value is not ConstantNode { Value: 0 })
                || !IsOnlyTested(variable))
            {
                continue;
            }
            variable.IsBool = true;
            variable.IsInteger = false;
            variable.IsBits = false;
            variable.IsUnsigned = false;
        }
    }

    private static bool IsMaskValue(HlslTreeNode value)
    {
        return value is ComparisonNode or GreaterEqualOperation or LogicalAndOperation or LogicalOrOperation
            || value is ConstantNode constant && (constant.Value == 0 || constant.IntegerValue == -1)
            || value is MoveConditionalOperation select
                && select.Inputs.Skip(1).All(arm => arm is ConstantNode armConstant
                    && (armConstant.Value == 0 || armConstant.IntegerValue == -1));
    }

    // Read only as a condition, through the joins that carry it.
    private static bool IsOnlyTested(TempVariableNode variable)
    {
        var seen = HlslTreeNode.NewNodeSet();
        var pending = new Stack<HlslTreeNode>([variable]);
        bool read = false;
        while (pending.Count != 0)
        {
            HlslTreeNode node = pending.Pop();
            if (!seen.Add(node))
            {
                continue;
            }
            foreach (HlslTreeNode reader in node.Outputs)
            {
                if (reader is PhiNode or TempAssignmentNode or MoveOperation)
                {
                    pending.Push(reader);
                    continue;
                }
                if (!(reader is MoveConditionalOperation select && ReferenceEquals(select.Condition, node)
                    && !ReferenceEquals(select.Inputs[1], node) && !ReferenceEquals(select.Inputs[2], node)
                    || reader is LogicalAndOperation or LogicalOrOperation))
                {
                    return false;
                }
                read = true;
            }
        }
        return read;
    }

    /// <summary>
    /// Writes a dynamic linkage body, returning the one register it writes.
    /// </summary>
    protected override void WriteLinkageMethodBody(LinkageModel.FunctionBodyInfo body)
    {
        _linkageReturnComponents = body.ReturnComponents;
        WriteFunctionStatements(
            _ast.LinkageBodies.First(entry => ReferenceEquals(entry.Body, body)).Statements,
            hasReturnValue: true, hasOutputStruct: false, body.ReturnRegister);
    }

    /// <summary>
    /// Reduces every value the way writing will, in place, ahead of writing. Only
    /// values writing reduces before grouping: the rest must reach grouping unfolded.
    /// </summary>
    private void ReduceAll(IList<IStatement> statements)
    {
        foreach (IStatement statement in statements)
        {
            if (statement is AssignmentStatement or ReturnStatement)
            {
                foreach (HlslTreeNode root in ReducedTemps(statement))
                {
                    Reduce(root);
                }
            }
            foreach (HlslTreeNode held in HeldNodesToReduce(statement))
            {
                Reduce(held);
            }
            switch (statement)
            {
                case IfStatement ifStatement:
                    ReduceAll(ifStatement.TrueBody);
                    if (ifStatement.FalseBody != null)
                    {
                        ReduceAll(ifStatement.FalseBody);
                    }
                    break;
                case LoopStatement loop:
                    ReduceAll(loop.Body);
                    break;
                case SwitchStatement switchStatement:
                    foreach (SwitchCase switchCase in switchStatement.Cases)
                    {
                        ReduceAll(switchCase.Body);
                    }
                    break;
            }
        }
    }

    /// <summary>
    /// Held values writing reduces. A loop's clauses only count where it prints
    /// as a `for`; otherwise they are never written.
    /// </summary>
    private static IEnumerable<HlslTreeNode> HeldNodesToReduce(IStatement statement)
    {
        if (statement is not LoopStatement loop)
        {
            return statement.HeldNodes;
        }
        if (loop.IsCountedLoop)
        {
            return new HlslTreeNode[]
                { loop.Initializer, loop.ContinueCondition, loop.Increment }
                .Where(clause => clause != null);
        }
        return loop.RepeatCount == null && loop.RepeatCountNode != null
            ? [loop.RepeatCountNode]
            : [];
    }

    /// <summary>
    /// Temps an assignment or return assigns (not ones carried forward). Output
    /// registers are excluded: they are grouped as instructions and reduced after.
    /// </summary>
    private IEnumerable<HlslTreeNode> ReducedTemps(IStatement statement)
    {
        foreach ((RegisterComponentKey key, HlslTreeNode value) in statement.Outputs)
        {
            if (key.RegisterKey.IsTempRegister
                && !(statement.Inputs.TryGetValue(key, out HlslTreeNode carried)
                    && ReferenceEquals(carried, value)))
            {
                yield return value;
            }
        }
    }

    /// <summary>
    /// Variables some assignment declares anywhere in the function. The declaring
    /// assignment can be inlined away, so a reassignment of a variable nothing
    /// declares becomes its declaration.
    /// </summary>
    private readonly HashSet<HlslTreeNode> _everDeclaredVariables = HlslTreeNode.NewNodeSet();

    private void FindDeclaredVariables(IList<IStatement> statements)
    {
        new StatementVisitor(statements).Visit(statement =>
        {
            IEnumerable<TempAssignmentNode> assignments = statement.Outputs.Values
                .OfType<TempAssignmentNode>();
            if (statement is LoopStatement { Initializer: not null } loop)
            {
                assignments = assignments.Append(loop.Initializer);
            }
            foreach (TempAssignmentNode assignment in assignments)
            {
                if (!assignment.IsReassignment)
                {
                    _everDeclaredVariables.Add(assignment.TempVariable);
                }
            }
        });
    }

    /// <summary>
    /// Whether every write of the variable is partial precision, so it can be
    /// declared half. All writes count: fxc mixes _pp and full writes to a register.
    /// A constant half holds exactly - a loop sum's start - neither qualifies nor
    /// disqualifies, but some write must be partial precision.
    /// </summary>
    private bool AssignsOnlyPartialPrecision(HlslTreeNode[] group)
    {
        if (group.Length == 0 || !group.All(node =>
            node is TempAssignmentNode assignment && WritesPartialPrecision(assignment) != false))
        {
            return false;
        }
        return WritesOnlyPartialPrecision(
            [.. group.Cast<TempAssignmentNode>().Select(assignment => assignment.TempVariable)],
            group.Any(node => WritesPartialPrecision((TempAssignmentNode)node) == true));
    }

    // Whether the function's writes of the variables are all partial precision.
    private bool WritesOnlyPartialPrecision(List<TempVariableNode> variables, bool anyPartialPrecision = false)
    {
        bool onlyPartialPrecision = true;
        new StatementVisitor(_functionStatements).Visit(statement =>
        {
            foreach (TempAssignmentNode assignment in statement.Outputs.Values.OfType<TempAssignmentNode>())
            {
                if (variables.Any(variable => ReferenceEquals(variable, assignment.TempVariable)))
                {
                    bool? writes = WritesPartialPrecision(assignment);
                    onlyPartialPrecision &= writes != false;
                    anyPartialPrecision |= writes == true;
                }
            }
        });
        return onlyPartialPrecision && anyPartialPrecision;
    }

    // Null for a constant half holds exactly, which is the same at either precision.
    private bool? WritesPartialPrecision(TempAssignmentNode assignment)
    {
        if (assignment.Value is ConstantNode constant && (float)(Half)constant.Value == constant.Value)
        {
            return null;
        }
        return IsPartialPrecisionAssignment(assignment);
    }

    private bool IsPartialPrecisionAssignment(HlslTreeNode node)
    {
        if (node is not TempAssignmentNode assignment)
        {
            return false;
        }
        // The value itself was asked for at partial precision.
        if (assignment.Value is ConvertOperation { TargetType: "half" })
        {
            return true;
        }
        // A copy of a variable already declared half holds half values.
        if (assignment.Value is TempVariableNode variable)
        {
            return variable.IsHalf;
        }
        // A partial precision input, read without a cast because its signature
        // already declares it half.
        if (assignment.Value is RegisterInputNode input && _compiler.IsPartialPrecisionInput(input))
        {
            return true;
        }
        // A variable named for a value several partial precision reads share: the
        // cast sits on each reader rather than on the one write. Beside such a
        // read, a reader may carry it on what it computes (`(half3)(t0 + k)`, a _pp
        // mad reading a _pp normalize); alone, that says nothing of the value.
        IList<HlslTreeNode> readers = assignment.TempVariable.Outputs;
        return readers.Any(IsHalfCast)
            && readers.All(reader => IsHalfCast(reader)
                || reader is Operation && reader.Outputs.Count > 0 && reader.Outputs.All(IsHalfCast));
    }

    private static bool IsHalfCast(HlslTreeNode node) => node is ConvertOperation { TargetType: "half" };

    private void MarkPartialPrecision(HlslTreeNode[] group)
    {
        if (!AssignsOnlyPartialPrecision(group))
        {
            return;
        }
        foreach (TempAssignmentNode assignment in group.Cast<TempAssignmentNode>())
        {
            assignment.TempVariable.IsHalf = true;
        }
    }

    /// <summary>
    /// Declares the variables of a group whose every value was written at one
    /// minimum precision at that precision (`min16float`). Full precision would
    /// compute differently on hardware that honours the minimum, as the original
    /// does there.
    /// </summary>
    private void MarkMinimumPrecision(HlslTreeNode[] group)
    {
        if (!group.All(node => node is TempAssignmentNode))
        {
            return;
        }
        int[] precisions = [.. group.Cast<TempAssignmentNode>().Select(assignment => assignment.Value switch
        {
            TempVariableNode variable => variable.DeclaredMinPrecision,
            HlslTreeNode value => value.MinPrecision,
        })];
        if (precisions[0] == 0 || precisions.Any(precision => precision != precisions[0]))
        {
            return;
        }
        foreach (TempAssignmentNode assignment in group.Cast<TempAssignmentNode>())
        {
            assignment.TempVariable.DeclaredMinPrecision = precisions[0];
        }
    }

    // The function's statements in written order, and the variables each reads.
    private List<IStatement> _statementOrder;
    private readonly Dictionary<IStatement, HashSet<HlslTreeNode>> _statementReads = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<HlslTreeNode, ulong> _shapes = new(ReferenceEqualityComparer.Instance);

    /// <summary>
    /// The values a loop is entered with, in the order its body first reads them. fxc
    /// gives the one declared first the lower register, and register order is what
    /// these were written in, so each round trip swapped them (`int t3 = -radius;
    /// float t4 = 0;`, then `float t3 = 0; int t4 = -radius;`). Only these groups
    /// move, among their own places, and only their variables are renumbered.
    /// </summary>
    private void OrderLoopEntryValues(List<HlslTreeNode[]> groups, int firstFresh)
    {
        if (_currentStatement == null)
        {
            return;
        }
        List<int> places = [.. Enumerable.Range(0, groups.Count)
            .Where(i => groups[i].Length != 0 && groups[i].All(node => node is TempAssignmentNode assignment
                && assignment.TempVariable.DeclarationIndex >= firstFresh && IsPhiRead(assignment)))];
        if (places.Count < 2)
        {
            return;
        }
        var entries = places.Select(i => groups[i]).ToList();
        var variables = entries.Select(GroupVariables).ToList();
        var keys = new Dictionary<HlslTreeNode[], (int, ulong)>(ReferenceEqualityComparer.Instance);
        for (int i = 0; i < entries.Count; i++)
        {
            keys[entries[i]] = (FirstReadAfterCurrent(variables[i]), entries[i].Cast<TempAssignmentNode>()
                .Aggregate(0UL, (shape, assignment) => shape * 1099511628211UL + Shape(assignment.Value)));
        }
        List<HlslTreeNode[]> sorted = [.. entries.OrderBy(group => keys[group])];
        if (sorted.SequenceEqual(entries))
        {
            return;
        }
        if (!CanPlace(groups, places, sorted))
        {
            return;
        }
        List<int> indices = [.. entries
            .Select(group => ((TempAssignmentNode)group[0]).TempVariable.DeclarationIndex.Value)
            .Distinct().OrderBy(index => index)];
        var renumbered = new Dictionary<int, int>();
        foreach (HlslTreeNode[] group in sorted)
        {
            int index = ((TempAssignmentNode)group[0]).TempVariable.DeclarationIndex.Value;
            if (!renumbered.ContainsKey(index))
            {
                renumbered[index] = indices[renumbered.Count];
            }
        }
        foreach (TempVariableNode variable in entries.SelectMany(group => group)
            .Cast<TempAssignmentNode>().Select(assignment => assignment.TempVariable)
            .Distinct(ReferenceEqualityComparer.Instance).Cast<TempVariableNode>())
        {
            variable.DeclarationIndex = renumbered[variable.DeclarationIndex.Value];
        }
        for (int i = 0; i < places.Count; i++)
        {
            groups[places[i]] = sorted[i];
        }
    }

    /// <summary>
    /// Variables a statement assigns again, in the order they were declared. As
    /// written, register order put them, and fxc numbers registers in declaration
    /// order, so a loop's updates (`t2 = t2 + texcoord.z; t1 = t3 + 1;`) came back
    /// the other way round once its entry values were declared in their own order.
    /// </summary>
    private static void OrderReassignments(List<HlslTreeNode[]> groups, int firstFresh)
    {
        List<int> places = [.. Enumerable.Range(0, groups.Count)
            .Where(i => groups[i].Length != 0 && groups[i].All(node => node is TempAssignmentNode assignment
                && assignment.TempVariable.DeclarationIndex < firstFresh))];
        if (places.Count < 2)
        {
            return;
        }
        List<HlslTreeNode[]> entries = [.. places.Select(i => groups[i])];
        List<HlslTreeNode[]> sorted = [.. entries.OrderBy(group =>
            group.Cast<TempAssignmentNode>().Min(assignment => assignment.TempVariable.DeclarationIndex.Value))];
        if (sorted.SequenceEqual(entries) || !CanPlace(groups, places, sorted))
        {
            return;
        }
        for (int i = 0; i < places.Count; i++)
        {
            groups[places[i]] = sorted[i];
        }
    }

    // Whether the groups can take those places: no two that change order read each
    // other, as either could be reading the old value or the new.
    private static bool CanPlace(List<HlslTreeNode[]> groups, List<int> places, List<HlslTreeNode[]> sorted)
    {
        List<HlslTreeNode[]> moved = [.. groups];
        for (int i = 0; i < places.Count; i++)
        {
            moved[places[i]] = sorted[i];
        }
        var before = new Dictionary<HlslTreeNode[], int>(ReferenceEqualityComparer.Instance);
        for (int i = 0; i < groups.Count; i++)
        {
            before.TryAdd(groups[i], i);
        }
        var reads = moved.Select(GroupReads).ToList();
        var variables = moved.Select(GroupVariables).ToList();
        for (int i = 0; i < moved.Count; i++)
        {
            for (int j = i + 1; j < moved.Count; j++)
            {
                if (before[moved[i]] > before[moved[j]]
                    && (reads[i].Overlaps(variables[j]) || reads[j].Overlaps(variables[i])
                        || variables[i].Overlaps(variables[j])))
                {
                    return false;
                }
            }
        }
        return true;
    }

    /// <summary>
    /// A loop's entry values, apart where the loop updates them apart. fxc puts a
    /// loop's sum and its count in one register or two as it likes, and the lanes
    /// of one register became one variable, so loop_continue_acc came back as
    /// `float4 t1 = 0;` one round and `float3 t1 = 0; float t2 = 0;` the next.
    /// Lanes stay together where the same statements update them (fxc may still
    /// write them with an instruction each), or where one instruction updates them.
    /// </summary>
    private IEnumerable<HlslTreeNode[]> SplitByLoopUpdates(HlslTreeNode[] group)
    {
        // A variable declared already keeps its lanes.
        if (group.Length < 2 || !group.All(node => node is TempAssignmentNode assignment
            && assignment.TempVariable.DeclarationIndex == null
            && assignment.TempVariable.Outputs.Any(reader => reader is PhiNode { IsLoopHeader: true })))
        {
            return [group];
        }
        _laneUpdates ??= LaneUpdates();
        var updates = group
            .Select(node => _laneUpdates.GetValueOrDefault(((TempAssignmentNode)node).TempVariable, []))
            .ToArray();
        int[] parent = [.. Enumerable.Range(0, group.Length)];
        int Find(int i) => parent[i] == i ? i : parent[i] = Find(parent[i]);
        for (int i = 0; i < group.Length; i++)
        {
            for (int j = i + 1; j < group.Length; j++)
            {
                // Nothing carried to the next pass updates either: nothing tells
                // them apart.
                bool neitherUpdated = updates[i].Count == 0 && updates[j].Count == 0;
                bool sharedInstruction = updates[i].Any(a => updates[j].Any(b => a.Statement == b.Statement
                    && HlslTreeNode.IsSameInstruction(Instructed(a.Value), Instructed(b.Value))));
                // Or the same statements by the same operation, as fxc writes a
                // vector a lane at a time (four dp4s transforming a position). A
                // parallax march's height (a sample), depth (an add) and position
                // (a subtract) are three variables, whatever register holds them.
                // Not two selects on one condition each keeping its own variable on
                // the other side: an if/else fxc flattened, each side setting a
                // different one (`if (c) lo = mid + 1; else hi = mid;`).
                TempVariableNode laneI = ((TempAssignmentNode)group[i]).TempVariable;
                TempVariableNode laneJ = ((TempAssignmentNode)group[j]).TempVariable;
                bool sameOperations = updates[i].Count == updates[j].Count
                    && laneI.IsInteger == laneJ.IsInteger && laneI.IsUnsigned == laneJ.IsUnsigned
                    && updates[i].Zip(updates[j]).All(pair => pair.First.Statement == pair.Second.Statement
                        && OperationShape(pair.First.Value) == OperationShape(pair.Second.Value)
                        && !AreCrossedSelects(pair.First.Value, laneI, pair.Second.Value, laneJ));
                if (neitherUpdated || sharedInstruction || sameOperations)
                {
                    parent[Find(j)] = Find(i);
                }
            }
        }
        return Enumerable.Range(0, group.Length)
            .GroupBy(Find)
            .Select(lanes => lanes.Select(i => group[i]).ToArray());
    }

    // The instruction's own node under the moves and _pp half conversions the
    // parser wraps around it.
    private static HlslTreeNode Instructed(HlslTreeNode node)
    {
        while (node is MoveOperation || node is ConvertOperation { TargetType: "half", SourceInstruction: 0 })
        {
            node = node.Inputs[0];
        }
        return node;
    }

    // An update's operation and its operands' kinds: an add of two variables is
    // not a mad's add of a product.
    private static string OperationShape(HlslTreeNode value)
    {
        HlslTreeNode node = Instructed(value);
        return node.GetType().Name + "(" + string.Join(",", node.Inputs.Select(input => Instructed(input).GetType().Name)) + ")";
    }

    // Two selects on one condition, each keeping its own variable on the other side.
    private static bool AreCrossedSelects(HlslTreeNode a, TempVariableNode aVariable,
        HlslTreeNode b, TempVariableNode bVariable)
    {
        if (Instructed(a) is not MoveConditionalOperation aSelect
            || Instructed(b) is not MoveConditionalOperation bSelect
            || !ReferenceEquals(Instructed(aSelect.Condition), Instructed(bSelect.Condition)))
        {
            return false;
        }
        bool Keeps(HlslTreeNode source, TempVariableNode variable) => ReferenceEquals(Instructed(source), variable);
        return Keeps(aSelect.Source2, aVariable) && Keeps(bSelect.Source1, bVariable)
            || Keeps(aSelect.Source1, aVariable) && Keeps(bSelect.Source2, bVariable);
    }

    // Per loop variable lane, the statements in its loop that assign it for the
    // next pass: not an if side ending in a break or return, which leaves.
    private Dictionary<HlslTreeNode, List<(int Statement, HlslTreeNode Value)>> LaneUpdates()
    {
        var updates = new Dictionary<HlslTreeNode, List<(int, HlslTreeNode)>>(ReferenceEqualityComparer.Instance);
        int position = 0;
        static bool EndsInExit(IList<IStatement> body) =>
            body.Count != 0 && body[^1] is BreakStatement { Comparison: null } or ReturnStatement { Comparison: null };
        void Visit(IList<IStatement> statements, HashSet<HlslTreeNode> loopLanes, bool exits = false)
        {
            foreach (IStatement statement in statements)
            {
                position++;
                switch (statement)
                {
                    case AssignmentStatement when exits:
                        break;
                    case AssignmentStatement:
                        foreach (TempAssignmentNode assignment in statement.Outputs.Values.OfType<TempAssignmentNode>()
                            .Where(assignment => loopLanes.Contains(assignment.TempVariable))
                            .Distinct(ReferenceEqualityComparer.Instance).Cast<TempAssignmentNode>())
                        {
                            if (!updates.TryGetValue(assignment.TempVariable, out List<(int, HlslTreeNode)> list))
                            {
                                updates[assignment.TempVariable] = list = [];
                            }
                            list.Add((position, assignment.Value));
                        }
                        break;
                    case IfStatement ifStatement:
                        Visit(ifStatement.TrueBody, loopLanes, exits || EndsInExit(ifStatement.TrueBody));
                        if (ifStatement.FalseBody != null)
                        {
                            Visit(ifStatement.FalseBody, loopLanes, exits || EndsInExit(ifStatement.FalseBody));
                        }
                        break;
                    case LoopStatement loop:
                        HashSet<HlslTreeNode> lanes = [.. loopLanes];
                        foreach (PhiNode phi in loop.Outputs.Values.OfType<PhiNode>())
                        {
                            HlslTreeNode entry = phi.PreLoopValue;
                            lanes.Add(entry is TempAssignmentNode assignment ? assignment.TempVariable : entry);
                        }
                        Visit(loop.Body, lanes);
                        break;
                    case SwitchStatement switchStatement:
                        foreach (SwitchCase switchCase in switchStatement.Cases)
                        {
                            Visit(switchCase.Body, loopLanes);
                        }
                        break;
                }
            }
        }
        Visit(_functionStatements, HlslTreeNode.NewNodeSet());
        return updates;
    }

    private Dictionary<HlslTreeNode, List<(int Statement, HlslTreeNode Value)>> _laneUpdates;

    private static HashSet<HlslTreeNode> GroupVariables(HlslTreeNode[] group)
    {
        HashSet<HlslTreeNode> variables = HlslTreeNode.NewNodeSet();
        foreach (TempAssignmentNode assignment in group.OfType<TempAssignmentNode>())
        {
            variables.Add(assignment);
            variables.Add(assignment.TempVariable);
        }
        return variables;
    }

    private static HashSet<HlslTreeNode> GroupReads(HlslTreeNode[] group)
    {
        return ReadsOf(group.Select(node => node is TempAssignmentNode own ? own.Value : node));
    }

    private int FirstReadAfterCurrent(HashSet<HlslTreeNode> variables)
    {
        if (_statementOrder == null)
        {
            _statementOrder = [];
            new StatementVisitor(_functionStatements).Visit(_statementOrder.Add);
        }
        int position = _statementOrder.FindIndex(s => ReferenceEquals(s, _currentStatement));
        if (position < 0)
        {
            return int.MaxValue;
        }
        for (int k = position + 1; k < _statementOrder.Count; k++)
        {
            if (!_statementReads.TryGetValue(_statementOrder[k], out HashSet<HlslTreeNode> reads))
            {
                _statementReads[_statementOrder[k]] = reads = StatementReads(_statementOrder[k]);
            }
            // A loop header reads every value it is entered with; its body tells them apart.
            if (_statementOrder[k] is not LoopStatement && reads.Overlaps(variables))
            {
                return k;
            }
        }
        return int.MaxValue;
    }

    // The variables and assignments a statement reads; its own assignments' values
    // are walked into.
    private static HashSet<HlslTreeNode> StatementReads(IStatement statement)
    {
        IEnumerable<HlslTreeNode> written = statement.Outputs
            .Where(o => !(statement.Inputs.TryGetValue(o.Key, out HlslTreeNode input) && ReferenceEquals(input, o.Value)))
            .Select(o => o.Value);
        return ReadsOf(statement.HeldNodes.Concat(written)
            .Select(root => root is TempAssignmentNode own ? own.Value : root));
    }

    // The variables and assignments the roots read, not walking into them.
    private static HashSet<HlslTreeNode> ReadsOf(IEnumerable<HlslTreeNode> roots)
    {
        HashSet<HlslTreeNode> reads = HlslTreeNode.NewNodeSet();
        HashSet<HlslTreeNode> seen = HlslTreeNode.NewNodeSet();
        var pending = new Stack<HlslTreeNode>();
        foreach (HlslTreeNode root in roots.Where(root => root != null))
        {
            pending.Push(root);
        }
        while (pending.Count != 0)
        {
            HlslTreeNode node = pending.Pop();
            if (!seen.Add(node))
            {
                continue;
            }
            if (node is TempVariableNode or TempAssignmentNode)
            {
                reads.Add(node);
                if (node is TempAssignmentNode assignment)
                {
                    reads.Add(assignment.TempVariable);
                }
                continue;
            }
            foreach (HlslTreeNode input in HlslTreeNode.TraversableInputs(node))
            {
                pending.Push(input);
            }
        }
        return reads;
    }

    // A value's shape, the same whichever way round fxc put its operands and
    // however its variables are numbered.
    private ulong Shape(HlslTreeNode node)
    {
        if (_shapes.TryGetValue(node, out ulong known))
        {
            return known;
        }
        _shapes[node] = 0;
        ulong shape = Fnv(node.GetType().Name);
        switch (node)
        {
            case ConstantNode constant:
                shape = (shape ^ Fnv(constant.ToString())) * 1099511628211UL;
                break;
            case RegisterInputNode register:
                shape = (shape ^ Fnv(register.RegisterComponentKey.ToString())) * 1099511628211UL;
                break;
            case TempVariableNode or TempAssignmentNode:
                break;
            default:
                // Added, so the operands' order does not matter.
                ulong inputs = 0;
                foreach (HlslTreeNode input in HlslTreeNode.TraversableInputs(node))
                {
                    inputs += Shape(input);
                }
                shape = (shape ^ inputs) * 1099511628211UL;
                break;
        }
        _shapes[node] = shape;
        return shape;
    }

    private static ulong Fnv(string text)
    {
        ulong hash = 14695981039346656037UL;
        foreach (char c in text)
        {
            hash = (hash ^ c) * 1099511628211UL;
        }
        return hash;
    }

    // Compiles an assignment group, declaring the variable where nothing else does.
    private string CompileAssignment(HlslTreeNode[] group)
    {
        ReadNamedStructures(group);
        MarkPartialPrecision(group);
        MarkMinimumPrecision(group);
        // Lanes declared here may share the group with lanes nothing declares.
        if (group.Any(node => node is TempAssignmentNode { IsReassignment: true })
            && group.All(node => node is TempAssignmentNode assignment
                && !_declaredVariables.Contains(assignment.TempVariable)
                && (!assignment.IsReassignment || !_everDeclaredVariables.Contains(assignment.TempVariable))))
        {
            foreach (TempAssignmentNode assignment in group.Cast<TempAssignmentNode>())
            {
                assignment.IsReassignment = false;
                _everDeclaredVariables.Add(assignment.TempVariable);
            }
        }
        // Declared above this block or under this name already: a reassignment.
        if (group[0] is TempAssignmentNode { IsReassignment: false } declaredAbove
            && (_declaredVariables.Contains(declaredAbove.TempVariable)
                || (declaredAbove.TempVariable.DeclarationIndex is int declaredIndex
                    && _declaredIndices.Contains(declaredIndex))))
        {
            foreach (TempAssignmentNode assignment in group.Cast<TempAssignmentNode>())
            {
                assignment.IsReassignment = true;
            }
        }
        // A variable assigned a part at a time is declared once, whole, then each
        // part assigned by mask. Not out-parameter calls, which fill it at once.
        if (group[0] is TempAssignmentNode { IsReassignment: false } first
            && first.Value is not ConsumeNode and not ResourceInfoNode and not DoubleBitsNode
            && first.TempVariable.VariableSize is int size && group.Length < size)
        {
            string type = first.TempVariable.Qualifier + first.TempVariable.TypeName;
            // Compiling the variable is what numbers it.
            _compiler.Compile(group.Select(node => ((TempAssignmentNode)node).TempVariable));
            WriteLine($"{type}{size} {_registers.TemporaryPrefix}{first.TempVariable.DeclarationIndex};");
            _declaredIndices.Add(first.TempVariable.DeclarationIndex.Value);
            foreach (TempAssignmentNode assignment in group.Cast<TempAssignmentNode>())
            {
                assignment.IsReassignment = true;
                _declaredVariables.Add(assignment.TempVariable);
            }
            MarkPartsReassigned(first.TempVariable);
        }
        string compiled = _compiler.Compile(group);
        if (group[0] is TempAssignmentNode { IsReassignment: false, TempVariable.DeclarationIndex: int declared })
        {
            _declaredIndices.Add(declared);
            // A register nothing wrote before an if writes it, as the source's
            // unset local: declared alone, or fxc writes the zero on the other path.
            if (group.All(node => node is TempAssignmentNode { Value: ConstantNode { IsUnwritten: true } })
                && compiled.IndexOf(" = ", StringComparison.Ordinal) is int equals and > 0)
            {
                compiled = compiled[..equals] + ";";
            }
        }
        RecordNamedStructures(group);
        return compiled;
    }

    // The value a variable is assigned where one assignment in the function makes it.
    private HlslTreeNode SingleAssignedValue(TempVariableNode variable)
    {
        var assignments = HlslTreeNode.NewNodeSet();
        new StatementVisitor(_functionStatements).Visit(statement =>
        {
            foreach (TempAssignmentNode assignment in statement.Outputs.Values.OfType<TempAssignmentNode>())
            {
                if (ReferenceEquals(assignment.TempVariable, variable))
                {
                    assignments.Add(assignment);
                }
            }
        });
        return assignments.Count == 1 ? ((TempAssignmentNode)assignments.First()).Value : null;
    }

    // Other parts of a variable declared whole become reassignments everywhere.
    private void MarkPartsReassigned(TempVariableNode declared)
    {
        new StatementVisitor(_functionStatements).Visit(statement =>
        {
            foreach (TempAssignmentNode assignment in statement.Outputs.Values.OfType<TempAssignmentNode>())
            {
                if (assignment.TempVariable.DeclarationIndex == declared.DeclarationIndex
                    && !ReferenceEquals(assignment.TempVariable, declared))
                {
                    assignment.IsReassignment = true;
                    _declaredVariables.Add(assignment.TempVariable);
                }
            }
        });
    }

    // The loop counters each open block declares: a for's counter belongs to the
    // block around it, so a later loop in that block or within it takes another name.
    private readonly Stack<HashSet<string>> _blockCounters = new();

    private void WriteStatements(IList<IStatement> statements)
    {
        _blockCounters.Push([]);
        var namedStructures = SaveNamedStructures();
        if (statements.Count != 0 && statements.All(_topLevelStatements.Contains))
        {
            PlanModifiedElements(statements);
        }
        try
        {
            for (int k = 0; k < statements.Count; k++)
            {
                if (k + 1 < statements.Count
                    && statements[k] is IfStatement first && statements[k + 1] is IfStatement second
                    && IsOppositeWithElse(first, second))
                {
                    _oppositeToJoin = second;
                    WriteStatement(first);
                    k++;
                    continue;
                }
                if (_elementDeclarations.TryGetValue(statements[k], out ModifiedElement declared))
                {
                    DeclareModifiedElement(declared, statements);
                }
                if (_elementStores.TryGetValue(statements[k], out ModifiedElement stored))
                {
                    WriteModifiedElementStore(stored, k);
                    continue;
                }
                if (WholeElementStore(statements, k) is var (count, line))
                {
                    WriteLine(line);
                    k += count - 1;
                    continue;
                }
                WriteStatement(statements[k]);
            }
        }
        finally
        {
            _blockCounters.Pop();
            RestoreNamedStructures(namedStructures);
        }
    }

    /// <summary>
    /// Consecutive stores that write a struct variable whole into one element, a
    /// dword each, as one assignment: `dst[i] = t0;`, not a line per member.
    /// </summary>
    private (int Count, string Line)? WholeElementStore(IList<IStatement> statements, int start)
    {
        if (statements[start] is not StoreStructuredStatement
            {
                IsRaw: false, IsGroupShared: false, VectorLane: < 0,
                Destination: RegisterInputNode { RegisterComponentKey.RegisterKey: RegisterKey key },
            } first
            || _registers.IsDwordAddressedThreadGroupSharedMemory(key)
            || _registers.FindStructuredBuffer(key) is not ResourceDefinition buffer
            || buffer.ElementType?.MemberInfo is not { Count: > 0 })
        {
            return null;
        }
        int words = _registers.GetStructuredElementWords(key);
        var values = new HlslTreeNode[words];
        int count = 0;
        for (int k = start; k < statements.Count && values.Any(v => v == null); k++, count++)
        {
            if (statements[k] is not StoreStructuredStatement
                {
                    IsRaw: false, IsGroupShared: false, VectorLane: < 0,
                    Destination: RegisterInputNode { RegisterComponentKey.RegisterKey: RegisterKey storeKey },
                    ByteOffset: null or ConstantNode,
                } store
                || !storeKey.Equals(key)
                || !NodeGrouper.SameResourceIndex((RegisterInputNode)store.Destination,
                    (RegisterInputNode)first.Destination)
                || !NodeGrouper.AreNodesEquivalent(Reduce(store.Address), Reduce(first.Address)))
            {
                return null;
            }
            for (int i = 0; i < store.Values.Length; i++)
            {
                int dword = store.ElementByteOffset / 4 + store.Components[i];
                if (dword >= words || values[dword] != null)
                {
                    return null;
                }
                values[dword] = Reduce(store.Values[i]);
            }
        }
        if (values.Any(v => v == null)
            || values[0] is not TempVariableNode { StructuredElementOf: RegisterKey source, DeclarationIndex: int number } whole
            || whole.VariableSize != words
            || values.Select((v, i) => v is TempVariableNode lane && lane.DeclarationIndex == number
                && lane.ComponentIndex == i).Any(alike => !alike)
            || _registers.FindStructuredBuffer(source) is not ResourceDefinition sourceBuffer
            || GetStructuredElementTypeName(sourceBuffer) != GetStructuredElementTypeName(buffer))
        {
            return null;
        }
        return (count, $"{DestinationName(first.Destination)}[{_compiler.CompileAsInteger([Reduce(first.Address)])}]"
            + $" = {_registers.TemporaryPrefix}{number};");
    }

    // The if written next takes this one's sides: see IsOppositeWithElse.
    private IfStatement _oppositeToJoin;

    /// <summary>
    /// Whether `if (c) {A}` followed by `if (!c) {B} else {C}` is `if (c) {A C}
    /// else {B}`: fxc's `if_nz c ... endif` then `if_z c ... else ... endif`, a
    /// value set on one side read in the other if's else. Written as two ifs, fxc
    /// tests c again; as one, it is the original's flow and two instructions
    /// fewer. Only where A assigns nothing c reads, and neither touches memory,
    /// whose loads are named per statement.
    /// </summary>
    private static bool IsOppositeWithElse(IfStatement first, IfStatement second)
    {
        if (first.FalseBody != null || first.TrueBody.Count == 0
            || second.FalseBody is not { Count: > 0 } || second.TrueBody.Count == 0
            || first.Comparison is not [ComparisonNode test]
            || second.Comparison is not [ComparisonNode otherTest]
            || test.Inverted() is not ComparisonNode inverse
            || !IsSameComparison(inverse, otherTest))
        {
            return false;
        }
        var assigned = HlslTreeNode.NewNodeSet();
        bool touchesMemory = false;
        new StatementVisitor([first, second]).Visit(statement =>
        {
            touchesMemory |= statement is StoreStructuredStatement or StoreTypedStatement or AtomicStatement
                or SyncStatement or IndexableTempStoreStatement or BufferAppendStatement or CounterCallStatement
                or ReturnStatement or BreakStatement or ContinueStatement or DiscardStatement or ClipStatement
                or AppendStatement or RestartStripStatement;
        });
        new StatementVisitor([.. first.TrueBody]).Visit(statement =>
        {
            // Not what it carries through from before.
            foreach ((RegisterComponentKey key, HlslTreeNode value) in statement.Outputs)
            {
                if (value is TempAssignmentNode assignment
                    && !(statement.Inputs.TryGetValue(key, out HlslTreeNode input) && ReferenceEquals(input, value)))
                {
                    assigned.Add(assignment.TempVariable);
                }
            }
        });
        return !touchesMemory && !Reachable([test]).Any(assigned.Contains);
    }

    private IStatement _currentStatement;

    private HashSet<RegisterKey> _memoryWrittenAnywhere;

    // The UAVs and groupshared memory any statement of the function writes.
    private HashSet<RegisterKey> MemoryWrittenAnywhere()
    {
        if (_memoryWrittenAnywhere != null)
        {
            return _memoryWrittenAnywhere;
        }
        _memoryWrittenAnywhere = [];
        new StatementVisitor(_functionStatements).Visit(statement =>
        {
            HlslTreeNode destination = statement switch
            {
                StoreStructuredStatement store => store.Destination,
                StoreTypedStatement store => store.Destination,
                AtomicStatement atomic => atomic.Destination,
                _ => null,
            };
            if (destination is RegisterInputNode memory)
            {
                _memoryWrittenAnywhere.Add(memory.RegisterComponentKey.RegisterKey);
            }
        });
        return _memoryWrittenAnywhere;
    }

    /// <summary>
    /// Before a store or atomic, or a block holding one, names the loads of the same
    /// memory made earlier and read only after it: written out where they are read,
    /// they would see the stored value.
    /// </summary>
    private void NameLoadsOverwrittenBy(IStatement statement)
    {
        // Each memory written, by its first write.
        var writes = new Dictionary<RegisterKey, int>();
        List<IStatement> within = [statement];
        if (statement is IfStatement or LoopStatement or SwitchStatement)
        {
            new StatementVisitor([statement]).Visit(within.Add);
        }
        foreach (IStatement inner in within)
        {
            (HlslTreeNode destination, int written) = inner switch
            {
                StoreStructuredStatement store => (store.Destination, store.SourceInstruction),
                StoreTypedStatement store => (store.Destination, store.SourceInstruction),
                AtomicStatement atomic => (atomic.Destination, atomic.SourceInstruction),
                _ => (null, 0),
            };
            if (destination is RegisterInputNode memory && written != 0)
            {
                RegisterKey key = memory.RegisterComponentKey.RegisterKey;
                writes[key] = writes.TryGetValue(key, out int first) ? Math.Min(first, written) : written;
            }
            // Past a barrier, another thread's write to any memory the shader
            // writes may be seen: a load before it is named before it.
            else if (inner is SyncStatement { SourceInstruction: not 0 } sync)
            {
                foreach (RegisterKey key in MemoryWrittenAnywhere())
                {
                    writes[key] = writes.TryGetValue(key, out int first)
                        ? Math.Min(first, sync.SourceInstruction)
                        : sync.SourceInstruction;
                }
            }
        }
        if (writes.Count == 0)
        {
            return;
        }
        List<IStatement> order = [];
        new StatementVisitor(_functionStatements).Visit(order.Add);
        // After the statement and everything inside it.
        int position = order.FindIndex(s => ReferenceEquals(s, statement)) + within.Distinct().Count() - 1;
        var roots = new List<HlslTreeNode>();
        foreach (IStatement later in order.Skip(position + 1))
        {
            roots.AddRange(later.HeldNodes);
            // What it writes, not what it carries.
            roots.AddRange(later.Outputs
                .Where(o => !(later.Inputs.TryGetValue(o.Key, out HlslTreeNode input) && ReferenceEquals(input, o.Value)))
                .Select(o => o.Value));
        }
        var loads = new List<HlslTreeNode>();
        var readers = new List<HlslTreeNode>();
        // Each node walked, by the walked nodes that read it.
        var parents = new Dictionary<HlslTreeNode, HashSet<HlslTreeNode>>(ReferenceEqualityComparer.Instance);
        var seen = HlslTreeNode.NewNodeSet();
        var pending = new Stack<HlslTreeNode>(roots.Where(root => root != null));
        while (pending.Count != 0)
        {
            HlslTreeNode node = pending.Pop();
            if (!seen.Add(node) || node is TempVariableNode)
            {
                continue;
            }
            HlslTreeNode loaded = (node as LoadStructuredNode)?.Value ?? (node as ResourceLoadNode)?.Inputs[0];
            if (loaded is RegisterInputNode resource
                && writes.TryGetValue(resource.RegisterComponentKey.RegisterKey, out int instruction)
                && node.SourceInstruction != 0 && node.SourceInstruction < instruction)
            {
                loads.Add(node);
                continue;
            }
            readers.Add(node);
            foreach (HlslTreeNode input in node.Inputs)
            {
                if (!parents.TryGetValue(input, out HashSet<HlslTreeNode> readBy))
                {
                    parents[input] = readBy = HlslTreeNode.NewNodeSet();
                }
                readBy.Add(node);
                pending.Push(input);
            }
        }
        // A load read by one operation, itself made before the first write and read
        // once, is named as that operation: the select of two loads before a barrier
        // is one variable, not one per load.
        int firstWrite = writes.Values.Min();
        HashSet<HlslTreeNode> held = HlslTreeNode.NewNodeSet();
        held.UnionWith(roots.Where(root => root != null));
        HlslTreeNode Named(HlslTreeNode load)
        {
            HlslTreeNode node = load;
            while (!held.Contains(node)
                && parents.TryGetValue(node, out HashSet<HlslTreeNode> readBy) && readBy.Count == 1
                // Not where this statement reads it too: named as the later reader,
                // the load is written twice, once here and once in the name.
                && node.Outputs.All(readBy.Contains)
                && readBy.Single() is { SourceInstruction: not 0 } reader
                and not (LoadStructuredNode or ResourceLoadNode or TempVariableNode or RegisterInputNode)
                && reader.SourceInstruction < firstWrite)
            {
                node = reader;
            }
            return node;
        }
        HlslTreeNode[] named = [.. loads.Select(Named).Distinct(ReferenceEqualityComparer.Instance).Cast<HlslTreeNode>()];
        // In the original's order: found by the walk, `count` went first and fxc
        // loaded it with the vector beside it, a move more.
        foreach (IGrouping<int, HlslTreeNode> load in named.GroupBy(node => node.SourceInstruction).OrderBy(load => load.Key))
        {
            NameLanesAhead([.. load.OrderBy(node => node.SourceComponent)], readers, order.Skip(position + 1));
        }
    }

    // Names lanes for statements still to be written, here: each reader walked and
    // each statement's held nodes and registers read the variables instead.
    private void NameLanesAhead(HlslTreeNode[] lanes, List<HlslTreeNode> readers, IEnumerable<IStatement> statements)
    {
        lanes = InLoadOrder(lanes);
        TempVariableNode[] variables = CreateTempVariables(lanes);
        // Later statements' nodes are as parsed: a lane named as its reader can be a
        // raw `mad`, which only reduced is something to write.
        HlslTreeNode[] group = [.. lanes.Select((node, i) =>
        {
            HlslTreeNode value = Reduce(node);
            if (ReferenceEquals(value, node))
            {
                return (HlslTreeNode)NameSubexpression(node, variables[i]);
            }
            Rewire(node, variables[i]);
            return new TempAssignmentNode(variables[i], value);
        })];
        // By the inputs walked, not the loads' reader lists, which the finalizer
        // may have cleared.
        foreach (HlslTreeNode reader in readers)
        {
            for (int i = 0; i < reader.Inputs.Count; i++)
            {
                int lane = Array.FindIndex(lanes, l => ReferenceEquals(l, reader.Inputs[i]));
                if (lane >= 0)
                {
                    reader.Inputs[i] = variables[lane];
                    variables[lane].Outputs.Add(reader);
                }
            }
        }
        foreach (IStatement later in statements)
        {
            for (int i = 0; i < lanes.Length; i++)
            {
                later.ReplaceHeldNode(lanes[i], variables[i]);
                foreach (var map in new[] { later.Outputs, later.Inputs })
                {
                    foreach (var key in map.Where(o => ReferenceEquals(o.Value, lanes[i])).Select(o => o.Key).ToList())
                    {
                        map[key] = variables[i];
                    }
                }
            }
        }
        WriteLine(CompileAssignment(group));
    }

    /// <summary>
    /// Names a structured load's lanes together where they are read apart: one this
    /// statement reads and a later one too, beside lanes only later statements
    /// read. Named one statement at a time, the later lanes would be declared after
    /// values computed in between, and fxc would load them apart
    /// (`float t0 = ps[i].life; ... float3 t3 = ps[i].pos;` is two loads).
    /// </summary>
    private void NameLoadLanesTogether(IStatement statement)
    {
        if (statement is not (AssignmentStatement or StoreStructuredStatement or StoreTypedStatement))
        {
            return;
        }
        List<IStatement> order = [];
        new StatementVisitor(_functionStatements).Visit(order.Add);
        int position = order.FindIndex(s => ReferenceEquals(s, statement));
        if (position < 0)
        {
            return;
        }
        static IEnumerable<HlslTreeNode> Roots(IStatement s) => s.HeldNodes
            .Concat(s.Outputs
                .Where(o => !(s.Inputs.TryGetValue(o.Key, out HlslTreeNode input) && ReferenceEquals(input, o.Value)))
                .Select(o => o.Value))
            .Where(root => root != null);
        // The unnamed loads each side reads, and the nodes that read them.
        (HashSet<HlslTreeNode> Loads, List<HlslTreeNode> Readers) Walk(IEnumerable<HlslTreeNode> roots)
        {
            HashSet<HlslTreeNode> found = HlslTreeNode.NewNodeSet();
            var readers = new List<HlslTreeNode>();
            var seen = HlslTreeNode.NewNodeSet();
            var pending = new Stack<HlslTreeNode>(roots);
            while (pending.Count != 0)
            {
                HlslTreeNode node = pending.Pop();
                if (!seen.Add(node) || node is TempVariableNode)
                {
                    continue;
                }
                if (node is LoadStructuredNode && node.SourceInstruction != 0)
                {
                    found.Add(node);
                    continue;
                }
                readers.Add(node);
                foreach (HlslTreeNode input in node.Inputs)
                {
                    pending.Push(input);
                }
            }
            return (found, readers);
        }
        (HashSet<HlslTreeNode> here, List<HlslTreeNode> hereReaders) = Walk(Roots(statement));
        if (here.Count == 0)
        {
            return;
        }
        (HashSet<HlslTreeNode> later, List<HlslTreeNode> laterReaders) = Walk(order.Skip(position + 1).SelectMany(Roots));
        foreach (IGrouping<int, HlslTreeNode> load in later.GroupBy(node => node.SourceInstruction))
        {
            HlslTreeNode[] lanes = [.. load
                .Where(node => !node.Outputs.Any(reader => reader is TempAssignmentNode))
                .OrderBy(node => node.SourceComponent)];
            // Read whole here as well as later, it is named here too: else the later
            // statement names it and this one loads it again (integer_store_bits).
            // Nor ahead of a variable its address reads that is not declared yet:
            // the statement assigns it after this line (`particles[t1].xyz` above
            // `uint t1 = id.x * 2`).
            if (lanes.Length < 2
                || !lanes.Any(here.Contains)
                || Reachable(lanes).Any(node => node is TempVariableNode { DeclarationIndex: null }))
            {
                continue;
            }
            // One variable per run that reads as one member, not a constructor
            // joining them: `float3 t0 = ps[i].pos; float t1 = ps[i].life;`.
            List<HlslTreeNode> run = [lanes[0]];
            List<HlslTreeNode[]> runs = [];
            foreach (HlslTreeNode lane in lanes.Skip(1))
            {
                string joined = _compiler.Measure([[.. run, lane]]).Recording[^1].Text;
                if (System.Text.RegularExpressions.Regex.IsMatch(joined, @"^(float|int|uint|half|double|bool|min16\w+)[234]\("))
                {
                    runs.Add([.. run]);
                    run = [];
                }
                run.Add(lane);
            }
            runs.Add([.. run]);
            foreach (HlslTreeNode[] lanesOfRun in runs)
            {
                NameLanesAhead(lanesOfRun, [.. hereReaders, .. laterReaders], order.Skip(position));
            }
        }
    }

    /// <summary>
    /// A sample this statement names in part takes the lanes later statements read
    /// of it as they were fetched: `float4 t0 = tex2D(t, uv); clip(t0.w - k);`,
    /// not `float3 t0 = tex2D(t, uv).xyz; clip(tex2D(t, uv).w - k);`. fxc merges
    /// the two fetches either way, so this costs nothing.
    /// </summary>
    private void NameSampleLanesReadLater(IStatement statement)
    {
        if (statement is not AssignmentStatement || !_topLevelStatements.Contains(statement))
        {
            return;
        }
        List<(RegisterComponentKey Key, TempAssignmentNode Assignment)> fresh = [.. statement.Outputs
            .Where(o => o.Key.RegisterKey.IsTempRegister && o.Value is TempAssignmentNode
                && !(statement.Inputs.TryGetValue(o.Key, out HlslTreeNode input) && ReferenceEquals(input, o.Value)))
            .Select(o => (o.Key, (TempAssignmentNode)o.Value))];
        if (fresh.Count == 0 || fresh.Count >= 4
            || !fresh.All(f => f.Assignment.Value is TextureLoadOutputNode sample
                && sample.SourceInstruction != 0
                && sample.ComponentIndex == f.Key.ComponentIndex
                && HlslTreeNode.IsSameInstruction(sample, fresh[0].Assignment.Value)
                && f.Key.RegisterKey.Equals(fresh[0].Key.RegisterKey)
                && f.Assignment.TempVariable.WritingInstructions.Count <= 1
                && f.Assignment.TempVariable.DeclarationIndex == null))
        {
            return;
        }
        List<IStatement> order = [];
        new StatementVisitor(_functionStatements).Visit(order.Add);
        int position = order.FindIndex(s => ReferenceEquals(s, statement));
        if (position < 0)
        {
            return;
        }
        List<IStatement> later = [.. order.Skip(position + 1)];
        // The raw lanes of the same fetch the later statements read, and their readers.
        var lanes = new Dictionary<int, HlslTreeNode>();
        var readers = new List<HlslTreeNode>();
        var seen = HlslTreeNode.NewNodeSet();
        var pending = new Stack<HlslTreeNode>(later.SelectMany(l => l.HeldNodes
            .Concat(l.Outputs.Where(o => !(l.Inputs.TryGetValue(o.Key, out HlslTreeNode input) && ReferenceEquals(input, o.Value)))
                .Select(o => o.Value)))
            .Where(root => root != null));
        while (pending.Count != 0)
        {
            HlslTreeNode node = pending.Pop();
            if (!seen.Add(node) || node is TempVariableNode)
            {
                continue;
            }
            if (node is TextureLoadOutputNode sample && HlslTreeNode.IsSameInstruction(sample, fresh[0].Assignment.Value))
            {
                if (fresh.Any(f => f.Key.ComponentIndex == sample.ComponentIndex))
                {
                    return;
                }
                if (lanes.TryGetValue(sample.ComponentIndex, out HlslTreeNode other) && !ReferenceEquals(other, sample))
                {
                    return;
                }
                lanes[sample.ComponentIndex] = sample;
                continue;
            }
            readers.Add(node);
            foreach (HlslTreeNode input in node.Inputs)
            {
                pending.Push(input);
            }
        }
        RegisterKey register = fresh[0].Key.RegisterKey;
        if (lanes.Count == 0 || lanes.Keys.Any(lane => statement.Outputs.ContainsKey(new RegisterComponentKey(register, lane))))
        {
            return;
        }
        foreach ((int lane, HlslTreeNode sample) in lanes)
        {
            // Unlaid like the statement's own lanes: grouped by register when compiled.
            var variable = new TempVariableNode();
            ApplyValueTypes([variable], [sample]);
            variable.WritingInstructions.UnionWith(fresh[0].Assignment.TempVariable.WritingInstructions);
            foreach (HlslTreeNode reader in readers)
            {
                for (int i = 0; i < reader.Inputs.Count; i++)
                {
                    if (ReferenceEquals(reader.Inputs[i], sample))
                    {
                        reader.Inputs[i] = variable;
                        variable.Outputs.Add(reader);
                    }
                }
            }
            foreach (IStatement next in later)
            {
                next.ReplaceHeldNode(sample, variable);
                foreach (var map in new[] { next.Outputs, next.Inputs })
                {
                    foreach (var key in map.Where(o => ReferenceEquals(o.Value, sample)).Select(o => o.Key).ToList())
                    {
                        map[key] = variable;
                    }
                }
            }
            statement.Outputs[new RegisterComponentKey(register, lane)] = new TempAssignmentNode(variable, sample);
        }
    }

    /// <summary>
    /// Before an assignment, names what later statements read of the old value of a
    /// variable it reassigns (see AssignmentStatement.OldValueReadsAfter).
    /// </summary>
    private void NameOldValueReads(AssignmentStatement statement)
    {
        if (statement.OldValueReadsAfter.Count == 0)
        {
            return;
        }
        List<IStatement> order = [];
        new StatementVisitor(_functionStatements).Visit(order.Add);
        int position = order.FindIndex(s => ReferenceEquals(s, statement));
        List<IStatement> affected = [.. order.Skip(position)];
        // Templates may have rewritten a reader since the finalizer took it, or
        // folded it into the node reading it (a dp3's products into a dot).
        HashSet<HlslTreeNode> taken = HlslTreeNode.NewNodeSet();
        taken.UnionWith(statement.OldValueReadsAfter);
        List<HlslTreeNode> recorded = [.. statement.OldValueReadsAfter.Select(_templateMatcher.Current)
            .Concat(_templateMatcher.Replacements
                .Select(replacement => (Inputs: replacement.Key.Inputs.Where(taken.Contains).ToList(),
                    Result: _templateMatcher.Current(replacement.Value)))
                // Folded in: gone from the result, not kept inside it under a name.
                .Where(folded => folded.Inputs.Count != 0
                    && !Reachable([folded.Result]).Any(folded.Inputs.Contains))
                .Select(folded => folded.Result))];
        HashSet<HlslTreeNode> named = HlslTreeNode.NewNodeSet();
        foreach (HlslTreeNode node in recorded)
        {
            named.Add(node);
        }
        var readers = new List<HlslTreeNode>();
        HashSet<HlslTreeNode> reached = HlslTreeNode.NewNodeSet();
        var seen = HlslTreeNode.NewNodeSet();
        // The later statements first: only what they reach needs a name. What this
        // statement alone reads is written in its place, which may be after values it
        // computes itself.
        foreach (IStatement later in affected.Skip(1).Append(statement))
        {
            var roots = new List<HlslTreeNode>(later.HeldNodes);
            roots.AddRange(later.Outputs
                .Where(o => !(later.Inputs.TryGetValue(o.Key, out HlslTreeNode input) && ReferenceEquals(input, o.Value)))
                .Select(o => o.Value));
            var pending = new Stack<HlslTreeNode>(roots.Where(root => root != null));
            while (pending.Count != 0)
            {
                HlslTreeNode node = pending.Pop();
                if (named.Contains(node))
                {
                    if (!ReferenceEquals(later, statement))
                    {
                        reached.Add(node);
                    }
                    continue;
                }
                if (!seen.Add(node) || node is TempVariableNode)
                {
                    continue;
                }
                readers.Add(node);
                foreach (HlslTreeNode input in node.Inputs)
                {
                    pending.Push(input);
                }
            }
        }
        // A reader the later statements no longer reach (folded away) needs nothing.
        List<HlslTreeNode> reads = [.. recorded.Where(reached.Contains).Distinct(ReferenceEqualityComparer.Instance)
            .Cast<HlslTreeNode>()];
        // An instruction's lanes go together, as one vector.
        foreach (IGrouping<int, HlslTreeNode> instruction in reads
            .GroupBy(node => node.SourceInstruction == 0 ? -node.GetHashCode() - 1 : node.SourceInstruction))
        {
            HlslTreeNode[] lanes = [.. instruction.OrderBy(node => node.SourceComponent)];
            TempVariableNode[] variables = CreateTempVariables(lanes);
            HlslTreeNode[] group = [.. lanes.Select((node, i) => (HlslTreeNode)NameSubexpression(node, variables[i]))];
            foreach (HlslTreeNode reader in readers)
            {
                for (int i = 0; i < reader.Inputs.Count; i++)
                {
                    int lane = Array.FindIndex(lanes, l => ReferenceEquals(l, reader.Inputs[i]));
                    if (lane >= 0)
                    {
                        reader.Inputs[i] = variables[lane];
                        variables[lane].Outputs.Add(reader);
                    }
                }
            }
            foreach (IStatement later in affected)
            {
                for (int i = 0; i < lanes.Length; i++)
                {
                    later.ReplaceHeldNode(lanes[i], variables[i]);
                    foreach (var map in new[] { later.Outputs, later.Inputs })
                    {
                        foreach (var key in map.Where(o => ReferenceEquals(o.Value, lanes[i])).Select(o => o.Key).ToList())
                        {
                            map[key] = variables[i];
                        }
                    }
                }
            }
            WriteLine(CompileAssignment(group));
        }
    }

    private void WriteStatement(IStatement statement)
    {
        IStatement outerStatement = _currentStatement;
        _currentStatement = statement;
        try
        {
            WriteStatementOfKind(statement);
        }
        finally
        {
            _currentStatement = outerStatement;
        }
    }

    private void WriteStatementOfKind(IStatement statement)
    {
        NameLoadsOverwrittenBy(statement);
        NameLoadLanesTogether(statement);
        NameSampleLanesReadLater(statement);
        if (statement is AssignmentStatement)
        {
            NameSampleReadAgainLater(statement, statement.Outputs
                .Where(o => !(statement.Inputs.TryGetValue(o.Key, out HlslTreeNode input) && ReferenceEquals(input, o.Value)))
                .Select(o => o.Value is TempAssignmentNode assignment ? assignment.Value : o.Value));
        }
        if (statement is AssignmentStatement assignmentStatement)
        {
            NameOldValueReads(assignmentStatement);
            WriteAssignmentStatement(assignmentStatement);
        }
        else if (statement is BufferAppendStatement bufferAppend)
        {
            WriteBufferAppendStatement(bufferAppend);
        }
        else if (statement is StoreTypedStatement storeTyped)
        {
            WriteStoreTypedStatement(storeTyped);
        }
        else if (statement is StoreStructuredStatement storeStructured)
        {
            WriteStoreStructuredStatement(storeStructured);
        }
        else if (statement is IndexableTempStoreStatement indexableTempStore)
        {
            WriteIndexableTempStoreStatement(indexableTempStore);
        }
        else if (statement is AtomicStatement atomic)
        {
            WriteAtomicStatement(atomic);
        }
        else if (statement is CounterCallStatement counterCall)
        {
            WriteLine($"{_compiler.Compile(counterCall.Counter)};");
        }
        else if (statement is ClipStatement clip)
        {
            WriteClipStatement(clip);
        }
        else if (statement is AppendStatement append)
        {
            WriteLine($"{_registers.StreamParameterName(append.Stream)}"
                + $".Append({_registers.StreamVariableName(append.Stream)});");
        }
        else if (statement is RestartStripStatement restartStrip)
        {
            WriteLine($"{_registers.StreamParameterName(restartStrip.Stream)}.RestartStrip();");
        }
        else if (statement is SyncStatement sync)
        {
            WriteLine($"{sync.IntrinsicName}();");
        }
        else if (statement is LoopStatement loop)
        {
            WriteLoopStatement(loop);
        }
        else if (statement is BreakStatement breakStatement)
        {
            WriteBreakStatement(breakStatement);
        }
        else if (statement is DiscardStatement discardStatement)
        {
            WriteJumpStatement(discardStatement.Comparison, "discard");
        }
        else if (statement is ContinueStatement continueStatement)
        {
            WriteJumpStatement(continueStatement.Comparison, "continue");
        }
        else if (statement is IfStatement ifStatement)
        {
            _branchDepth++;
            try
            {
                WriteIfStatement(ifStatement);
            }
            finally
            {
                _branchDepth--;
            }
        }
        else if (statement is SwitchStatement switchStatement)
        {
            WriteSwitchStatement(switchStatement);
        }
        else if (statement is ReturnStatement returnStatement)
        {
            if (_linkageReturnRegister == null)
            {
                WriteReturnStatement(returnStatement);
            }
            else
            {
                WriteLinkageReturn(returnStatement);
            }
        }
        else
        {
            throw new NotImplementedException();
        }
    }

    // Registers the statement assigns, skipping the ones it merely carries forward.
    private void WriteStatementTempAssignments(IStatement statement)
    {
        foreach (var group in GetTempAssignmentGroups(statement))
        {
            WriteLine(CompileAssignment(group));
        }
    }

    // The statement first in an if's body, and the two variables its test found equal.
    private (IStatement Statement, TempVariableNode Left, TempVariableNode Right)? _equalOnEntry;

    private List<HlslTreeNode[]> GetTempAssignmentGroups(IStatement statement)
    {
        IDictionary<RegisterComponentKey, HlslTreeNode> tempComponents = statement.Outputs
                .Where(o => {
                    // Also outputs the finalizer gave a variable (assigned in if branches).
                    if (!o.Key.RegisterKey.IsTempRegister
                        && !(o.Key.RegisterKey.IsOutput && o.Value is TempAssignmentNode))
                    {
                        return false;
                    }
                    if (statement.Inputs.TryGetValue(o.Key, out var inputNode) && o.Value == inputNode)
                    {
                        return false;
                    }
                    // A variable the register merely holds (e.g. an atomic's old value).
                    if (o.Value is TempVariableNode)
                    {
                        return false;
                    }
                    // A loop condition written in the loop's header.
                    if (_unwrittenAssignments.Contains(o.Value))
                    {
                        return false;
                    }
                    // A copy of a value it was just tested equal to.
                    if (_equalOnEntry is var (entry, left, right) && ReferenceEquals(statement, entry)
                        && o.Value is TempAssignmentNode { IsReassignment: true } copy
                        && (ReferenceEquals(copy.TempVariable, left) && ReferenceEquals(copy.Value, right)
                            || ReferenceEquals(copy.TempVariable, right) && ReferenceEquals(copy.Value, left)))
                    {
                        return false;
                    }
                    // Nothing reads a temp after a return; one left unnamed has no assignment form.
                    if (statement is ReturnStatement && o.Value is not TempAssignmentNode)
                    {
                        return false;
                    }
                    return true;
                })
                .ToDictionary();
        return SplitStructMembers(MergeStructuredElements(GroupAssignments(tempComponents, _topLevelStatements.Contains(statement))));
    }

    /// <summary>
    /// Joins the groups that together declare one whole structured element, each
    /// lane written once, into one: `P t0 = src[i];`, though fxc loaded it into
    /// two registers. Its lanes become one variable, a lane per dword.
    /// </summary>
    private List<HlslTreeNode[]> MergeStructuredElements(List<HlslTreeNode[]> groups)
    {
        static bool IsCandidate(HlslTreeNode[] group) => group.All(node => node is TempAssignmentNode
            {
                IsReassignment: false,
                Value: LoadStructuredNode { IsRaw: false, IsGroupShared: false },
                TempVariable: { WritingInstructions.Count: 1, StructuredElementOf: null },
            });
        List<HlslTreeNode[]> candidates = [.. groups.Where(IsCandidate)];
        while (candidates.Count != 0)
        {
            var first = (LoadStructuredNode)((TempAssignmentNode)candidates[0][0]).Value;
            List<HlslTreeNode[]> parts = [.. candidates.Where(group => group.All(node =>
                ((TempAssignmentNode)node).Value is LoadStructuredNode load
                && load.Inputs[2] is RegisterInputNode
                && ((RegisterInputNode)load.Inputs[2]).RegisterComponentKey.RegisterKey.Equals(
                    ((RegisterInputNode)first.Inputs[2]).RegisterComponentKey.RegisterKey)
                && NodeGrouper.AreNodesEquivalent(load.Address, first.Address)))];
            candidates.RemoveAll(group => parts.Contains(group));
            // Its own lanes may disagree (two addresses): then it joins nothing.
            if (parts.Count == 0)
            {
                candidates.RemoveAt(0);
                continue;
            }
            List<TempAssignmentNode> lanes = [.. parts.SelectMany(group => group).Cast<TempAssignmentNode>()
                .OrderBy(lane => ((LoadStructuredNode)lane.Value).ElementByteOffset / 4
                    + ((IHasComponentIndex)lane.Value.Inputs[2]).ComponentIndex)];
            if (parts.Count < 2 && parts[0].Length < 2
                || _compiler.WholeStructuredElement([.. lanes.Select(lane => lane.Value)]) is not RegisterKey buffer)
            {
                continue;
            }
            TempVariableNode[] siblings = [.. lanes.Select(lane => lane.TempVariable)];
            // Numbered already as parts, it takes the first part's number.
            int? number = siblings.Select(sibling => sibling.DeclarationIndex).Where(n => n != null).Min();
            for (int i = 0; i < siblings.Length; i++)
            {
                siblings[i].DeclarationIndex = number;
                siblings[i].ComponentIndex = i;
                siblings[i].VariableSize = siblings.Length;
                siblings[i].Siblings = siblings;
            }
            int at = groups.IndexOf(parts[0]);
            groups.RemoveAll(group => parts.Contains(group));
            groups.Insert(at, [.. lanes]);
        }
        return groups;
    }

    private void WriteAssignmentStatement(AssignmentStatement assignmentStatement)
    {
        List<HlslTreeNode[]> tempGroups = GetTempAssignmentGroups(assignmentStatement);

        // With one output register there is no struct: the return writes the value.
        // A geometry shader still writes its struct, which it appends.
        if (!_registers.HasOutputStruct)
        {
            foreach (var group in tempGroups)
            {
                WriteLine(CompileAssignment(group));
            }
            return;
        }

        // Skip outputs carried forward unchanged, as for temps.
        var writtenOutputs = assignmentStatement.Outputs
            .Where(o => o.Key.RegisterKey.IsOutput)
            .Where(o => !(assignmentStatement.Inputs.TryGetValue(o.Key, out var inputNode)
                && o.Value == inputNode))
            // An element a loop over instances stored is its own value after it.
            .Where(o => !(o.Value is RegisterInputNode own && own.RegisterComponentKey.Equals(o.Key)))
            .ToList();
        Dictionary<RegisterComponentKey, HlslTreeNode[]> outputs =
            GroupComponents(writtenOutputs)
                .ToDictionary(r => r.Key, r => r.Value.Select(n => Reduce(n)).ToArray());
        Dictionary<RegisterComponentKey, int[]> outputComponents =
            GroupComponentMasks(writtenOutputs);

        // Subexpressions shared by outputs and temps are named here, as a return
        // does: a geometry shader writes its vertex here, never through a return.
        List<RegisterComponentKey> outputKeys = [.. outputs.Keys];
        List<HlslTreeNode[]> hoistRoots = [.. tempGroups, .. outputKeys.Select(key => outputs[key])];
        List<(HlslTreeNode[] Nodes, string Text)> hoisted = CompileSharedSubexpressions(hoistRoots);
        for (int i = 0; i < tempGroups.Count; i++)
        {
            tempGroups[i] = hoistRoots[i];
        }
        for (int i = 0; i < outputKeys.Count; i++)
        {
            outputs[outputKeys[i]] = hoistRoots[tempGroups.Count + i];
        }

        // Temps, outputs and hoisted subexpressions are sorted together: an output
        // reading a temp's new value goes after it, one reading the old value
        // before (recorded at lowering), and a hoist may read a temp declared here.
        var writes = new List<(HlslTreeNode[] Nodes, TempAssignmentNode[] Wants, Action Write)>();
        foreach (var (nodes, text) in hoisted)
        {
            writes.Add((nodes, [], () => WriteLine(text)));
        }
        foreach (var group in tempGroups)
        {
            writes.Add((group, [], () => WriteLine(CompileAssignment(group))));
        }
        foreach (var rootGroup in outputs.OrderBy(o => OutputOrder(o.Key)).ThenBy(o => o.Key.ComponentIndex))
        {
            RegisterDeclaration outputRegister = _registers.GetOutputDeclaration(rootGroup.Key);
            HlslTreeNode[] nodes = rootGroup.Value;
            TempAssignmentNode[] wants = [.. assignmentStatement.OutputDependsOnNewValueOf
                .Where(o => o.Key.RegisterKey.Equals(rootGroup.Key.RegisterKey))
                .SelectMany(o => o.Value)
                .Distinct()];
            // Outputs that are out parameters are named bare.
            string outputPrefix = _registers.NamesOutputsAsParameters
                ? ""
                : _registers.StreamVariableName((rootGroup.Key.RegisterKey as D3D10RegisterKey)?.Stream) + ".";
            // A partial write needs its mask: a scalar assigned to the member broadcasts.
            string componentMask = ComponentMask(outputComponents[rootGroup.Key], outputRegister);
            writes.Add((nodes, wants, () => WriteLine($"{outputPrefix}{RegisterState.OutputFieldName(outputRegister)}{componentMask} = {CompileOutput(rootGroup.Key, nodes)};")));
        }
        foreach (var write in TempAssignmentOrder.Sort(writes, w => w.Nodes, w => w.Wants))
        {
            write.Write();
        }
    }

    private void WriteBufferAppendStatement(BufferAppendStatement append)
    {
        if (append.IsSuperseded)
        {
            return;
        }
        if (append.Values.Any(value => value == null))
        {
            throw new NotImplementedException("An Append storing only part of the element.");
        }
        string destination = DestinationName(append.Destination);
        HlslTreeNode[] values = [.. append.Values.Select(Reduce)];
        List<HlslTreeNode[]> hoistRoots = [values];
        WriteSharedSubexpressions(hoistRoots);
        values = hoistRoots[0];
        RegisterKey appendKey = ((RegisterInputNode)append.Destination)
            .RegisterComponentKey.RegisterKey;
        // A struct element is built member by member, then appended: a float4 is
        // not the struct (X3017).
        ResourceDefinition appended = _registers.ResourceDefinitions?.FirstOrDefault(d =>
            d.ShaderInputType == D3DShaderInputType.UavAppendStructured && d.BindPoint == appendKey.Number);
        if (appended?.ElementType?.MemberInfo is { Count: > 0 })
        {
            // A struct variable appended whole is appended as it is: `alive.Append(t0)`.
            if (values is [TempVariableNode { StructuredElementOf: RegisterKey source } whole, ..]
                && whole.VariableSize == values.Length
                && values.Select((v, i) => v is TempVariableNode lane && lane.ComponentIndex == i
                    && lane.DeclarationIndex == whole.DeclarationIndex && lane.DeclarationIndex != null).All(x => x)
                && _registers.FindStructuredBuffer(source) is ResourceDefinition sourceBuffer
                && GetStructuredElementTypeName(sourceBuffer) == GetStructuredElementTypeName(appended))
            {
                WriteLine($"{destination}.Append({_registers.TemporaryPrefix}{whole.DeclarationIndex});");
                return;
            }
            TempVariableNode element = _compiler.CreateTempVariables(1)[0];
            string elementName = $"{_registers.TemporaryPrefix}{element.DeclarationIndex}";
            IList<(string Name, int[] Values)> runs = _registers.FindStructuredMemberRuns(
                appendKey, elementName, 0, [.. Enumerable.Range(0, values.Length)]);
            if (runs != null)
            {
                WriteLine($"{GetStructuredElementTypeName(appended)} {elementName};");
                foreach ((string name, int[] members) in runs)
                {
                    string memberValue = CompileStoredValue(
                        [.. members.Select(i => values[i])],
                        _registers.IsIntegerStructuredMember(appendKey, members[0] * 4));
                    WriteLine($"{name} = {memberValue};");
                }
                WriteLine($"{destination}.Append({elementName});");
                return;
            }
        }
        // Of a uint2 buffer, `uint2(id.x, slot)`: an int2 converts back, but reads
        // as another type than the buffer's.
        string value = CompileStoredValue(
            values, _registers.IsIntegerStructuredMember(appendKey, 0),
            _registers.IsUnsignedStructuredMember(appendKey, 0) == true);
        WriteLine($"{destination}.Append({value});");
    }

    // A store's or atomic's resource, an array's element picked at run time by its
    // index, which the statement holds, reduced as its other values are.
    private string DestinationName(HlslTreeNode destination)
    {
        if (destination is IndexedResourceNode indexed)
        {
            indexed.SetIndex(Reduce(indexed.Index));
        }
        return _compiler.ResourceName(_registers.GetRegisterName(
            ((RegisterInputNode)destination).RegisterComponentKey.RegisterKey), destination);
    }

    // `destination[coordinate] = value;`
    private void WriteStoreTypedStatement(StoreTypedStatement storeTyped)
    {
        string destination = DestinationName(storeTyped.Destination);
        HlslTreeNode[] coordinates = [.. storeTyped.Coordinates.Select(Reduce)];
        HlslTreeNode[] values = [.. storeTyped.Values.Select(Reduce)];
        // Taken back: naming may give a group a new array.
        List<HlslTreeNode[]> hoistRoots = [values, coordinates];
        WriteSharedSubexpressions(hoistRoots);
        values = hoistRoots[0];
        coordinates = hoistRoots[1];
        string coordinate = _compiler.CompileAsInteger(coordinates);
        RegisterKey typedKey = ((RegisterInputNode)storeTyped.Destination)
            .RegisterComponentKey.RegisterKey;
        ResourceDefinition typed = _registers.GetTextureDefinition(typedKey);
        // fxc writes all four; the view keeps only its own (an int2 buffer, two).
        if (typed?.ReturnComponents is int width and >= 1 && width < values.Length)
        {
            values = values[..width];
        }
        // `b[i] += v` for a read back of the element stored to.
        WriteStore($"{destination}[{coordinate}]", values, v => CompileStoredValue(v, typed?.IsIntegerReturnType,
            typed?.ResourceReturnType == D3DResourceReturnType.UInt));
    }

    /// <summary>
    /// The value a store writes. A store copies bits, so a float into integers
    /// goes in as asuint(f), not converted. Null means the destination type is unknown.
    /// </summary>
    /// <summary>
    /// An integer stored alone that is a float's bits or a mask, in hex: FLT_MAX's
    /// 0x7f7fffff starting a min. Only alone, as hex beside an int in an
    /// expression would make it a uint.
    /// </summary>
    private static string BitPatternLiteral(HlslTreeNode[] values)
    {
        return values is [ConstantNode { IntegerValue: int value }]
            && value > 0 && ConstantCompiler.IsBitPattern((uint)value)
            ? $"0x{value:x}"
            : null;
    }

    private string CompileStoredValue(HlslTreeNode[] values, bool? destinationHoldsIntegers,
        bool destinationUnsigned = false)
    {
        // A select of integers into floats: its bits. The type pass records nothing
        // for a select of variables, and as a float context it would convert its
        // arms (and compute an integer condition in floats).
        if (destinationHoldsIntegers == false && values.All(v => v is MoveConditionalOperation && SelectsIntegers(v)))
        {
            return $"asfloat({_compiler.CompileAsInteger(values)})";
        }
        if (destinationHoldsIntegers != false && BitPatternLiteral(values) is string bitPattern)
        {
            return bitPattern;
        }
        // A value with no recorded type is its declaration's: a read of an int4
        // table is integers, though no reader recorded it.
        if (values.All(v => ValueTypes.IsIntegerValue(v)
            ?? (v is RelativeAddressNode && _compiler.IsIntegerValued(v))))
        {
            // Into floats, integers go in as asfloat: a store copies bits, and fxc
            // would have converted with utof had the number been meant.
            return destinationHoldsIntegers == false && !values.All(v => v is ConstantNode)
                ? $"asfloat({_compiler.CompileAsInteger(values)})"
                : destinationUnsigned
                    ? _compiler.CompileAsInteger(values, unsigned: true)
                    : _compiler.CompileAsInteger(values);
        }
        // A literal into integers is its bits: as a float, a small integer's bits
        // are a denormal its literal loses.
        if (destinationHoldsIntegers == true && values.All(v => v is ConstantNode))
        {
            string[] bits = [.. values.Cast<ConstantNode>().Select(constant =>
                (constant.IntegerValue ?? BitConverter.SingleToInt32Bits(constant.Value))
                    .ToString(System.Globalization.CultureInfo.InvariantCulture))];
            return bits.Length == 1 ? bits[0] : $"int{bits.Length}({string.Join(", ", bits)})";
        }
        // asuint only where the graph says float; an unknown value is left as is.
        // Into floats the store is a float context, so bare bits are reinterpreted.
        // Into integers, an untyped select is compiled as an integer select.
        if (destinationHoldsIntegers == false && TryCompileMixedBits(values) is string mixed)
        {
            return mixed;
        }
        // A float variable with no recorded kind is as float as any.
        return destinationHoldsIntegers == true
            && values.Any(v => ValueTypes.IsIntegerValue(v) == false
                || (v is TempVariableNode { IsInteger: false } && ValueTypes.IsIntegerValue(v) == null))
            ? CompileRawStoredValue(values)
            : destinationHoldsIntegers == false
                ? _compiler.CompileAsFloat(values)
                : destinationHoldsIntegers == true && values.Any(v => v is MoveConditionalOperation)
                    ? _compiler.CompileAsInteger(values)
                    : _compiler.Compile(values);
    }

    /// <summary>
    /// Whether every arm of a select, through nested selects, is an integer: a
    /// variable by its declaration, a table read by its table's, a zero either
    /// way (its bits are the same; fxc may print it 0.000000).
    /// </summary>
    private bool SelectsIntegerArms(HlslTreeNode value) => value switch
    {
        MoveConditionalOperation select => SelectsIntegerArms(select.Source1) && SelectsIntegerArms(select.Source2),
        ConstantNode constant => constant.IntegerValue != null || constant.Value == 0,
        TempVariableNode variable => variable.IsInteger,
        RelativeAddressNode => _compiler.IsIntegerValued(value),
        _ => ValueTypes.IsIntegerValue(value) == true,
    };

    /// <summary>Whether every arm a select can give, through nested selects, is an integer.</summary>
    private bool SelectsIntegers(HlslTreeNode value) => value switch
    {
        MoveConditionalOperation select => SelectsIntegers(select.Source1) && SelectsIntegers(select.Source2),
        ConstantNode constant => constant.IntegerValue != null,
        _ => _compiler.IsIntegerValued(value) && !ValueTypes.IsReinterpretedAsFloat(value),
    };

    /// <summary>
    /// Floats beside integers, where a copy of bits goes into floats: each integer
    /// component is reinterpreted by itself, unless compiling as a float already
    /// reinterprets it. Null unless mixed.
    /// </summary>
    private string TryCompileMixedBits(HlslTreeNode[] values)
    {
        bool Unreinterpreted(HlslTreeNode v) => v is not ConstantNode
            && _compiler.IsIntegerValued(v) && !ValueTypes.IsReinterpretedAsFloat(v);
        if (values.Length < 2 || !values.Any(Unreinterpreted) || values.All(Unreinterpreted))
        {
            return null;
        }
        // In runs of one kind, so lanes of one instruction stay one expression.
        var parts = new List<string>();
        for (int start = 0; start < values.Length;)
        {
            bool reinterpret = Unreinterpreted(values[start]);
            int end = start + 1;
            while (end < values.Length && Unreinterpreted(values[end]) == reinterpret
                && (reinterpret || values[end] is not ConstantNode) && values[start] is not ConstantNode)
            {
                end++;
            }
            HlslTreeNode[] run = values[start..end];
            string compiled = reinterpret
                ? $"asfloat({_compiler.CompileAsInteger(run)})"
                : _compiler.CompileAsFloat(run);
            // A float constructor's arguments go straight into this one.
            parts.Add(!reinterpret && NodeCompiler.ConstructorArguments(compiled, "float") is string arguments
                ? arguments
                : compiled);
            start = end;
        }
        return $"float{values.Length}({string.Join(", ", parts)})";
    }

    // Raw store dwords: integers as is, floats as their bits.
    private string CompileRawStoredValue(HlslTreeNode[] values)
    {
        if (values.All(v => ValueTypes.IsIntegerValue(v) != true))
        {
            return $"asuint({_compiler.Compile(values)})";
        }
        List<string> dwords = [.. values.Select(v => ValueTypes.IsIntegerValue(v) == true
            ? _compiler.CompileAsInteger([v])
            : $"asuint({_compiler.Compile([v])})")];
        return $"uint{values.Length}({string.Join(", ", dwords)})";
    }

    private void WriteStoreStructuredStatement(StoreStructuredStatement storeStructured)
    {
        RegisterKey destinationKey =
            ((RegisterInputNode)storeStructured.Destination).RegisterComponentKey.RegisterKey;
        string compiledDestination = DestinationName(storeStructured.Destination);
        HlslTreeNode address = Reduce(storeStructured.Address);
        HlslTreeNode[] storedValues = [.. storeStructured.Values.Select(Reduce)];
        HlslTreeNode byteOffset = storeStructured.ByteOffset == null ? null : Reduce(storeStructured.ByteOffset);
        // Stores bypass GroupAssignments, so they hoist here (e.g. a GetDimensions
        // result, which cannot be an expression).
        List<HlslTreeNode[]> hoistRoots = byteOffset == null
            ? [storedValues, [address]]
            : [storedValues, [address], [byteOffset]];
        WriteSharedSubexpressions(hoistRoots);
        storedValues = hoistRoots[0];
        address = hoistRoots[1][0];
        byteOffset = byteOffset == null ? null : hoistRoots[2][0];
        string compiledAddress = _compiler.Compile(address);
        // Dword-addressed groupshared memory: one dword per component.
        if (_registers.IsDwordAddressedThreadGroupSharedMemory(destinationKey))
        {
            bool? sharedIntegers = CreateIntegerOperandAnalysis().IsIntegerThreadGroupSharedMemory(destinationKey.Number);
            // Lanes of a vector element, its index the offset.
            if (storeStructured.VectorLane >= 0)
            {
                int width = _registers.VectorLaneThreadGroupSharedMemory[destinationKey.Number] / 4;
                string lanes = string.Concat(storeStructured.Components.Select(c => "xyzw"[storeStructured.VectorLane + c]));
                string element = $"{compiledDestination}[{compiledAddress}][{_compiler.CompileAsInteger([byteOffset])}]";
                WriteStore(lanes == "xyzw"[..width] ? element : $"{element}.{lanes}", storedValues,
                    v => CompileStoredValue(v, sharedIntegers));
                return;
            }
            for (int i = 0; i < storedValues.Length; i++)
            {
                string dword = _compiler.CompileGroupSharedDword(compiledDestination, compiledAddress,
                    byteOffset, storeStructured.ElementByteOffset, storeStructured.Components[i]);
                WriteStore(dword, [storedValues[i]], v => CompileStoredValue(v, sharedIntegers));
            }
            return;
        }
        bool storesIntegers = storedValues.All(v => ValueTypes.IsIntegerValue(v) == true);
        string compiledValue = storesIntegers
            ? _compiler.CompileAsInteger(storedValues)
            : _compiler.Compile(storedValues);
        if (storeStructured.IsGroupShared)
        {
            // Raw groupshared memory stores bits, like any raw store.
            if (!storesIntegers)
            {
                compiledValue = CompileRawStoredValue(storedValues);
            }
            WriteStore(_registers.GroupSharedElementReference(destinationKey, compiledDestination, compiledAddress),
                storedValues, v => storesIntegers ? BitPatternLiteral(v) ?? _compiler.CompileAsInteger(v) : CompileRawStoredValue(v));
            return;
        }
        if (storeStructured.IsRaw)
        {
            // StoreN by dword count; floats go in as asuint, not converted.
            string method = storeStructured.Values.Length == 1 ? "Store" : $"Store{storeStructured.Values.Length}";
            if (!storesIntegers)
            {
                compiledValue = CompileRawStoredValue(storedValues);
            }
            // StoreN takes a uintN: `Store2(o, uint2(min, max))`, not `int2`.
            else if (System.Text.RegularExpressions.Regex.IsMatch(compiledValue, @"^int[234]\(") && NodeCompiler.IsOneCall(compiledValue))
            {
                compiledValue = "u" + compiledValue;
            }
            WriteLine($"{compiledDestination}.{method}({compiledAddress}, {compiledValue});");
            return;
        }
        // A struct element is written a member at a time: one store can span members.
        RegisterKey bufferKey = ((RegisterInputNode)storeStructured.Destination).RegisterComponentKey.RegisterKey;
        // Groupshared memory has no reflection; the integer analysis decides it.
        bool? holdsIntegers = bufferKey is D3D10RegisterKey { OperandType: OperandType.ThreadGroupSharedMemory }
            ? CreateIntegerOperandAnalysis().IsIntegerThreadGroupSharedMemory(bufferKey.Number)
            // A computed offset lands in its array member.
            : _registers.IsIntegerStructuredMember(bufferKey, storeStructured.MemberByteOffset);
        // A uint member's constructor and literals are uint's: `uint2(t1, ...)`.
        bool holdsUnsigned = bufferKey is not D3D10RegisterKey { OperandType: OperandType.ThreadGroupSharedMemory }
            && _registers.IsUnsignedStructuredMember(bufferKey, storeStructured.MemberByteOffset) == true;
        compiledValue = CompileStoredValue(storedValues, holdsIntegers, holdsUnsigned);
        // An array member indexed by a variable: the offset is computed.
        if (_compiler.CompileDynamicMember(bufferKey, $"{compiledDestination}[{compiledAddress}]",
            byteOffset, storeStructured.MemberByteOffset, storeStructured.Components) is string dynamicMember)
        {
            WriteStore(dynamicMember, storedValues, v => CompileStoredValue(v, holdsIntegers, holdsUnsigned));
            return;
        }
        IList<(string Name, int[] Values)> runs = _registers.FindStructuredMemberRuns(
            bufferKey, $"{compiledDestination}[{compiledAddress}]",
            storeStructured.ElementByteOffset, storeStructured.Components, forStore: true);
        if (runs != null)
        {
            foreach ((string name, int[] values) in runs)
            {
                // Each member by its own type: a uint member after a float one is
                // integers whatever the element's first member is.
                bool? memberHoldsIntegers = bufferKey is D3D10RegisterKey { OperandType: OperandType.ThreadGroupSharedMemory }
                    ? holdsIntegers
                    : _registers.IsIntegerStructuredMember(bufferKey,
                        storeStructured.ElementByteOffset + storeStructured.Components[values[0]] * 4);
                HlslTreeNode[] runValues = [.. values.Select(v => storedValues[v])];
                WriteStore(name, runValues, v => storesIntegers
                    ? _compiler.CompileAsInteger(v)
                    : CompileStoredValue(v, memberHoldsIntegers));
            }
            return;
        }
        // Groupshared memory wider than a register is a struct; the offset picks the member.
        string sharedMember = ThreadGroupSharedMemberName(bufferKey,
            storeStructured.ElementByteOffset)
            + _registers.ThreadGroupSharedStoreMask(bufferKey,
                storeStructured.ElementByteOffset, storeStructured.Components)
            + _registers.StructuredVectorStoreMask(bufferKey,
                storeStructured.ElementByteOffset, storeStructured.Components);
        WriteStore($"{compiledDestination}[{compiledAddress}]{sharedMember}", storedValues,
            v => CompileStoredValue(v, holdsIntegers, holdsUnsigned));
    }

    /// <summary>
    /// `g0[i] += v` for `g0[i] = v + g0[i]`: a lone add (or a subtract's first
    /// operand) reading back the element stored to, which compiles to the same text.
    /// The read is evaluated before the store either way.
    /// </summary>
    private void WriteStore(string target, HlslTreeNode[] values, Func<HlslTreeNode[], string> compile)
    {
        // `t0.pos += t0.vel * dt`, `t0.flags |= 2`: every lane one operation of the
        // same kind, one side of which reads back what is stored to.
        string op = values[0] switch
        {
            AddOperation => "+",
            SubtractOperation => "-",
            MultiplyOperation => "*",
            BitwiseOrOperation => "|",
            BitwiseAndOperation => "&",
            BitwiseXorOperation => "^",
            _ => null,
        };
        if (op != null && values.All(value => value.GetType() == values[0].GetType() && value.Inputs.Count == 2))
        {
            int[] candidates = op == "-" ? [0] : [0, 1];
            foreach (int own in candidates)
            {
                if (compile([.. values.Select(value => value.Inputs[own])]) == target)
                {
                    WriteLine($"{target} {op}= {compile([.. values.Select(value => value.Inputs[1 - own])])};");
                    return;
                }
            }
        }
        WriteLine($"{target} = {compile(values)};");
    }

    /// <summary>
    /// The `.mN` of a groupshared store, or "" where the element fits one register.
    /// </summary>
    private string ThreadGroupSharedMemberName(RegisterKey bufferKey, int byteOffset)
    {
        if (bufferKey is not D3D10RegisterKey { OperandType: OperandType.ThreadGroupSharedMemory }
            || !_registers.ThreadGroupSharedMemory.TryGetValue(bufferKey.Number,
                out (int Stride, int Elements) shared)
            || shared.Stride <= 16)
        {
            return "";
        }
        return RegisterState.ThreadGroupSharedMemberAt(shared.Stride, byteOffset)
            is var (name, _, _)
            ? $".{name}"
            : "";
    }

    private void WriteAtomicStatement(AtomicStatement atomic)
    {
        RegisterKey resourceKey =
            ((RegisterInputNode)atomic.Destination).RegisterComponentKey.RegisterKey;
        string resource = DestinationName(atomic.Destination);
        HlslTreeNode[] coordinates = atomic.Coordinates == null
            ? null
            : [.. atomic.Coordinates.Select(Reduce)];
        HlslTreeNode addressNode = coordinates != null ? null : Reduce(atomic.Address);
        HlslTreeNode valueNode = Reduce(atomic.Value);
        HlslTreeNode compareNode = atomic.Compare == null ? null : Reduce(atomic.Compare);
        // Hoisted here like a store's: e.g. a Consume result cannot be an expression.
        List<HlslTreeNode[]> held = [[valueNode]];
        if (compareNode != null)
        {
            held.Add([compareNode]);
        }
        held.Add(coordinates ?? [addressNode]);
        WriteSharedSubexpressions(held);
        // An index or byte offset, whatever a select in it was typed: a float
        // context read `b ? 0 : (uint)x` as `asfloat((uint)x)`. Unsigned, as an
        // index is: `id.xy + uint2(1, 0)`.
        string address = _compiler.CompileAsInteger(coordinates ?? [addressNode], unsigned: true);
        // Interlocked operations take a float's bits, unsigned where the destination is.
        bool unsigned = resourceKey is D3D10RegisterKey
            {
                OperandType: OperandType.ThreadGroupSharedMemory
            }
            && CreateIntegerOperandAnalysis()
                .IsUnsignedThreadGroupSharedMemory(resourceKey.Number)
            // Or as the old value it hands back is.
            || atomic.Original?.IsUnsigned == true;
        string value = atomic.IsUnsigned is bool isUnsignedMinMax
            ? _compiler.CompileMinMaxArgument(valueNode, isUnsignedMinMax)
            : _compiler.CompileIntegerArgument(valueNode, unsigned);
        string compare = compareNode == null
            ? null
            : _compiler.CompileIntegerArgument(compareNode, unsigned);

        // The old-value variable is declared before the call; it is not an assignment.
        string original = null;
        if (atomic.Original != null)
        {
            original = _compiler.Compile(atomic.Original);
            if (_declaredVariables.Add(atomic.Original))
            {
                string type = atomic.Original.TypeName;
                WriteLine($"{type} {original};");
            }
        }
        string arguments = compare == null ? value : $"{compare}, {value}";
        if (original != null)
        {
            arguments += $", {original}";
        }

        // Byte address buffers have Interlocked* methods taking the byte offset; all
        // else uses free functions over the element or texel.
        if (_registers.IsRawResource(resourceKey))
        {
            WriteLine($"{resource}.{atomic.MethodName}({address}, {arguments});");
            return;
        }

        string element = _registers.GroupSharedElementReference(resourceKey, resource, address);
        IList<(string Name, int[] Values)> runs = _registers.FindStructuredMemberRuns(
            resourceKey, element, GetElementByteOffset(atomic), [0]);
        if (runs != null && runs.Count == 1)
        {
            element = runs[0].Name;
        }
        element = _registers.StructuredMatrixElement(resourceKey, element, GetElementByteOffset(atomic))
            ?? element;
        element = _registers.ThreadGroupSharedLane(resourceKey, element, GetElementByteOffset(atomic))
            ?? element;
        WriteLine($"{atomic.MethodName}({element}, {arguments});");
    }

    private static int GetElementByteOffset(AtomicStatement atomic)
    {
        // fxc movs the offset into a register first, so look through moves.
        HlslTreeNode offset = atomic.ElementByteOffset;
        while (offset is MoveOperation move)
        {
            offset = move.Inputs[0];
        }
        return offset is ConstantNode constant
            ? constant.IntegerValue ?? (int)constant.Value
            : 0;
    }

    private void WriteIndexableTempStoreStatement(IndexableTempStoreStatement store)
    {
        string index = _compiler.CompileIndexableTempIndex(Reduce(store.Index));
        string mask;
        string target;
        if (store.OutputArray is RegisterDeclaration array)
        {
            // Lanes count from the element's first declared lane (`.y` of a float2 at .zw).
            int[] lanes = [.. Enumerable.Range(0, 4).Where(c => (array.WriteMask & (1 << c)) != 0)];
            mask = store.Components.SequenceEqual(lanes)
                ? ""
                : "." + string.Concat(store.Components.Select(c => "xyzw"[Array.IndexOf(lanes, c)]));
            string first = _registers.GetRegisterName(new RegisterComponentKey(array.RegisterKey, lanes[0]));
            target = $"{first[..first.LastIndexOf('[')]}[{index}]";
        }
        else
        {
            int components = _registers.IndexableTemps[store.Register].Components;
            mask = store.Components.Length == components
                ? ""
                : "." + string.Concat(store.Components.Select(c => "xyzw"[c]));
            target = $"x{store.Register}[{index}]";
        }
        List<HlslTreeNode> values = [.. store.Values.Select(Reduce)];
        // An output's value is hoisted and its idioms recovered as an assignment's
        // are: `float4 t0 = mul(float4(p, 1), viewProj);` read as `t0.xy / t0.w`.
        if (store.OutputArray != null)
        {
            List<HlslTreeNode[]> groups = [[.. values]];
            WriteSharedSubexpressions(groups);
            values = [.. groups[0]];
        }
        string value = !store.IsIntegerElement
            ? _compiler.Compile(values, store.Values.Length)
            : values.All(_compiler.IsFloatValued)
                ? $"asint({_compiler.Compile(values, store.Values.Length)})"
                : _compiler.CompileAsInteger(values);
        WriteLine($"{target}{mask} = {value};");
    }

    private void WriteClipStatement( ClipStatement clip)
    {
        NameSampleReadAgainLater(clip, clip.Values);
        HlslTreeNode[][] values = [[.. clip.Values.Select(Reduce)]];
        // A fetch a later statement reads again is repeated, which fxc merges for
        // free, unless it is half: then it is named here (DroppedHalfCast), or the
        // cast this read drops costs the merged fetch its _pp.
        if (Reachable(values[0]).Any(node => node is ConvertOperation { TargetType: "half" } cast
            && Computed(cast) is TextureLoadOutputNode))
        {
            WriteSharedSubexpressions(values);
        }
        // `if (a < t) discard;`, which shader model 3 kills with as `texkill` of
        // `cmp r, a - t, 0, -1` in every lane: the select's other side.
        if (DiscardCondition(values[0]) is HlslTreeNode discarded)
        {
            WriteLine($"if ({_compiler.CompilePredicate([discarded])}) discard;");
            return;
        }
        string compiled = _compiler.Compile(values[0]);
        WriteLine($"clip({compiled});");
    }

    /// <summary>
    /// A sample a top-level clip or assignment reads, and a later statement reads
    /// again, is named before the statement, all the lanes either reads:
    /// `float4 t0 = tex2D(diffuse, uv); clip(t0.w - cutoff.x); return t0 * cutoff.y;`,
    /// not the fetch written twice. fxc merges the two fetches either way, so this
    /// costs nothing.
    /// </summary>
    private void NameSampleReadAgainLater(IStatement clip, IEnumerable<HlslTreeNode> values)
    {
        if (!_topLevelStatements.Contains(clip))
        {
            return;
        }
        List<IStatement> order = [];
        new StatementVisitor(_functionStatements).Visit(order.Add);
        int position = order.FindIndex(s => ReferenceEquals(s, clip));
        if (position < 0)
        {
            return;
        }
        // The raw samples a statement's roots read, and the nodes reading them.
        static (List<TextureLoadOutputNode> Samples, List<HlslTreeNode> Readers) Walk(IEnumerable<HlslTreeNode> roots)
        {
            var samples = new List<TextureLoadOutputNode>();
            var readers = new List<HlslTreeNode>();
            var seen = HlslTreeNode.NewNodeSet();
            var pending = new Stack<HlslTreeNode>(roots.Where(root => root != null));
            while (pending.Count != 0)
            {
                HlslTreeNode node = pending.Pop();
                if (!seen.Add(node) || node is TempVariableNode)
                {
                    continue;
                }
                if (node is TextureLoadOutputNode sample && sample.SourceInstruction != 0)
                {
                    samples.Add(sample);
                    continue;
                }
                readers.Add(node);
                foreach (HlslTreeNode input in node.Inputs)
                {
                    pending.Push(input);
                }
            }
            return (samples, readers);
        }
        // A return writes the output registers it carries through as well.
        static IEnumerable<HlslTreeNode> Roots(IStatement s) => s.HeldNodes
            .Concat(s.Outputs
                .Where(o => !(s.Inputs.TryGetValue(o.Key, out HlslTreeNode input) && ReferenceEquals(input, o.Value))
                    || s is ReturnStatement && o.Key.RegisterKey.IsOutput)
                .Select(o => o.Value));
        (List<TextureLoadOutputNode> here, List<HlslTreeNode> hereReaders) = Walk(values);
        if (here.Count == 0 || here.Any(sample => !HlslTreeNode.IsSameInstruction(sample, here[0])))
        {
            return;
        }
        (List<TextureLoadOutputNode> later, List<HlslTreeNode> laterReaders) = Walk(order.Skip(position + 1).SelectMany(Roots));
        List<TextureLoadOutputNode> again = [.. later.Where(sample => HlslTreeNode.IsSameInstruction(sample, here[0]))];
        if (again.Count == 0)
        {
            return;
        }
        // One node per channel: a channel read through two nodes is left as it is.
        var lanes = new Dictionary<int, HlslTreeNode>();
        foreach (TextureLoadOutputNode sample in here.Concat(again))
        {
            if (lanes.TryGetValue(sample.ComponentIndex, out HlslTreeNode other) && !ReferenceEquals(other, sample))
            {
                return;
            }
            lanes[sample.ComponentIndex] = sample;
        }
        HlslTreeNode[] group = [.. lanes.OrderBy(lane => lane.Key).Select(lane => lane.Value)];
        NameLanesAhead(group, [.. hereReaders, .. laterReaders], order.Skip(position));
    }

    private static HlslTreeNode DiscardCondition(HlslTreeNode[] lanes)
    {
        if (lanes.Length == 0
            || !lanes.All(lane => lane is CompareOperation
                {
                    GreaterEqualValue: ConstantNode { Value: 0 }, LessValue: ConstantNode { Value: -1 },
                })
            || !lanes.All(lane => NodeGrouper.AreNodesEquivalent(lane.Inputs[0], lanes[0].Inputs[0])))
        {
            return null;
        }
        // Killed where the value is negative; a float difference is the
        // comparison of the two.
        HlslTreeNode value = lanes[0].Inputs[0];
        // The negated sum of 0-or-1 masks, one per test, is negative where any
        // test holds: `if (p.x < b.x || p.y < b.y) discard;`, not
        // `if (-((p.x >= b.x ? 0 : 1) + (p.y >= b.y ? 0 : 1)) < 0) discard;`.
        if (value is NegateOperation { Inputs: [var sum] } && AnyMaskSet(sum) is HlslTreeNode any)
        {
            return any;
        }
        return Negative(value);

        static ComparisonNode Negative(HlslTreeNode value) => value is SubtractOperation difference
            ? new ComparisonNode(difference.Minuend, difference.Subtrahend, IfComparison.LT)
            : new ComparisonNode(value, new ConstantNode(0), IfComparison.LT);
        static ComparisonNode NotNegative(HlslTreeNode value) => value is SubtractOperation difference
            ? new ComparisonNode(difference.Minuend, difference.Subtrahend, IfComparison.GE)
            : new ComparisonNode(value, new ConstantNode(0), IfComparison.GE);
        // Where a sum of masks, each `cmp` of 0 and 1, is above zero.
        static HlslTreeNode AnyMaskSet(HlslTreeNode sum) => sum switch
        {
            AddOperation add => AnyMaskSet(add.Inputs[0]) is HlslTreeNode a && AnyMaskSet(add.Inputs[1]) is HlslTreeNode b
                ? new LogicalOrOperation(a, b)
                : null,
            // `any(...)` recompiled: the masks dotted with themselves, each 0 or 1.
            DotProductOperation dot when dot.X.Inputs.Count == dot.Y.Inputs.Count
                && dot.X.Inputs.Zip(dot.Y.Inputs).All(p => NodeGrouper.AreNodesEquivalent(p.First, p.Second))
                => AnyLaneSet(dot.X.Inputs),
            CompareOperation { GreaterEqualValue: ConstantNode { Value: 0 }, LessValue: ConstantNode { Value: 1 } } mask
                => Negative(mask.Value),
            CompareOperation { GreaterEqualValue: ConstantNode { Value: 1 }, LessValue: ConstantNode { Value: 0 } } mask
                => NotNegative(mask.Value),
            _ => null,
        };
        static HlslTreeNode AnyLaneSet(IList<HlslTreeNode> lanes)
        {
            HlslTreeNode any = null;
            foreach (HlslTreeNode lane in lanes)
            {
                if (AnyMaskSet(lane) is not HlslTreeNode set)
                {
                    return null;
                }
                any = any == null ? set : new LogicalOrOperation(any, set);
            }
            return any;
        }
    }

    /// <summary>
    /// A loop condition with its counter on the left, `t2 <= taps`, not fxc's
    /// operand order of its break, `taps >= t2`.
    /// </summary>
    private static HlslTreeNode CounterFirst(HlslTreeNode condition, TempVariableNode counter)
    {
        bool IsCounter(HlslTreeNode node) => node is TempVariableNode variable
            && (ReferenceEquals(variable, counter)
                || variable.DeclarationIndex != null && variable.DeclarationIndex == counter.DeclarationIndex
                    && variable.ComponentIndex == counter.ComponentIndex);
        if (condition is not ComparisonNode comparison || !IsCounter(comparison.Right) || IsCounter(comparison.Left))
        {
            return condition;
        }
        IfComparison mirrored = comparison.Comparison switch
        {
            IfComparison.LT => IfComparison.GT,
            IfComparison.GT => IfComparison.LT,
            IfComparison.LE => IfComparison.GE,
            IfComparison.GE => IfComparison.LE,
            _ => comparison.Comparison,
        };
        var flipped = new ComparisonNode(comparison.Right, comparison.Left, mirrored,
            comparison.IsInteger, comparison.IsUnsigned) { IsBitsTest = comparison.IsBitsTest };
        // Written, not part of the graph: its operands keep their readers.
        comparison.Right.Outputs.Remove(flipped);
        comparison.Left.Outputs.Remove(flipped);
        return flipped;
    }

    // The count fxc gives the rep it makes of a while loop.
    private const uint WhileRepeatCount = 255;

    private void WriteLoopStatement(LoopStatement loop)
    {
        if (loop.IsOverInstances)
        {
            WriteLine("[unroll]");
        }
        else if (WritesFlowAttributes || loop.HasLoopAttribute || NeedsLoopAttribute(loop)
            || HasConstantCount(loop)
            || (_branchDepth > 0 && IsCountedByUniform(loop)))
        {
            WriteLine("[loop]");
        }
        string loopVariableName = null;
        IList<IStatement> body = loop.Body;
        if (loop.IsCountedLoop)
        {
            // Through CompileAssignment so the header declares the counter only if
            // nothing above does; a second declaration shadows it (X3078).
            string initializer = CompileAssignment([Reduce(loop.Initializer)]).TrimEnd(';');
            string condition = _compiler.CompilePredicate([CounterFirst(Reduce(loop.ContinueCondition),
                loop.Initializer.TempVariable)]);
            string increment = _compiler.Compile(Reduce(loop.Increment)).TrimEnd(';');
            WriteLine($"for ({initializer}; {condition}; {increment}) {{");
        }
        else if (loop.RepeatCount == WhileRepeatCount && !loop.HasLoopCounter
            && TryGetExitTest(loop, out HlslTreeNode whileCondition, out IStatement[] whileExitTest))
        {
            // fxc's rep for a while loop: a break opening it is the condition again.
            WriteLine($"while ({CompileExitCondition(whileCondition)}) {{");
            body = [.. loop.Body.Where(statement => !whileExitTest.Contains(statement))];
        }
        // A rep by a uniform count whose body opens with `break` once a counter of
        // its own reaches that count: `while (t0 < count)`, from which fxc makes
        // the rep by the count's i# again and one break_ge. Its own counter in the
        // header, the break is an if of its own, and joined to it a rep of 255.
        else if (loop.RepeatCountNode is not (null or ConstantNode) && !loop.HasLoopCounter && !loop.ReadsCounter
            && TryGetExitTest(loop, out HlslTreeNode boundedCondition, out IStatement[] boundedExitTest)
            && boundedCondition is ComparisonNode { Comparison: IfComparison.LT } bounded
            && _compiler.Compile(Reduce(bounded.Right)) == _compiler.Compile(Reduce(loop.RepeatCountNode)))
        {
            WriteLine($"while ({CompileExitCondition(boundedCondition)}) {{");
            body = [.. loop.Body.Where(statement => !boundedExitTest.Contains(statement))];
        }
        else if (loop.RepeatCount is uint || loop.RepeatCountNode != null)
        {
            string variableName = GetLoopVariableName(_loopDepth);
            string count = loop.RepeatCount is uint repeatCount
                ? repeatCount.ToString()
                : _compiler.Compile(Reduce(loop.RepeatCountNode));
            string condition = $"{variableName} < {count}";
            // A break opening the body joins the condition: fxc makes it one breakc,
            // where if/break/endif costs two more.
            if (TryGetExitTest(loop, out HlslTreeNode exitCondition, out IStatement[] exitTest)
                || TryGetTrailingExitTest(loop, out exitCondition, out exitTest))
            {
                string exit = CompileExitCondition(exitCondition);
                condition += exit.Contains("||") ? $" && ({exit})" : $" && {exit}";
                body = [.. loop.Body.Where(statement => !exitTest.Contains(statement))];
            }
            WriteLine($"for (int {variableName} = 0; {condition}; {variableName}++) {{");
            // In the `loop aL, iN` form, aL in the body is this variable; so is a
            // float stepped beside it (LoopRecovery.TryRecoverCounterTwin).
            if (loop.HasLoopCounter || loop.ReadsCounter)
            {
                loopVariableName = variableName;
            }
        }
        else if (TryGetExitTest(loop, out HlslTreeNode continueCondition, out IStatement[] exitTest))
        {
            // A break at the top as the while condition recompiles to one breakc,
            // not if/break/endif.
            string condition = CompileExitCondition(continueCondition);
            WriteLine($"while ({condition}) {{");
            body = [.. loop.Body.Where(statement => !exitTest.Contains(statement))];
        }
        else
        {
            WriteLine("while (true) {");
        }
        indent += "\t";
        _loopDepth++;
        string enclosingLoopVariable = _compiler.LoopVariableName;
        if (loopVariableName != null)
        {
            _compiler.LoopVariableName = loopVariableName;
        }
        WriteStatements(body);
        _compiler.LoopVariableName = enclosingLoopVariable;
        _loopDepth--;
        indent = indent.Substring(0, indent.Length - 1);
        WriteLine("}");
    }

    /// <summary>
    /// Finds a break opening the loop body that can become the loop's condition.
    /// Any real code before the break must run first, so it rules this out.
    /// </summary>
    private static bool TryGetExitTest(
        LoopStatement loop, out HlslTreeNode continueCondition, out IStatement[] exitTest)
    {
        continueCondition = null;
        exitTest = null;
        for (int index = 0; index < loop.Body.Count; index++)
        {
            IStatement statement = loop.Body[index];
            // `bool c = a < 10 && b != 0; if (!c) break;`: fxc's breakc_z of an and
            // of masks, named because a statement holds it. Read by the break only,
            // the condition is the while's: as if/break/endif it costs two more.
            if (statement is AssignmentStatement named
                && index + 1 < loop.Body.Count
                && loop.Body[index + 1] is BreakStatement { Comparison: ComparisonNode tested }
                && tested.Comparison == IfComparison.EQ
                && ConstantMatcher.IsZero(tested.Right)
                && NamedCondition(named, tested.Left) is HlslTreeNode value
                && !IsReadElsewhere(loop, TestedVariable(tested.Left), named, (BreakStatement)loop.Body[index + 1]))
            {
                continueCondition = value;
                exitTest = [named, loop.Body[index + 1]];
                return true;
            }
            // `float v = x[i].x; bool c = i >= 0 && k < v; if (!c) break;`: the
            // load is the condition's too. Written in the condition and declared
            // again in the body, fxc loads once; kept apart, the loop is
            // while(true) and an if/break, a breakc more.
            if (statement is AssignmentStatement declaring
                && index + 1 < loop.Body.Count
                && loop.Body[index + 1] is BreakStatement { Comparison: ComparisonNode test } exitBreak
                && test.Comparison == IfComparison.EQ
                && ConstantMatcher.IsZero(test.Right)
                && TestedVariable(test.Left) is TempVariableNode testedVariable
                && ConditionBesideLoads(declaring, testedVariable) is var (condition, testedAssignment, loads)
                && !IsReadElsewhere(loop, testedVariable, declaring, exitBreak))
            {
                continueCondition = new InlinedLoadsCondition(condition, testedAssignment, loads);
                exitTest = [exitBreak];
                return true;
            }
            // Skip statements that write nothing: phis and values read inline later.
            if (statement is AssignmentStatement assignment
                && assignment.Outputs.All(output =>
                    output.Value is PhiNode
                    || (assignment.Inputs.TryGetValue(output.Key, out HlslTreeNode input) && ReferenceEquals(input, output.Value))
                    || (output.Key.RegisterKey.IsTempRegister && output.Value is not TempAssignmentNode)))
            {
                continue;
            }
            // A D3D9 break_<rel> repeats its one test per component. A shader
            // model 3 `a < b && c < d` breaks on the or of the opposites
            // (ShaderModel3LogicalMaskTemplate).
            if (statement is not BreakStatement breakStatement)
            {
                return false;
            }
            HlslTreeNode exit = breakStatement.Comparison is GroupNode group
                && group.Inputs.All(c => NodeGrouper.AreNodesEquivalent(c, group.Inputs[0]))
                ? group.Inputs[0]
                : breakStatement.Comparison;
            HlslTreeNode opposite = exit switch
            {
                ComparisonNode comparison when ConstantMatcher.TryEvaluateComparison(comparison) == null
                    => comparison.Inverted(),
                LogicalAndOperation or LogicalOrOperation => ShaderModel3LogicalMaskTemplate.Inverted(exit),
                _ => null,
            };
            if (opposite == null)
            {
                return false;
            }
            continueCondition = opposite;
            exitTest = [statement];
            return true;
        }
        return false;
    }

    /// <summary>
    /// A break closing the body on a flag every other statement is guarded by
    /// (`if (f) {..} if (f) f = g; if (!f) break;`): an iteration the flag starts
    /// clear does nothing, so the flag can be the loop's condition, as the source
    /// wrote it. The Xbox 360's compiler fails internally (X4800) on two loops
    /// written with the break.
    /// </summary>
    private static bool TryGetTrailingExitTest(
        LoopStatement loop, out HlslTreeNode continueCondition, out IStatement[] exitTest)
    {
        continueCondition = null;
        exitTest = null;
        if (loop.Body.Count < 2)
        {
            return false;
        }
        IStatement exit = loop.Body[^1];
        // A breakc (a D3D9 break_<rel> repeats its test per component), or an if
        // around a break.
        HlslTreeNode tested = exit switch
        {
            BreakStatement { Comparison: GroupNode group } when group.Inputs.All(c => NodeGrouper.AreNodesEquivalent(c, group.Inputs[0]))
                => group.Inputs[0],
            BreakStatement { Comparison: HlslTreeNode comparison } => comparison,
            IfStatement { FalseBody: null, Comparison.Length: 1, TrueBody: [BreakStatement { Comparison: null }] } ifBreak
                => ifBreak.Comparison[0],
            _ => null,
        };
        if (tested is not ComparisonNode breakCondition
            || ConstantMatcher.TryEvaluateComparison(breakCondition) != null
            || breakCondition.Inverted() is not ComparisonNode opposite)
        {
            return false;
        }
        for (int index = 0; index < loop.Body.Count - 1; index++)
        {
            IStatement statement = loop.Body[index];
            // A D3D9 if_<rel> repeats its one test per component.
            bool guarded = statement is IfStatement { FalseBody: null } guard
                && guard.Comparison.Length != 0
                && guard.Comparison.All(test => test is ComparisonNode comparison
                    && comparison.Comparison == opposite.Comparison
                    && SameOperand(comparison.Left, opposite.Left)
                    && SameOperand(comparison.Right, opposite.Right));
            // Declarations are the iteration's own; phis and inline values write nothing.
            bool inert = statement is AssignmentStatement assignment
                && assignment.Outputs.All(output =>
                    output.Value is PhiNode or TempAssignmentNode { IsReassignment: false }
                    || (assignment.Inputs.TryGetValue(output.Key, out HlslTreeNode input) && ReferenceEquals(input, output.Value))
                    || (output.Key.RegisterKey.IsTempRegister && output.Value is not TempAssignmentNode));
            if (!guarded && !inert)
            {
                return false;
            }
        }
        continueCondition = opposite;
        exitTest = [exit];
        return true;
    }

    private static bool SameOperand(HlslTreeNode a, HlslTreeNode b) =>
        ReferenceEquals(a, b) || NodeGrouper.AreNodesEquivalent(a, b);

    // The condition a statement assigns to the variable the break tests, if that
    // is all it assigns.
    private static TempVariableNode TestedVariable(HlslTreeNode tested) => tested switch
    {
        TempVariableNode v => v,
        TempAssignmentNode a => a.TempVariable,
        _ => null,
    };

    private static HlslTreeNode NamedCondition(AssignmentStatement statement, HlslTreeNode tested)
    {
        TempVariableNode variable = TestedVariable(tested);
        // As the skip rule in TryGetExitTest: phis and inline values write nothing.
        var assigned = statement.Outputs
            .Where(o => !(statement.Inputs.TryGetValue(o.Key, out HlslTreeNode input) && ReferenceEquals(input, o.Value)))
            .Where(o => o.Value is not PhiNode
                && !(o.Key.RegisterKey.IsTempRegister && o.Value is not TempAssignmentNode))
            .Select(o => o.Value)
            .ToList();
        return variable != null
            && assigned.Count != 0
            && assigned.All(v => v is TempAssignmentNode a && ReferenceEquals(a.TempVariable, variable))
            && assigned[0] is TempAssignmentNode { Value: LogicalAndOperation or LogicalOrOperation or ComparisonNode } assignment
            ? assignment.Value
            : null;
    }

    /// <summary>
    /// A loop condition read beside loads declared in the same statement: the
    /// loads are written inline in it, and the condition's own assignment is not
    /// written in the body.
    /// </summary>
    private sealed class InlinedLoadsCondition(
        HlslTreeNode condition, TempAssignmentNode tested, TempAssignmentNode[] loads) : HlslTreeNode
    {
        public HlslTreeNode Condition { get; } = condition;
        public TempAssignmentNode Tested { get; } = tested;
        public TempAssignmentNode[] Loads { get; } = loads;
    }

    private string CompileExitCondition(HlslTreeNode condition)
    {
        if (condition is not InlinedLoadsCondition inlined)
        {
            return _compiler.CompilePredicate([Reduce(condition)]);
        }
        _unwrittenAssignments.Add(inlined.Tested);
        Dictionary<TempVariableNode, HlslTreeNode> enclosing = _compiler.InlinedVariables;
        _compiler.InlinedVariables = inlined.Loads.ToDictionary(load => load.TempVariable, load => Reduce(load.Value));
        try
        {
            return _compiler.CompilePredicate([Reduce(inlined.Condition)]);
        }
        finally
        {
            _compiler.InlinedVariables = enclosing;
        }
    }

    // Assignments a loop's condition took: CompileExitCondition.
    private readonly HashSet<HlslTreeNode> _unwrittenAssignments = new(ReferenceEqualityComparer.Instance);

    // The condition a statement assigns to the tested variable beside declarations
    // of loads it reads, which is all the statement assigns.
    private static (HlslTreeNode Condition, TempAssignmentNode Tested, TempAssignmentNode[] Loads)?
        ConditionBesideLoads(AssignmentStatement statement, TempVariableNode variable)
    {
        List<HlslTreeNode> assigned = [.. statement.Outputs
            .Where(o => !(statement.Inputs.TryGetValue(o.Key, out HlslTreeNode input) && ReferenceEquals(input, o.Value)))
            .Where(o => o.Value is not PhiNode
                && !(o.Key.RegisterKey.IsTempRegister && o.Value is not TempAssignmentNode))
            .Select(o => o.Value)];
        if (assigned.Count < 2
            || assigned.Count(v => v is TempAssignmentNode a && ReferenceEquals(a.TempVariable, variable)) != 1
            || assigned.First(v => v is TempAssignmentNode a && ReferenceEquals(a.TempVariable, variable))
                is not TempAssignmentNode { Value: LogicalAndOperation or LogicalOrOperation or ComparisonNode } tested)
        {
            return null;
        }
        List<TempAssignmentNode> loads = [];
        foreach (HlslTreeNode value in assigned)
        {
            if (ReferenceEquals(value, tested))
            {
                continue;
            }
            // An indexed read, written again in the condition: nothing else is a
            // single term, nor costs nothing to repeat.
            if (value is not TempAssignmentNode { IsReassignment: false, Value: IndexableTempLoadNode } load
                || !load.TempVariable.IsInputOf(tested.Value))
            {
                return null;
            }
            loads.Add(load);
        }
        return (tested.Value, tested, [.. loads]);
    }

    // Whether anything in the loop but the break reads the statement's variable.
    // Outputs carried through unchanged and Inputs (every live register) are no
    // reads; the variable is the tested one, not the statement's first output.
    private static bool IsReadElsewhere(
        LoopStatement loop, TempVariableNode variable, AssignmentStatement named, BreakStatement exit)
    {
        bool read = false;
        new StatementVisitor(loop.Body).Visit(statement =>
        {
            if (ReferenceEquals(statement, named) || ReferenceEquals(statement, exit))
            {
                return;
            }
            IEnumerable<HlslTreeNode> written = statement.Outputs
                .Where(o => !(statement.Inputs.TryGetValue(o.Key, out HlslTreeNode input)
                    && ReferenceEquals(input, o.Value)))
                .Select(o => o.Value);
            foreach (HlslTreeNode value in written.Concat(statement.HeldNodes))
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
    /// Whether fxc needs [loop] to compile it: a gradient operation in a loop it
    /// cannot count is an error otherwise.
    /// </summary>
    private static bool NeedsLoopAttribute(LoopStatement loop)
    {
        if (loop.RepeatCount is uint)
        {
            return false;
        }
        if (loop.IsCountedLoop
            && loop.ContinueCondition is ComparisonNode comparison
            && (comparison.Left is ConstantNode || comparison.Right is ConstantNode))
        {
            return false;
        }
        var roots = new List<HlslTreeNode>();
        new StatementVisitor(loop.Body).Visit(statement =>
        {
            roots.AddRange(statement.Outputs.Values);
            roots.AddRange(statement.HeldNodes);
        });
        return Reachable(roots.Where(r => r != null)).Any(IsGradientOperation);
    }

    /// <summary>
    /// A loop whose count is known at compile time, which fxc may unroll where the
    /// original kept the loop: a rep or loop a defi sets, or a counter compared
    /// with a literal. A while loop's rep of 255 it never unrolls.
    /// </summary>
    private static bool HasConstantCount(LoopStatement loop)
    {
        if (loop.RepeatCount is uint count)
        {
            return count != WhileRepeatCount;
        }
        return loop.IsCountedLoop
            && loop.ContinueCondition is ComparisonNode comparison
            && (comparison.Left is ConstantNode || comparison.Right is ConstantNode);
    }

    /// <summary>
    /// A loop aL, iN whose count an integer constant sets. In a branch, fxc
    /// tries to unroll it, and with the integer bound to its i# register alone
    /// it fails (X4509) where [loop] keeps the loop instruction. A rep, with no
    /// counter to index by, it keeps either way.
    /// </summary>
    private static bool IsCountedByUniform(LoopStatement loop)
    {
        return loop.RepeatCount is not uint && loop.HasLoopCounter
            && loop.RepeatCountNode is not null and not ConstantNode;
    }

    // A derivative, or a sample that takes its mip level from derivatives.
    private static bool IsGradientOperation(HlslTreeNode node)
    {
        return node is PartialDerivativeXOperation or PartialDerivativeYOperation or FilterWidthOperation
            || (node is TextureLoadOutputNode sample
                && (sample.Controls & (TextureLoadControls.Lod | TextureLoadControls.Grad
                    | TextureLoadControls.LevelZero | TextureLoadControls.Gather)) == 0);
    }

    // Counters must not shadow an enclosing counter or the input struct `i`;
    // the counter is renamed, not the struct, to the next depth's name (`j`, not
    // `i_`). Nor may one repeat a counter an earlier loop declared in an open
    // block (X3078): it takes the next depth's name too.
    private string GetLoopVariableName(int depth)
    {
        bool inputInScope = _registers.MethodInputRegisters.Count > 1
            || _shader.Type == ShaderType.Geometry;
        bool outputInScope = HasOutputStruct;

        for (; ; depth++)
        {
            string name = depth < 3 ? new string((char)('i' + depth), 1) : $"i{depth}";
            if ((inputInScope && name == _registers.InputArrayName)
                || (outputInScope && name == _registers.OutputVariableName))
            {
                continue;
            }
            if (!_blockCounters.Any(counters => counters.Contains(name)))
            {
                _blockCounters.Peek().Add(name);
                return name;
            }
        }
    }

    private void WriteSwitchStatement(SwitchStatement switchStatement)
    {
        WriteBlockTempVariables(switchStatement.Outputs, switchStatement.Inputs);

        string selector = _compiler.Compile(Reduce(switchStatement.Selector));
        WriteLine($"switch ({selector}) {{");
        indent += "	";
        foreach (SwitchCase switchCase in switchStatement.Cases)
        {
            WriteLine(switchCase.IsDefault
                ? "default:"
                : $"case {_compiler.Compile(Reduce(switchCase.Label))}:");
            indent += "	";
            WriteStatements(switchCase.Body);
            indent = indent.Substring(0, indent.Length - 1);
        }
        indent = indent.Substring(0, indent.Length - 1);
        WriteLine("}");
    }

    private void WriteBreakStatement(BreakStatement breakStatement)
    {
        WriteJumpStatement(breakStatement.Comparison, "break");
    }

    private void WriteJumpStatement(HlslTreeNode comparisonNode, string keyword)
    {
        if (comparisonNode == null)
        {
            WriteLine($"{keyword};");
            return;
        }

        bool? constantComparison = ConstantMatcher.TryEvaluateComparison(comparisonNode);
        if (constantComparison.HasValue && constantComparison.Value)
        {
            WriteLine($"{keyword};");
        }
        else
        {
            string comparison = _compiler.CompilePredicate([Reduce(comparisonNode)]);
            WriteLine($"if ({comparison}) {{");
            indent += "\t";
            WriteLine($"{keyword};");
            indent = indent.Substring(0, indent.Length - 1);
            WriteLine("}");
        }
    }

    private void WriteIfStatement(IfStatement ifStatement)
    {
        IfStatement opposite = _oppositeToJoin;
        _oppositeToJoin = null;
        WriteIfStatementTempVariables(ifStatement);
        if (opposite != null)
        {
            WriteIfStatementTempVariables(opposite);
        }

        HlslTreeNode[] comparison = ifStatement.Comparison;
        IList<IStatement> trueBody = ifStatement.TrueBody;
        IList<IStatement> falseBody = ifStatement.FalseBody;
        // An empty if side with an else is written as the inverted if. An ordered
        // float test is written negated, `!(a < b)`: `a >= b` is false for a NaN
        // where the else ran, and fxc compiles the negation back to if/else.
        bool negated = false;
        if (opposite == null && trueBody.Count == 0 && falseBody != null && Inverted(comparison) is HlslTreeNode[] inverted)
        {
            negated = comparison.Select(Reduce).Any(c => c is ComparisonNode { IsInteger: false }
                and not { Comparison: IfComparison.EQ or IfComparison.NE });
            if (!negated)
            {
                comparison = inverted;
            }
            trueBody = falseBody;
            falseBody = null;
        }

        // A D3D9 `if_<rel>` repeats one test per component; collapse identical ones
        // to a scalar (a `(half4)` comparison would be X3019).
        comparison = [.. comparison.Select(c => ReadAssignedFlag(ifStatement, c))];
        var tested = comparison.Select(Reduce).ToList();
        if (tested.Count > 1
            && tested.All(c => NodeGrouper.AreNodesEquivalent(c, tested[0])))
        {
            tested = [tested[0]];
        }
        // Name the condition's repeated operands above the if. The predicate itself
        // stays unnamed (see IStatement.NamedHeldNodes); its operands cost nothing.
        WriteSharedSubexpressions([[.. tested]]);
        if (WritesFlowAttributes || ifStatement.HasBranchAttribute)
        {
            WriteLine("[branch]");
        }
        string condition = _compiler.CompilePredicate(tested);
        if (negated)
        {
            condition = $"!({condition})";
        }
        // An if that only returns is written `if (c) return a;`. The body goes to a
        // buffer first to see if it is one line, so it is compiled once.
        if (opposite == null && falseBody == null && trueBody.Count == 1 && trueBody[0] is ReturnStatement { Comparison: null })
        {
            System.IO.TextWriter outer = internalWriter;
            string outerIndent = indent;
            var buffer = new System.IO.StringWriter();
            internalWriter = buffer;
            indent = "";
            try
            {
                WriteStatements(trueBody);
            }
            finally
            {
                internalWriter = outer;
                indent = outerIndent;
            }
            string[] lines = buffer.ToString().Replace("\r\n", "\n").TrimEnd('\n').Split('\n');
            if (lines.Length == 1 && lines[0].StartsWith("return"))
            {
                WriteLine($"if ({condition}) {lines[0]}");
                return;
            }
            WriteLine($"if ({condition}) {{");
            foreach (string line in lines)
            {
                if (line.Length == 0)
                {
                    WriteLine();
                }
                else
                {
                    WriteLine("\t" + line);
                }
            }
            WriteLine("}");
            return;
        }
        WriteLine($"if ({condition}) {{");
        indent += "\t";
        // Under `a == b` of integers, a first statement's `a = b;` changes no bit:
        // fxc's `mov r0.w, r2.x` before a break the compare-exchange loop takes once
        // the value it expected came back.
        if (opposite == null && !negated && tested is [ComparisonNode { Comparison: IfComparison.EQ, IsInteger: true,
                Left: TempVariableNode left, Right: TempVariableNode right }]
            && trueBody.Count != 0 && trueBody[0] is AssignmentStatement first)
        {
            _equalOnEntry = (first, left, right);
        }
        try
        {
            WriteStatements(trueBody);
        }
        finally
        {
            _equalOnEntry = null;
        }
        if (opposite != null)
        {
            // The other if's else runs where c holds, after this side.
            WriteStatements(opposite.FalseBody);
            falseBody = opposite.TrueBody;
        }
        indent = indent.Substring(0, indent.Length - 1);
        if (falseBody != null)
        {
            // An else whose statements all came to nothing (copies merged away) is
            // left out rather than written `else {}`.
            System.IO.TextWriter outer = internalWriter;
            var buffer = new System.IO.StringWriter();
            internalWriter = buffer;
            indent += "\t";
            try
            {
                WriteStatements(falseBody);
            }
            finally
            {
                internalWriter = outer;
                indent = indent.Substring(0, indent.Length - 1);
            }
            string written = buffer.ToString().Replace("\r\n", "\n");
            if (written.Length != 0)
            {
                WriteLine("} else {");
                foreach (string line in written.TrimEnd('\n').Split('\n'))
                {
                    internalWriter.WriteLine(line);
                }
            }
        }
        WriteLine("}");
    }

    /// <summary>
    /// Tests a flag the previous statement just assigned through its variable, but
    /// only if the variable is live after the if; otherwise re-testing is cheaper.
    /// Only the statement right before, so nothing reassigns it in between.
    /// </summary>
    private HlslTreeNode ReadAssignedFlag(IfStatement ifStatement, HlslTreeNode test)
    {
        if (test is not ComparisonNode comparison
            || FindPlace(_functionStatements, ifStatement) is not (IList<IStatement> body, int index)
            || index == 0)
        {
            return test;
        }
        HlslTreeNode opposite = comparison.Inverted();
        foreach (TempAssignmentNode assignment in body[index - 1].Outputs.Values.OfType<TempAssignmentNode>())
        {
            if (assignment.Value is not ComparisonNode flag)
            {
                continue;
            }
            _liveness ??= VariableLiveness.Analyze(_functionStatements);
            if (!_liveness.MayBeLiveAfter(assignment.TempVariable, ifStatement))
            {
                continue;
            }
            bool same = IsSameComparison(flag, comparison);
            if (same || (opposite is ComparisonNode inverse && IsSameComparison(flag, inverse)))
            {
                return new ComparisonNode(assignment.TempVariable, new ConstantNode(0),
                    same ? IfComparison.NE : IfComparison.EQ, isInteger: true);
            }
        }
        return test;
    }

    // Either way round: `a <= b` is the same as `b >= a`.
    private static bool IsSameComparison(ComparisonNode a, ComparisonNode b)
    {
        if (a.IsInteger != b.IsInteger || a.IsUnsigned != b.IsUnsigned)
        {
            return false;
        }
        if (a.Comparison == b.Comparison
            && NodeGrouper.AreNodesEquivalent(a.Inputs[0], b.Inputs[0])
            && NodeGrouper.AreNodesEquivalent(a.Inputs[1], b.Inputs[1]))
        {
            return true;
        }
        IfComparison mirrored = b.Comparison switch
        {
            IfComparison.LT => IfComparison.GT,
            IfComparison.GT => IfComparison.LT,
            IfComparison.LE => IfComparison.GE,
            IfComparison.GE => IfComparison.LE,
            _ => b.Comparison,
        };
        return a.Comparison == mirrored
            && NodeGrouper.AreNodesEquivalent(a.Inputs[0], b.Inputs[1])
            && NodeGrouper.AreNodesEquivalent(a.Inputs[1], b.Inputs[0]);
    }

    /// <summary>
    /// The per-component inverse, or null where any component has none.
    /// </summary>
    private static HlslTreeNode[] Inverted(HlslTreeNode[] comparison)
    {
        var inverted = new HlslTreeNode[comparison.Length];
        for (int i = 0; i < comparison.Length; i++)
        {
            if (comparison[i] is not ComparisonNode node || node.Inverted() is not ComparisonNode opposite)
            {
                return null;
            }
            inverted[i] = opposite;
        }
        return inverted;
    }

    private void WriteIfStatementTempVariables(IfStatement ifStatement)
    {
        WriteBlockTempVariables(ifStatement.Outputs, ifStatement.Inputs);
    }

    /// <summary>
    /// Declares the variables a block assigns above it, so they outlive its braces.
    /// </summary>
    private void WriteBlockTempVariables(
        IDictionary<RegisterComponentKey, HlslTreeNode> outputs,
        IDictionary<RegisterComponentKey, HlslTreeNode> inputs)
    {
        // Not variables the block was handed; a register reused for a fresh one is new.
        // A phi hands one only once declared: a loop's phi over a value set first
        // in this block (its entry a zeroed register) hands nothing yet.
        var newAssignments = outputs
            .Where(o => o.Value is TempVariableNode)
            .Where(o => !(inputs.TryGetValue(o.Key, out HlslTreeNode input) && HandsVariable(input, o.Value)
                && (input is not PhiNode || IsDeclared((TempVariableNode)o.Value))))
            .ToDictionary();
        if (newAssignments.Count > 0)
        {
            foreach (var group in GroupAssignments(newAssignments))
            {
                _compiler.Compile(group);

                var variable = group.First() as TempVariableNode;
                // An enclosing block may declare it already; check by number too, as
                // different nodes can share one name.
                if (!_declaredVariables.Add(variable) || !_declaredIndices.Add(variable.DeclarationIndex.Value))
                {
                    continue;
                }
                // Declared ahead of its writes (before an if whose branches assign
                // it), so they say whether it is half.
                if (WritesOnlyPartialPrecision([.. group.Cast<TempVariableNode>()]))
                {
                    foreach (TempVariableNode lane in group.Cast<TempVariableNode>())
                    {
                        lane.IsHalf = true;
                    }
                }
                string size = variable.VariableSize != 1 ? variable.VariableSize.ToString() : "";
                string type = variable.Qualifier + variable.TypeName;
                WriteLine($"{type}{size} {_registers.TemporaryPrefix}{variable.DeclarationIndex};");
            }
        }
    }

    // Whether the input is the variable itself, its assignment, or a phi over it.
    private static bool HandsVariable(HlslTreeNode input, HlslTreeNode variable)
    {
        return ReferenceEquals(input, variable)
            || (input is TempAssignmentNode assignment && ReferenceEquals(assignment.TempVariable, variable))
            || (input is PhiNode phi && phi.Inputs.Any(i => HandsVariable(i, variable)));
    }

    private bool IsDeclared(TempVariableNode variable)
    {
        return _declaredVariables.Contains(variable)
            || (variable.DeclarationIndex is int index && _declaredIndices.Contains(index));
    }

    /// <summary>
    /// A linkage method's return of the one register the body writes.
    /// </summary>
    private void WriteLinkageReturn(ReturnStatement returnStatement)
    {
        // Temps first, except the result register, which the return names itself.
        var temps = returnStatement.Outputs
            .Where(o => o.Key.RegisterKey.IsTempRegister
                && !o.Key.RegisterKey.Equals(_linkageReturnRegister))
            .Where(o => !(returnStatement.Inputs.TryGetValue(o.Key, out var carried)
                && ReferenceEquals(carried, o.Value)))
            .ToDictionary();
        foreach (var group in GroupAssignments(temps))
        {
            WriteLine(CompileAssignment(group));
        }

        HlslTreeNode[] result = [.. Enumerable.Range(0, _linkageReturnComponents).Select(component =>
            ResultOf(returnStatement, new RegisterComponentKey(_linkageReturnRegister, component)))];
        List<HlslTreeNode[]> roots = [result];
        WriteSharedSubexpressions(roots);
        string condition = returnStatement.Comparison == null
            ? null
            : _compiler.CompilePredicate([Reduce(returnStatement.Comparison)]);
        string compiled = _compiler.CompileAsFloat(roots[0]);
        WriteLine(condition == null
            ? $"return {compiled};"
            : $"if ({condition}) return {compiled};");
    }

    // An assignment returns as its variable; an expression is returned inline.
    private HlslTreeNode ResultOf(IStatement statement, RegisterComponentKey key)
    {
        if (!statement.Outputs.TryGetValue(key, out HlslTreeNode value))
        {
            throw new NotImplementedException(
                "a linkage body that returns a register it does not write");
        }
        return Reduce(value is TempAssignmentNode assignment
            ? assignment.TempVariable
            : value);
    }

    private void WriteReturnStatement(ReturnStatement returnStatement)
    {
        // A return can stand in for an assignment statement; write its temps first.
        WriteStatementTempAssignments(returnStatement);

        // With an output struct, write only outputs changed since the last write.
        bool hasOutputStruct = HasOutputStruct;
        var returnedOutputs = returnStatement.Outputs
            .Where(o => o.Key.RegisterKey.IsOutput)
            .Where(o => !(hasOutputStruct
                && returnStatement.Inputs.TryGetValue(o.Key, out var inputNode)
                && o.Value == inputNode))
            // An element a loop over instances stored is its own value after it.
            .Where(o => !(o.Value is RegisterInputNode own && own.RegisterComponentKey.Equals(o.Key)))
            .ToList();
        Dictionary<RegisterComponentKey, HlslTreeNode[]> outputs =
            GroupComponents(returnedOutputs)
                .ToDictionary(r => r.Key, r => r.Value.Select(n => Reduce(n)).ToArray());
        Dictionary<RegisterComponentKey, int[]> outputComponents =
            GroupComponentMasks(returnedOutputs);

        // Returns bypass GroupAssignments, so hoist here and take the groups back.
        List<RegisterComponentKey> outputKeys = [.. outputs.Keys];
        List<HlslTreeNode[]> outputGroups = [.. outputKeys.Select(key => outputs[key])];
        WriteSharedSubexpressions(outputGroups);
        for (int i = 0; i < outputKeys.Count; i++)
        {
            outputs[outputKeys[i]] = outputGroups[i];
        }

        string condition = returnStatement.Comparison == null
            ? null
            : _compiler.CompilePredicate([Reduce(returnStatement.Comparison)]);

        // Compute and geometry shaders return void (`return o;` in a GS is X3079).
        if (_registers.MethodOutputRegisters.Count == 0 || _shader.Type == ShaderType.Geometry)
        {
            WriteLine(condition == null ? "return;" : $"if ({condition}) return;");
        }
        else if (!hasOutputStruct && outputs.Count == 0 && condition == null)
        {
            // Unreachable, e.g. after a switch whose every case returns: nothing was written.
        }
        else if (!hasOutputStruct)
        {
            var single = outputs.Single();
            string compiled = CompileOutput(single.Key, single.Value);
            WriteLine(condition == null
                ? $"return {compiled};"
                : $"if ({condition}) return {compiled};");
        }
        else if (condition != null)
        {
            // Earlier statements wrote the outputs; this only decides to leave.
            WriteLine($"if ({condition}) return{ReturnedOutputs};");
        }
        else
        {
            string outputPrefix = _registers.NamesOutputsAsParameters ? "" : _registers.OutputVariableName + ".";
            foreach (var rootGroup in TempAssignmentOrder.Sort(
                outputs.OrderBy(o => OutputOrder(o.Key)).ThenBy(o => o.Key.ComponentIndex),
                o => o.Value))
            {
                RegisterDeclaration outputRegister = _registers.GetOutputDeclaration(rootGroup.Key);
                string componentMask = ComponentMask(outputComponents[rootGroup.Key], outputRegister);
                string compiled = CompileOutput(rootGroup.Key, rootGroup.Value);
                WriteLine($"{outputPrefix}{RegisterState.OutputFieldName(outputRegister)}{componentMask} = {compiled};");
            }
            // A void function ends without one.
            if (!_registers.NamesOutputsAsParameters
                || !ReferenceEquals(_functionStatements.LastOrDefault(), returnStatement))
            {
                WriteLine();
                WriteLine($"return{ReturnedOutputs};");
            }
        }
    }

    // ` o`, or nothing when the outputs are out parameters.
    private string ReturnedOutputs =>
        _registers.NamesOutputsAsParameters ? "" : " " + _registers.OutputVariableName;

    // Compiled in the output's signature type. An integer output must build an intN,
    // not a floatN: int-to-float-to-int is lossy for large values.
    private string CompileOutput(RegisterComponentKey outputKey, IEnumerable<HlslTreeNode> nodes)
    {
        // By component: a patch constant register can pack a float and a uint.
        RegisterDeclaration declaration = _registers.GetOutputDeclaration(outputKey);
        // A half output needs no half cast on the way in.
        if (declaration.ResultModifier.HasFlag(ResultModifier.PartialPrecision))
        {
            nodes = nodes.Select(node =>
                node is ConvertOperation { TargetType: "half" } cast ? cast.Value : node);
        }
        HlslTreeNode[] values = [.. nodes];
        // An SM4 output is written by a mov, which copies bits: a value of the
        // other kind is reinterpreted, since fxc would have converted it with
        // utof/ftou had the number been meant.
        if (outputKey.RegisterKey is D3D10RegisterKey)
        {
            // A comparison wrote its mask, all ones for true; a bool converts to 1.
            if (declaration.IsInteger && _compiler.CompileConditionsAsMask(values) is string mask)
            {
                return mask;
            }
            if (declaration.IsInteger && values.Any(_compiler.IsFloatValued))
            {
                string call = declaration.ComponentType == 2 ? "asint" : "asuint";
                List<string> parts = [.. values.Select(v => _compiler.IsFloatValued(v)
                    ? $"{call}({_compiler.CompileAsFloat([v])})"
                    : _compiler.CompileAsInteger([v]))];
                return parts.Count == 1 ? parts[0]
                    : $"{(call == "asint" ? "int" : "uint")}{parts.Count}({string.Join(", ", parts)})";
            }
            if (!declaration.IsInteger && values.All(_compiler.IsIntegerValued)
                && !values.All(v => v is ConstantNode))
            {
                return $"asfloat({_compiler.CompileAsInteger(values)})";
            }
            if (!declaration.IsInteger && TryCompileMixedBits(values) is string mixed)
            {
                return mixed;
            }
        }
        // A uint output's constructor is a uint's: `uint2(...)`, not `int2(...)`.
        return declaration.IsInteger
            ? _compiler.CompileAsInteger(values, unsigned: declaration.ComponentType == 1)
            : _compiler.CompileAsFloat(values);
    }

    // Whether the names being compiled are written in the order compiled.
    private bool _hoistedInOrder;

    private void WriteSharedSubexpressions(IList<HlslTreeNode[]> roots)
    {
        bool wasInOrder = _hoistedInOrder;
        _hoistedInOrder = true;
        List<(HlslTreeNode[] Nodes, string Text)> hoisted;
        try
        {
            hoisted = CompileSharedSubexpressions(roots);
        }
        finally
        {
            _hoistedInOrder = wasInOrder;
        }
        foreach ((_, string text) in hoisted)
        {
            WriteLine(text);
        }
    }

    /// <summary>
    /// Names the subexpressions the roots share, one compiled line each. The nodes
    /// are returned too so a caller can sort the lines with its own.
    /// </summary>
    private List<(HlslTreeNode[] Nodes, string Text)> CompileSharedSubexpressions(
        IList<HlslTreeNode[]> roots)
    {
        var compiled = new List<(HlslTreeNode[] Nodes, string Text)>();
        List<HlslTreeNode[]> assignments = TempAssignmentOrder.Sort(
            InChannelOrder(HoistSharedSubexpressions(roots)));
        foreach (HlslTreeNode[] assignment in assignments)
        {
            ReadNamedStructures(assignment);
            MarkPartialPrecision(assignment);
            MarkMinimumPrecision(assignment);
            compiled.Add((assignment, _compiler.Compile(assignment)));
            // Written in this order: a later one may read it by structure.
            if (_hoistedInOrder)
            {
                RecordNamedStructures(assignment);
            }
        }
        return compiled;
    }

    /// <summary>
    /// The swizzle of a partial output write, or "" where it writes the whole member.
    /// </summary>
    private static string ComponentMask(int[] components, RegisterDeclaration declaration)
    {
        if (components.Length >= declaration.MaskedLength)
        {
            return "";
        }
        return "." + string.Concat(components.Select(c => "xyzw"[c]));
    }

    /// <summary>
    /// The lanes each multiply instruction wrote, among the values reachable from
    /// the statements: whether a sum of some of them is a dot depends on the rest.
    /// </summary>
    private static Dictionary<int, HashSet<HlslTreeNode>> IndexInstructionProducts(IEnumerable<HlslTreeNode> values)
    {
        var products = new Dictionary<int, HashSet<HlslTreeNode>>();
        HashSet<HlslTreeNode> seen = HlslTreeNode.NewNodeSet();
        var pending = new Stack<HlslTreeNode>(values.Where(value => value != null));
        while (pending.Count != 0)
        {
            HlslTreeNode node = pending.Pop();
            if (!seen.Add(node))
            {
                continue;
            }
            if (node is MultiplyOperation && node.SourceInstruction != 0)
            {
                if (!products.TryGetValue(node.SourceInstruction, out HashSet<HlslTreeNode> lanes))
                {
                    products[node.SourceInstruction] = lanes = HlslTreeNode.NewNodeSet();
                }
                lanes.Add(node);
            }
            foreach (HlslTreeNode input in node.Inputs)
            {
                pending.Push(input);
            }
        }
        return products;
    }

    private HlslTreeNode Reduce(HlslTreeNode node)
    {
        node = _templateMatcher.Reduce(node);
        NodeFinalizer.Finalize([node], _shader.MajorVersion < 4);
        CastConstantsBesideHalfInputs(node);
        return node;
    }

    /// <summary>
    /// fxc declares an input dcl_pp only where every read of it is half, and a
    /// float constant beside it in an instruction makes the read full precision.
    /// The original's constant was cast half, which leaves nothing in the
    /// bytecode but the _pp, so a _pp instruction reading a half input casts the
    /// constants it reads.
    /// </summary>
    private void CastConstantsBesideHalfInputs(HlslTreeNode root)
    {
        if (!_registers.IsShaderModel3OrEarlier)
        {
            return;
        }
        foreach (ConvertOperation cast in Reachable([root]).OfType<ConvertOperation>()
            .Where(cast => cast.TargetType == "half" && cast.Value is Operation).ToList())
        {
            // The instruction's own nodes: the result and what it built unstamped.
            var reads = new List<(HlslTreeNode Reader, int Index)>();
            var visited = HlslTreeNode.NewNodeSet();
            void Collect(HlslTreeNode node)
            {
                if (!visited.Add(node))
                {
                    return;
                }
                for (int i = 0; i < node.Inputs.Count; i++)
                {
                    HlslTreeNode input = node.Inputs[i];
                    if (input is RegisterInputNode)
                    {
                        reads.Add((node, i));
                    }
                    else if (input is GroupNode
                        || input is Operation and not ConvertOperation && input.SourceInstruction == 0)
                    {
                        Collect(input);
                    }
                }
            }
            Collect(cast.Value);
            if (!reads.Any(read => _compiler.IsPartialPrecisionInput((RegisterInputNode)read.Reader.Inputs[read.Index])))
            {
                continue;
            }
            foreach ((HlslTreeNode reader, int index) in reads)
            {
                var constant = (RegisterInputNode)reader.Inputs[index];
                if (_registers.FindConstant(constant) == null)
                {
                    continue;
                }
                constant.Outputs.Remove(reader);
                var halfConstant = new ConvertOperation(constant, "half");
                reader.Inputs[index] = halfConstant;
                halfConstant.Outputs.Add(reader);
            }
        }
    }

    // Registers whose lanes are all one texture read, each its own channel.
    private static HashSet<RegisterKey> WholeTextureReads(IDictionary<RegisterComponentKey, HlslTreeNode> outputs)
    {
        var registers = new HashSet<RegisterKey>();
        foreach (var register in outputs.GroupBy(o => o.Key.RegisterKey))
        {
            List<TextureLoadOutputNode> reads = [.. register.Select(o => o.Value is TempAssignmentNode { Value: TextureLoadOutputNode read } ? read : null)];
            if (reads.Count > 1 && reads.All(read => read != null
                    && HlslTreeNode.IsSameInstruction(read, reads[0])
                    && (read.Texture?.RegisterComponentKey.ComponentIndex ?? read.ComponentIndex) == register.First(o => ReferenceEquals(((TempAssignmentNode)o.Value).Value, read)).Key.ComponentIndex))
            {
                registers.Add(register.Key);
            }
        }
        return registers;
    }

    private static bool IsPhiRead(HlslTreeNode value)
    {
        return value is TempAssignmentNode assignment
            && assignment.TempVariable.Outputs.Any(reader => reader is PhiNode);
    }

    private List<HlslTreeNode[]> GroupAssignments(IDictionary<RegisterComponentKey, HlslTreeNode> outputs,
        bool atTopLevel = false)
    {
        int firstFresh = _compiler.NextTempVariableIndex;
        var nodeGrouper = new NodeGrouper(_registers);

        var groups = new List<HlslTreeNode[]>();
        // By register, but a component a phi reads (a loop counter's start) is kept
        // apart, or the counter becomes one lane of an unrelated vector. Not a
        // lane of a whole texture read: `float4 t0 = tex2D(s, uv);` with `t0.xyz`
        // changed under an if, not the sample written twice, once for its w.
        HashSet<RegisterKey> wholeReads = WholeTextureReads(outputs);
        var registerGroups = outputs
            .Where(o => o.Key.RegisterKey.IsTempRegister || o.Key.RegisterKey.IsOutput)
            .OrderBy(o => o.Key.ComponentIndex)
            .GroupBy(o => (o.Key.RegisterKey, !wholeReads.Contains(o.Key.RegisterKey) && IsPhiRead(o.Value)))
            .Select(o => o.Select(c => Reduce(c.Value)).ToArray())
            .SelectMany(SplitByLoopUpdates)
            .ToList();
        registerGroups = TempAssignmentOrder.Sort(registerGroups);

        GatherSiblingRows(registerGroups);
        WidenWithSiblingRows(registerGroups);
        WidenWithSiblingLanes(registerGroups);
        NameSiblingLanes(registerGroups);

        // After reducing: naming hides a subexpression from the templates.
        groups.AddRange(InChannelOrder(HoistSharedSubexpressions(registerGroups, atTopLevel)));
        // After hoisting, which folds aliases a lane may read.
        for (int g = 0; g < registerGroups.Count; g++)
        {
            registerGroups[g] = InLanesRead(OneOfEqualLanes(registerGroups[g]));
        }
        int hoistedCount = groups.Count;

        foreach (var registerGroup in registerGroups)
        {
            // Sort before grouping: GroupComponents merges consecutive runs.
            var registerNodes = ClusterByInstruction(TempAssignmentOrder.SortNodes(registerGroup));
            _compiler.Compile(registerNodes);
            List<HlslTreeNode[]> componentGroups =
                [.. nodeGrouper.GroupComponents(registerNodes).Select(g => g.ToArray())];
            // Lanes of one instruction keep register order, not dependency order.
            for (int i = 0; i < componentGroups.Count; i++)
            {
                HlslTreeNode[] lanes = componentGroups[i];
                if (lanes.Length > 1
                    && lanes.All(lane => lane is TempAssignmentNode assignment
                        && HlslTreeNode.IsSameInstruction(assignment.Value, ((TempAssignmentNode)lanes[0]).Value)))
                {
                    componentGroups[i] = [.. lanes.OrderBy(lane => Array.IndexOf(registerGroup, lane))];
                }
                MergeProductRows(componentGroups[i]);
            }
            groups.AddRange(HoistStaleReads(componentGroups));
            groups.AddRange(componentGroups);
        }
        List<HlslTreeNode[]> ordered = TempAssignmentOrder.Sort(InInstructionOrder(groups, hoistedCount));
        OrderLoopEntryValues(ordered, firstFresh);
        OrderReassignments(ordered, firstFresh);
        List<HlslTreeNode[]> cyclic = HoistCyclicReads(ordered);
        List<HlslTreeNode[]> result = cyclic.Count == 0 ? ordered : [.. cyclic, .. ordered];
        NumberInWritingOrder(result, firstFresh);
        return result;
    }

    /// <summary>
    /// A variable whose every lane one instruction computed alike (`add r0, r0.x,
    /// -c0.x`) is that one value: declared a scalar and read as it, `t0`, not a
    /// float4 read as `t0.x` here and `t0.w` there.
    /// </summary>
    private HlslTreeNode[] OneOfEqualLanes(HlslTreeNode[] group)
    {
        if (group.Length < 2
            || !group.All(node => node is TempAssignmentNode assignment
                && assignment.Value is Operation
                && assignment.Value.SourceInstruction != 0
                && HlslTreeNode.IsSameInstruction(assignment.Value, ((TempAssignmentNode)group[0]).Value)
                && NodeGrouper.AreNodesEquivalent(assignment.Value, ((TempAssignmentNode)group[0]).Value)
                && (assignment.TempVariable.DeclarationIndex == null
                    ? (assignment.TempVariable.VariableSize ?? group.Length) == group.Length
                    : assignment.TempVariable.VariableSize == 1)
                && assignment.TempVariable.WritingInstructions.Count == 1
                && !assignment.TempVariable.Outputs.Any(reader => reader is PhiNode)
                && ReferenceEquals(SingleAssignedValue(assignment.TempVariable), assignment.Value))
            // A lane an earlier statement declared a scalar, read there alone, is
            // the one kept; the others read it rather than being declared apart.
            || group.Count(node => ((TempAssignmentNode)node).TempVariable.DeclarationIndex != null) > 1)
        {
            return group;
        }
        var keptAssignment = (TempAssignmentNode)(group.FirstOrDefault(node =>
            ((TempAssignmentNode)node).TempVariable.DeclarationIndex != null) ?? group[0]);
        TempVariableNode kept = keptAssignment.TempVariable;
        foreach (TempAssignmentNode assignment in group.Cast<TempAssignmentNode>().Where(a => !ReferenceEquals(a, keptAssignment)))
        {
            TempVariableNode lane = assignment.TempVariable;
            Rewire(lane, kept);
            new StatementVisitor(_functionStatements).Visit(statement =>
            {
                statement.ReplaceHeldNode(lane, kept);
                foreach (HlslTreeNode node in Reachable(statement.HeldNodes.Where(held => held != null)).ToList())
                {
                    for (int i = 0; i < node.Inputs.Count; i++)
                    {
                        if (ReferenceEquals(node.Inputs[i], lane))
                        {
                            node.Inputs[i] = kept;
                            kept.Outputs.Add(node);
                        }
                    }
                }
                foreach (var map in new[] { statement.Inputs, statement.Outputs })
                {
                    foreach (RegisterComponentKey key in map.Where(e => ReferenceEquals(e.Value, lane))
                        .Select(e => e.Key).ToList())
                    {
                        map[key] = kept;
                    }
                }
            });
        }
        kept.VariableSize = 1;
        return [keptAssignment];
    }

    /// <summary>
    /// A whole variable one instruction wrote in another order than the lanes it
    /// reads (`mul r1.xyzw, r0.xwyz, v1.xwyz`) is laid out as it reads them, so it
    /// and its readers lose the swizzle: `float4 t1 = t0 * i.color;` returned as
    /// `t1`, not `t0.xwyz * i.color.xwyz` returned as `t1.xzwy`. Its lanes are
    /// renumbered, which every reader of the variable reads. A texture read is
    /// laid out by the channels it reads: `gather4 r0, v0, t0.wxyz, s0.x` is
    /// `tex.Gather(s, uv)`, read by `dot(t0, 0.25)`, not `.wxyz` undone as `t0.yzwx`.
    /// </summary>
    private HlslTreeNode[] InLanesRead(HlslTreeNode[] group, bool hoisted = false)
    {
        if (group.Length < 2
            || !group.All(node => node is TempAssignmentNode assignment
                && assignment.Value is Operation or TextureLoadOutputNode
                && assignment.Value.SourceInstruction != 0
                && HlslTreeNode.IsSameInstruction(assignment.Value, ((TempAssignmentNode)group[0]).Value)
                && (assignment.TempVariable.VariableSize ?? group.Length) == group.Length
                && assignment.TempVariable.WritingInstructions.Count == 1
                && !assignment.TempVariable.Outputs.Any(reader => reader is PhiNode)
                // A name hoisted for a statement is assigned there alone.
                && (hoisted || ReferenceEquals(SingleAssignedValue(assignment.TempVariable), assignment.Value))))
        {
            return group;
        }
        TempAssignmentNode[] assignments = [.. group.Cast<TempAssignmentNode>()];
        // Unnumbered, a variable's lanes are its places in the group it is first
        // compiled in, this one.
        bool numbered = assignments.All(assignment => assignment.TempVariable.DeclarationIndex != null);
        if (!numbered && assignments.Any(assignment => assignment.TempVariable.DeclarationIndex != null)
            || numbered && assignments.Select(assignment => assignment.TempVariable.ComponentIndex).Distinct().Count() != group.Length
            || (Channels(assignments) ?? LanesRead([.. assignments.Select(assignment => assignment.Value)])) is not int?[] lanes
            || lanes.Any(lane => lane is not int read || read >= group.Length)
            || lanes.Distinct().Count() != group.Length
            || lanes.Select((lane, i) => lane == (numbered ? assignments[i].TempVariable.ComponentIndex : i)).All(same => same))
        {
            return group;
        }
        if (numbered)
        {
            for (int i = 0; i < assignments.Length; i++)
            {
                assignments[i].TempVariable.ComponentIndex = lanes[i].Value;
            }
        }
        return [.. assignments.Select((assignment, i) => (assignment, lanes[i].Value))
            .OrderBy(pair => pair.Value).Select(pair => (HlslTreeNode)pair.assignment)];
    }

    // Texture reads named for a statement, laid out by their channels as
    // InLanesRead lays out a register's.
    private List<HlslTreeNode[]> InChannelOrder(List<HlslTreeNode[]> named)
    {
        return [.. named.Select(group => group.All(node => node is TempAssignmentNode { Value: TextureLoadOutputNode })
            ? InLanesRead(group, hoisted: true)
            : group)];
    }

    // The channel each lane of a whole texture read reads, where they are all of
    // its channels; else null.
    private static int?[] Channels(TempAssignmentNode[] assignments)
    {
        if (!assignments.All(assignment => assignment.Value is TextureLoadOutputNode { Texture: RegisterInputNode }))
        {
            return null;
        }
        int?[] channels = [.. assignments.Select(assignment =>
            (int?)((TextureLoadOutputNode)assignment.Value).Texture.RegisterComponentKey.ComponentIndex)];
        return channels.Distinct().Count() == channels.Length && channels.All(channel => channel < channels.Length)
            ? channels
            : null;
    }

    /// <summary>
    /// The variables declared here, numbered in the order they are written: hoists
    /// are numbered before the registers' values, and placed among them since.
    /// </summary>
    private static void NumberInWritingOrder(List<HlslTreeNode[]> groups, int firstFresh)
    {
        // By number: a vector's lanes are variables of one number.
        var lanes = new Dictionary<int, List<TempVariableNode>>();
        var written = new List<int>();
        foreach (TempAssignmentNode assignment in groups.SelectMany(group => group).OfType<TempAssignmentNode>())
        {
            if (assignment.TempVariable.DeclarationIndex is int index && index >= firstFresh)
            {
                if (!lanes.TryGetValue(index, out List<TempVariableNode> variables))
                {
                    lanes[index] = variables = [];
                    written.Add(index);
                }
                variables.Add(assignment.TempVariable);
            }
        }
        List<int> numbers = [.. written.Order()];
        if (numbers.SequenceEqual(written))
        {
            return;
        }
        // Every lane of a number, also ones read but not written here.
        var renamed = new Dictionary<int, int>();
        for (int i = 0; i < written.Count; i++)
        {
            renamed[written[i]] = numbers[i];
        }
        foreach (TempVariableNode variable in lanes.Values.SelectMany(variables => variables))
        {
            variable.DeclarationIndex = renamed[variable.DeclarationIndex.Value];
        }
    }

    /// <summary>
    /// The hoisted names, the first of the groups, each put before the first
    /// register's value computed after it, ahead of sorting by dependency: they
    /// would otherwise all go first, ahead of unrelated values the original
    /// computed before them (`albedo.Sample` and then the normal map it
    /// normalizes), and fxc keeps the order it is given. The registers keep theirs.
    /// </summary>
    private static List<HlslTreeNode[]> InInstructionOrder(List<HlslTreeNode[]> groups, int hoistedCount)
    {
        var memo = new Dictionary<HlslTreeNode, int>(ReferenceEqualityComparer.Instance);
        int Computes(HlslTreeNode node, int depth)
        {
            if (node.SourceInstruction != 0 || depth > 8 || node is TempVariableNode)
            {
                return node.SourceInstruction;
            }
            if (memo.TryGetValue(node, out int known))
            {
                return known;
            }
            int last = 0;
            foreach (HlslTreeNode input in node.Inputs)
            {
                last = Math.Max(last, Computes(input, depth + 1));
            }
            memo[node] = last;
            return last;
        }
        int Key(HlslTreeNode[] group)
        {
            int first = int.MaxValue;
            foreach (HlslTreeNode node in group)
            {
                HlslTreeNode value = node is TempAssignmentNode assignment ? assignment.Value : node;
                int computed = Computes(value, 0);
                if (computed != 0)
                {
                    first = Math.Min(first, computed);
                }
            }
            return first;
        }
        var hoisted = new Queue<(HlslTreeNode[] Group, int Key)>(groups.Take(hoistedCount)
            .Select(group => (group, Key(group))));
        var ordered = new List<HlslTreeNode[]>(groups.Count);
        foreach (HlslTreeNode[] group in groups.Skip(hoistedCount))
        {
            int key = Key(group);
            // In their own order: one hoist may read another.
            while (hoisted.Count > 0 && hoisted.Peek().Key < key)
            {
                ordered.Add(hoisted.Dequeue().Group);
            }
            ordered.Add(group);
        }
        ordered.AddRange(hoisted.Select(entry => entry.Group));
        return ordered;
    }

    /// <summary>
    /// A variable's lanes in the order of the instructions that write them: one
    /// mad writing x, z and w of a register another value fills the y of becomes
    /// `float4(mad, y)` read as `.xzwy`, not `float4(mad.x, y, mad.yz)`, which fxc
    /// splits into a mad per run. Lanes of one instruction stay in their order.
    /// Only where the assignment declares the variable: an existing one's lanes
    /// are laid out already, and reordering its writes only swizzles them.
    /// </summary>
    private static List<HlslTreeNode> ClusterByInstruction(List<HlslTreeNode> nodes)
    {
        if (!nodes.All(node => node is TempAssignmentNode))
        {
            return nodes;
        }
        var clustered = new List<HlslTreeNode>();
        var placed = HlslTreeNode.NewNodeSet();
        for (int n = 0; n < nodes.Count; n++)
        {
            HlslTreeNode node = nodes[n];
            if (!placed.Add(node))
            {
                continue;
            }
            clustered.Add(node);
            HlslTreeNode value = ((TempAssignmentNode)node).Value;
            for (int o = n + 1; o < nodes.Count; o++)
            {
                var other = (TempAssignmentNode)nodes[o];
                if (!placed.Contains(other)
                    && HlslTreeNode.IsSameInstruction(other.Value, value)
                    // A reassignment moved ahead of the ones between may not read
                    // what they assign, nor they its old value: `mad r0.xz` beside
                    // `add r0.y` is `t0 += t3 * w.xy`, not a statement per lane.
                    && (!nodes.Any(x => x is TempAssignmentNode { IsReassignment: true })
                        || nodes.Skip(n + 1).Take(o - n - 1).Where(mid => !placed.Contains(mid))
                            .All(mid => !ReadsAssignment(other, (TempAssignmentNode)mid)
                                && !ReadsAssignment((TempAssignmentNode)mid, other)))
                    && placed.Add(other))
                {
                    clustered.Add(other);
                }
            }
        }
        return clustered;
    }

    // Whether the reader's value reads the assignment or the variable it assigns.
    private static bool ReadsAssignment(TempAssignmentNode reader, TempAssignmentNode assignment)
    {
        return Reachable([reader.Value]).Any(node => ReferenceEquals(node, assignment)
            || ReferenceEquals(node, assignment.TempVariable));
    }

    /// <summary>
    /// Names reads no ordering can satisfy, such as rotated components
    /// (`mul r0.xyz, r0.yzxy, ...`) or a swap, so the parallel assignment is kept.
    /// </summary>
    private List<HlslTreeNode[]> HoistCyclicReads(IList<HlslTreeNode[]> ordered)
    {
        var assignments = new List<HlslTreeNode[]>();
        // A stale variable read beside something the statement assigns earlier (a
        // swap on a condition the statement computes): its old value is copied.
        var oldValueCopies = new Dictionary<HlslTreeNode, TempVariableNode>(ReferenceEqualityComparer.Instance);
        for (int i = 0; i < ordered.Count; i++)
        {
            HashSet<HlslTreeNode> stale = HlslTreeNode.NewNodeSet();
            for (int j = 0; j < i; j++)
            {
                if (!TempAssignmentOrder.ReadsStale(ordered[i], ordered[j]))
                {
                    continue;
                }
                foreach (TempAssignmentNode written in ordered[j].OfType<TempAssignmentNode>())
                {
                    stale.Add(written.TempVariable);
                }
            }
            if (stale.Count == 0)
            {
                continue;
            }
            // The name goes ahead of the whole statement, so it reads nothing the
            // statement assigns but the old values (`i - t.x`, not `m - n` beside it).
            HashSet<HlslTreeNode> assignedBefore = HlslTreeNode.NewNodeSet();
            // A stale variable read here can still be of the new value: the finalizer
            // took which (`m - n` with n assigned to t.x, beside `i - t.x`).
            HashSet<HlslTreeNode> newValueReaders = HlslTreeNode.NewNodeSet();
            for (int j = 0; j < i; j++)
            {
                foreach (TempAssignmentNode written in ordered[j].OfType<TempAssignmentNode>())
                {
                    assignedBefore.Add(written);
                    if (!stale.Contains(written.TempVariable))
                    {
                        assignedBefore.Add(written.TempVariable);
                    }
                    else
                    {
                        newValueReaders.UnionWith(NewValueReaders(written));
                    }
                }
            }
            HashSet<HlslTreeNode> visited = HlslTreeNode.NewNodeSet();
            var stack = new Stack<HlslTreeNode>(ordered[i]);
            while (stack.Count != 0)
            {
                HlslTreeNode node = stack.Pop();
                if (!visited.Add(node))
                {
                    continue;
                }
                if (node is Operation && ReadsAnyOf(node, stale) && !ReadsAnyOf(node, assignedBefore))
                {
                    // Named, so nothing inside it is read stale either.
                    assignments.Add([NameSubexpression(node, CreateTempVariables([node])[0])]);
                    continue;
                }
                foreach (HlslTreeNode input in HlslTreeNode.TraversableInputs(node).ToList())
                {
                    if (stale.Contains(input) && node is not TempAssignmentNode && !newValueReaders.Contains(node))
                    {
                        if (!oldValueCopies.TryGetValue(input, out TempVariableNode copy))
                        {
                            copy = CreateTempVariables([input])[0];
                            oldValueCopies[input] = copy;
                            assignments.Add([new TempAssignmentNode(copy, input)]);
                        }
                        Rewire(input, copy, among: [node]);
                        continue;
                    }
                    stack.Push(input);
                }
            }
        }
        // What the naming above left: reads of the old value beside the new.
        CopyOldBesideNew(ordered, assignments, oldValueCopies);
        return assignments;
    }

    /// <summary>
    /// A group that reads the new value of a reassignment and the old one too
    /// (`s = 0.5 * s; d = c * s_old + d - s`): sorted after the assignment, its
    /// reads the finalizer recorded of the old value take a copy made first.
    /// </summary>
    private void CopyOldBesideNew(IList<HlslTreeNode[]> ordered, List<HlslTreeNode[]> assignments,
        Dictionary<HlslTreeNode, TempVariableNode> oldValueCopies)
    {
        List<TempAssignmentNode> written = [.. ordered.SelectMany(g => g).OfType<TempAssignmentNode>()];
        foreach (TempAssignmentNode reassignment in written
            .Where(a => a.IsReassignment && a.OldValueReaders.Count != 0))
        {
            // Assigned twice here, the old value is not the statement's input.
            if (written.Count(a => ReferenceEquals(a.TempVariable, reassignment.TempVariable)) != 1)
            {
                continue;
            }
            HashSet<HlslTreeNode> oldReaders = Rewritten(ThroughMoves(reassignment.OldValueReaders));
            HashSet<HlslTreeNode> newReaders = NewValueReaders(reassignment);
            foreach (HlslTreeNode[] group in ordered)
            {
                if (!group.OfType<TempAssignmentNode>().Any(a => a.DependsOnNewValueOf.Contains(reassignment)))
                {
                    continue;
                }
                HashSet<HlslTreeNode> visited = HlslTreeNode.NewNodeSet();
                var stack = new Stack<HlslTreeNode>(group);
                while (stack.Count != 0)
                {
                    HlslTreeNode node = stack.Pop();
                    if (node is TempVariableNode || !visited.Add(node))
                    {
                        continue;
                    }
                    HlslTreeNode variable = reassignment.TempVariable;
                    if (node is not TempAssignmentNode && oldReaders.Contains(node) && !newReaders.Contains(node)
                        && node.Inputs.Any(input => ReferenceEquals(input, variable)))
                    {
                        if (!oldValueCopies.TryGetValue(variable, out TempVariableNode copy))
                        {
                            copy = CreateTempVariables([variable])[0];
                            oldValueCopies[variable] = copy;
                            assignments.Add([new TempAssignmentNode(copy, variable)]);
                        }
                        Rewire(variable, copy, among: [node]);
                    }
                    foreach (HlslTreeNode input in HlslTreeNode.TraversableInputs(node))
                    {
                        stack.Push(input);
                    }
                }
            }
        }
    }

    // A move passes the value it read on (`mov r0.z, r1.w`), and is folded away.
    private static HashSet<HlslTreeNode> ThroughMoves(HashSet<HlslTreeNode> readers)
    {
        HashSet<HlslTreeNode> all = HlslTreeNode.NewNodeSet();
        var pending = new Stack<HlslTreeNode>(readers);
        while (pending.Count != 0)
        {
            HlslTreeNode reader = pending.Pop();
            if (!all.Add(reader) || reader is not MoveOperation)
            {
                continue;
            }
            foreach (HlslTreeNode output in reader.Outputs)
            {
                pending.Push(output);
            }
        }
        return all;
    }

    // Recorded nodes as the templates have left them: each, or what replaced it
    // or the node it was folded into.
    private HashSet<HlslTreeNode> Rewritten(HashSet<HlslTreeNode> recorded)
    {
        HashSet<HlslTreeNode> current = HlslTreeNode.NewNodeSet();
        current.UnionWith(recorded);
        foreach ((HlslTreeNode reduced, HlslTreeNode result) in _templateMatcher.Replacements)
        {
            if (recorded.Contains(reduced) || reduced.Inputs.Any(recorded.Contains))
            {
                current.Add(_templateMatcher.Current(result));
            }
            // Rewritten whole (a mad into `a * b + c`), the nodes made for it read
            // what it read; what it had as inputs is outside.
            if (recorded.Contains(reduced))
            {
                HashSet<HlslTreeNode> outside = HlslTreeNode.NewNodeSet();
                foreach (HlslTreeNode node in Reachable(reduced.Inputs))
                {
                    outside.Add(node);
                }
                HashSet<HlslTreeNode> made = HlslTreeNode.NewNodeSet();
                var pending = new Stack<HlslTreeNode>([_templateMatcher.Current(result)]);
                while (pending.Count != 0)
                {
                    HlslTreeNode node = pending.Pop();
                    if (outside.Contains(node) || node is TempVariableNode || !made.Add(node))
                    {
                        continue;
                    }
                    current.Add(node);
                    foreach (HlslTreeNode input in HlslTreeNode.TraversableInputs(node))
                    {
                        pending.Push(input);
                    }
                }
            }
        }
        return current;
    }

    /// <summary>
    /// Names expressions several component groups of one instruction read, when
    /// an earlier group overwrites what they read. Needed for correctness, at any size.
    /// </summary>
    private List<HlslTreeNode[]> HoistStaleReads(IList<HlslTreeNode[]> componentGroups)
    {
        if (componentGroups.Count < 2)
        {
            return [];
        }

        HashSet<HlslTreeNode> overwritten = HlslTreeNode.NewNodeSet();
        foreach (HlslTreeNode root in componentGroups.SelectMany(g => g))
        {
            if (root is TempAssignmentNode assignment)
            {
                overwritten.Add(assignment.TempVariable);
            }
        }
        if (overwritten.Count == 0)
        {
            return [];
        }

        // A node read by more than one group is read after the first has run.
        var readers = new Dictionary<HlslTreeNode, int>(ReferenceEqualityComparer.Instance);
        for (int i = 0; i < componentGroups.Count; i++)
        {
            foreach (HlslTreeNode node in Reachable(componentGroups[i]))
            {
                readers.TryGetValue(node, out int count);
                readers[node] = count + 1;
            }
        }

        var assignments = new List<HlslTreeNode[]>();
        HashSet<HlslTreeNode> visited = HlslTreeNode.NewNodeSet();
        var stack = new Stack<HlslTreeNode>(componentGroups.SelectMany(g => g));
        while (stack.Count != 0)
        {
            HlslTreeNode node = stack.Pop();
            if (!visited.Add(node))
            {
                continue;
            }

            if (node is Operation
                && readers.TryGetValue(node, out int count) && count > 1
                && ReadsAnyOf(node, overwritten))
            {
                // Named, so nothing inside it is read stale either.
                assignments.Add([NameSubexpression(node, CreateTempVariables([node])[0])]);
                continue;
            }

            foreach (HlslTreeNode input in HlslTreeNode.TraversableInputs(node))
            {
                stack.Push(input);
            }
        }
        return assignments;
    }

    private static IEnumerable<HlslTreeNode> Reachable(IEnumerable<HlslTreeNode> roots)
    {
        HashSet<HlslTreeNode> seen = HlslTreeNode.NewNodeSet();
        var stack = new Stack<HlslTreeNode>(roots);
        while (stack.Count != 0)
        {
            HlslTreeNode node = stack.Pop();
            if (!seen.Add(node))
            {
                continue;
            }
            yield return node;
            foreach (HlslTreeNode input in HlslTreeNode.TraversableInputs(node))
            {
                stack.Push(input);
            }
        }
    }

    // Nodes a statement may write out unnamed and still be compiled to measure:
    // a large real statement holds a few hundred thousand, measured in well under
    // a second.
    private const long WrittenOutBudget = 1_000_000;

    /// <summary>
    /// How many nodes the roots' text holds with nothing named: a node read twice
    /// is written twice. Counting stops past the budget.
    /// </summary>
    private static long WrittenOutSize(IEnumerable<HlslTreeNode> roots)
    {
        var rootSet = HlslTreeNode.NewNodeSet();
        foreach (HlslTreeNode root in roots)
        {
            rootSet.Add(root);
        }
        // Inputs first: a node is sized once all its inputs are.
        var sizes = new Dictionary<HlslTreeNode, long>(ReferenceEqualityComparer.Instance);
        var stack = new Stack<(HlslTreeNode Node, bool Expanded)>(rootSet.Select(root => (root, false)));
        while (stack.Count != 0)
        {
            (HlslTreeNode node, bool expanded) = stack.Pop();
            if (sizes.ContainsKey(node))
            {
                continue;
            }
            if (!expanded)
            {
                stack.Push((node, true));
                foreach (HlslTreeNode input in HlslTreeNode.TraversableInputs(node))
                {
                    if (!sizes.ContainsKey(input))
                    {
                        stack.Push((input, false));
                    }
                }
                continue;
            }
            long size = 1;
            foreach (HlslTreeNode input in HlslTreeNode.TraversableInputs(node))
            {
                size = Math.Min(size + sizes[input], WrittenOutBudget + 1);
            }
            sizes[node] = size;
        }
        long total = 0;
        foreach (HlslTreeNode root in rootSet)
        {
            total = Math.Min(total + sizes[root], WrittenOutBudget + 1);
        }
        return total;
    }

    private static bool ReadsAnyOf(HlslTreeNode node, HashSet<HlslTreeNode> variables)
    {
        return Reachable([node]).Any(variables.Contains);
    }

    /// <summary>
    /// Lanes of one instruction that compute the same value are one value: `div
    /// r0.xyzw, r0.xyxy, v0.wwww` read as `.yxzw` is `float2 t0 = p.xy / w`, read
    /// lane by lane, not a float4 of two copies or its lanes named one by one. A
    /// register root keeps its node; its statement writes it.
    /// </summary>
    private static void MergeEqualLanes(IList<HlslTreeNode[]> registerGroups)
    {
        HashSet<HlslTreeNode> roots = HlslTreeNode.NewNodeSet();
        roots.UnionWith(registerGroups.SelectMany(group => group));
        List<HlslTreeNode> lanes = [.. Reachable(roots)
            .Where(node => node is Operation && node.SourceInstruction != 0 && !roots.Contains(node))];
        foreach (IGrouping<int, HlslTreeNode> instruction in lanes
            .GroupBy(node => node.SourceInstruction).OrderBy(group => group.Key))
        {
            List<List<HlslTreeNode>> values = [];
            foreach (HlslTreeNode lane in instruction.OrderBy(node => node.SourceComponent))
            {
                if (values.FirstOrDefault(value => NodeGrouper.AreNodesEquivalent(value[0], lane)) is List<HlslTreeNode> twins)
                {
                    twins.Add(lane);
                }
                else
                {
                    values.Add([lane]);
                }
            }
            // Only a vector computed again whole: lanes x and y alike beside z
            // (`saturate(d) + float3(0.2, 0.2, 0.25)`) read best as the three.
            if (values.Count < 2 || values[0].Count < 2 || values.Any(value => value.Count != values[0].Count))
            {
                continue;
            }
            foreach (List<HlslTreeNode> value in values)
            {
                foreach (HlslTreeNode twin in value.Skip(1))
                {
                    twin.Replace(value[0]);
                }
            }
        }
    }

    /// <summary>
    /// Lanes one instruction wrote as a vector, read lane by lane here but as
    /// vectors by a later statement, are one variable: numbered here first, or
    /// this statement's readers number each lane alone. A wireframe's edge
    /// differences, held across an emit in `r0.xyzw`, are read apart by the
    /// area before it and by `length(t2.xy)` and `length(t2.zw)` after. Read
    /// as a vector here too, they are left to that reader, which knows the
    /// order they are read in (`rw[t0]` of an `ftou r0.xy, v0.yx`).
    /// </summary>
    private void NumberWrittenVectors(IList<HlslTreeNode[]> registerGroups)
    {
        var nodeGrouper = new NodeGrouper(_registers);
        HashSet<HlslTreeNode> inStatement = null;
        HashSet<HlslTreeNode> InStatement()
        {
            if (inStatement == null)
            {
                inStatement = HlslTreeNode.NewNodeSet();
                inStatement.UnionWith(Reachable(registerGroups.SelectMany(group => group)));
            }
            return inStatement;
        }
        foreach (HlslTreeNode[] group in registerGroups)
        {
            if (group.Length < 2 || !group.All(node => node is TempAssignmentNode { IsReassignment: false } assignment
                && assignment.TempVariable.DeclarationIndex == null
                && assignment.Value.SourceInstruction != 0
                && HlslTreeNode.IsSameInstruction(assignment.Value, ((TempAssignmentNode)group[0]).Value)))
            {
                continue;
            }
            List<HlslTreeNode> nodes = ClusterByInstruction(TempAssignmentOrder.SortNodes(group));
            foreach (IList<HlslTreeNode> lanes in nodeGrouper.GroupComponents(nodes))
            {
                if (lanes.Count < 2
                    // A broadcast is one value (OneOfEqualLanes), not a vector.
                    || lanes.All(lane => NodeGrouper.AreNodesEquivalent(
                        ((TempAssignmentNode)lane).Value, ((TempAssignmentNode)lanes[0]).Value)))
                {
                    continue;
                }
                List<TempVariableNode> variables = [.. lanes.Select(lane => ((TempAssignmentNode)lane).TempVariable)];
                List<GroupNode> vectorReaders = [.. variables.SelectMany(variable => variable.Outputs).OfType<GroupNode>()
                    .Distinct(ReferenceEqualityComparer.Instance).Cast<GroupNode>()
                    .Where(vector => vector.Inputs.Intersect(variables, ReferenceEqualityComparer.Instance).Skip(1).Any())];
                if (vectorReaders.Count != 0 && !vectorReaders.Any(InStatement().Contains))
                {
                    _compiler.Compile(variables);
                }
            }
        }
    }

    /// <summary>
    /// Minimum size of a shared subexpression worth naming; smaller repeats are
    /// left to the text pass. Unnamed, shared values grow the output exponentially.
    /// </summary>
    private const int SharedSubexpressionThreshold = 8;

    private List<HlslTreeNode[]> HoistSharedSubexpressions(
        IList<HlslTreeNode[]> registerGroups, bool atTopLevel = false)
    {
        MergeEqualLanes(registerGroups);
        // Roots are reduced and nothing is named yet: the point to recover idioms.
        IdiomRecovery.Recover(registerGroups, _grouper.MatrixMultiplicationGrouper,
            _registers.IsShaderModel3OrEarlier, _shader.Type == ShaderType.Hull);
        ReadEarlierNames(registerGroups);
        List<HlslTreeNode[]> rerolled = RerollSums(registerGroups);

        var roots = HlslTreeNode.NewNodeSet();
        foreach (HlslTreeNode[] group in registerGroups)
        {
            foreach (HlslTreeNode root in group)
            {
                roots.Add(root);
            }
        }

        var consumers = new Dictionary<HlslTreeNode, int>(ReferenceEqualityComparer.Instance);
        var order = new List<HlslTreeNode>();
        var seen = HlslTreeNode.NewNodeSet();
        var stack = new Stack<HlslTreeNode>(roots);
        while (stack.Count != 0)
        {
            HlslTreeNode node = stack.Pop();
            if (!seen.Add(node))
            {
                continue;
            }
            order.Add(node);
            foreach (HlslTreeNode input in HlslTreeNode.TraversableInputs(node))
            {
                consumers.TryGetValue(input, out int count);
                consumers[input] = count + 1;
                stack.Push(input);
            }
        }

        // Out-parameter calls (GetDimensions etc.) have no expression form: always named.
        List<HlslTreeNode[]> resourceInfo = NameResourceInfo(order);
        resourceInfo.InsertRange(0, rerolled);
        resourceInfo.AddRange(NameTiledAccesses(order));
        resourceInfo.AddRange(NamePreciseValues(registerGroups, order, roots));
        resourceInfo.AddRange(NameConsumes(order));
        resourceInfo.AddRange(NameDoubleBits(order));

        // Before measuring, which numbers the variables it reads.
        NumberWrittenVectors(registerGroups);

        // Named: sizeable subexpressions written more than once, then repeated text.
        // Counted from compiled text, not graph consumers: a length inside a
        // normalize has many consumers but is never written out. Text too large to
        // compile (a chain of values each read twice doubles at every link) is
        // counted by consumers instead; naming them makes it small enough.
        CompileMeasurement measured = null;
        Dictionary<HlslTreeNode, int> written =
            WrittenOutSize(registerGroups.SelectMany(g => g)) <= WrittenOutBudget
                ? (measured = MeasureAndNumber(registerGroups)).WrittenCounts()
                : consumers;

        // Deepest first, so an inner shared node is named before its container.
        var candidates = new List<HlslTreeNode>();
        for (int i = order.Count - 1; i >= 0; i--)
        {
            HlslTreeNode node = order[i];
            // Operations and the call-like output nodes; keep in step with IsNameable.
            // In a rerolled loop's body, a term other terms read too is named: a
            // weight both summed and weighting, `t2 += t3`.
            if (roots.Contains(node) && !(_inRerolledBody && node.Outputs.Count != 0)
                || node is not (Operation or NormalizeOutputNode or ReflectOutputNode
                    or MatrixMultiplyOutputNode)
                || !IsNameable(node))
            {
                continue;
            }
            if (!consumers.TryGetValue(node, out int count) || count < 2)
            {
                continue;
            }
            if (!written.TryGetValue(node, out int writtenCount) || writtenCount < 2)
            {
                continue;
            }
            // A scalar or vector element read at a computed address is named
            // however small: the source read `uint packed = influences[v.first +
            // k];` once, then took its halves, not the element again for each. Not
            // a struct's member, read by its name (`lights[t8].intensity`), nor
            // groupshared memory, which has no element type to go by.
            // A rounding written three times or more is named however small: a
            // layer blend's `lo = floor(l)`, read as a layer, plus one, and in `l - lo`.
            if (CountReachable(node) <= SharedSubexpressionThreshold
                && !(node is FloorOperation && writtenCount >= 3 && count >= 3)
                // A float made double, written twice: fxc folds no `-(double)x` into
                // the `(double)x` beside it, and converts it again (`ftod r1.xy, -r0.x`).
                && !(node is ConvertOperation { TargetType: "double", Value: Operation and not LoadStructuredNode })
                && !(node is LoadStructuredNode { Address: Operation, IsRaw: false, IsGroupShared: false } load
                    && load.Inputs[2] is RegisterInputNode resource
                    && _registers.HasVectorStructuredElement(resource.RegisterComponentKey.RegisterKey)))
            {
                continue;
            }
            candidates.Add(node);
        }
        HashSet<HlslTreeNode> reachable = HlslTreeNode.NewNodeSet();
        foreach (HlslTreeNode node in order)
        {
            reachable.Add(node);
        }
        resourceInfo.AddRange(NameCandidates(candidates, reachable, roots));
        ReadNamedRootLoads(resourceInfo, registerGroups, roots);
        // Nothing named since the measurement: it is the first round's compile.
        resourceInfo.AddRange(NameRepeatedText(registerGroups, resourceInfo, roots,
            resourceInfo.Count == 0 ? measured : null));
        // From the first number before the fold, which may drop the variable holding it.
        int? firstNumber = FirstNumber(resourceInfo);
        bool folded = FoldLaneAliases(resourceInfo, registerGroups);
        if (atTopLevel && FoldStatementAliases(resourceInfo, registerGroups) is int freed)
        {
            // Its number, if nothing left holds one up to the names', is theirs.
            if (firstNumber is int names && freed < names
                && !registerGroups.SelectMany(g => g).OfType<TempAssignmentNode>().Any(assignment =>
                    assignment.TempVariable.DeclarationIndex is int index && index >= freed && index < names))
            {
                firstNumber = freed;
                folded = true;
            }
        }
        if (MergeVectorReads(resourceInfo, _lastRecording) | folded)
        {
            CloseUpNumbering(resourceInfo, firstNumber);
        }
        List<HlslTreeNode[]> named = Renumber(resourceInfo, registerGroups);
        RecordNames(named);
        InheritNewValueReads(named, registerGroups);
        return named;
    }

    /// <summary>
    /// Temporaries numbered in the order the body first writes them, keeping the
    /// numbers it uses. A name made when its statement is written, after the
    /// others were numbered, would otherwise come out of turn: a rerolled loop's
    /// body after a value read below the loop, a tiled access's status declared
    /// before the texel.
    /// </summary>
    protected override string FinishFunctionBody(string signature, string body)
    {
        _literalTables.AddRange(_pendingLiteralTables.Select(pending => (signature, pending.Table)));
        _pendingLiteralTables.Clear();
        body = WithoutUnreadOffsetLanes(body);
        var pattern = new System.Text.RegularExpressions.Regex(
            $@"(?<![\w.]){System.Text.RegularExpressions.Regex.Escape(_registers.TemporaryPrefix)}(\d+)\b");
        if (pattern.IsMatch(signature))
        {
            return body;
        }
        List<int> order = [.. pattern.Matches(body).Select(match => int.Parse(match.Groups[1].Value)).Distinct()];
        // Contiguous: a name taken but never written leaves no gap.
        List<int> sorted = [.. Enumerable.Range(order.Count == 0 ? 0 : order.Min(), order.Count)];
        if (order.SequenceEqual(sorted))
        {
            return body;
        }
        Dictionary<int, int> renumbered = order.Zip(sorted).ToDictionary(pair => pair.First, pair => pair.Second);
        return pattern.Replace(body, match =>
            _registers.TemporaryPrefix + renumbered[int.Parse(match.Groups[1].Value)]);
    }

    /// <summary>
    /// A scalar plus literal offsets, `uint4 t0 = x + uint4(4, 3, 5, 2)`, of which
    /// only some lanes are read: fxc's packed indices once a loop rerolled after
    /// the line was written reads the others no more. Declared as the lanes read,
    /// `uint t0 = x + 4`.
    /// </summary>
    private static string WithoutUnreadOffsetLanes(string body)
    {
        var declaration = new System.Text.RegularExpressions.Regex(
            @"^(?<indent>\t+)(?<type>u?int|float|half|double)(?<n>[2-4]) (?<name>\w+) = (?<scalar>[\w.\[\]]+\.[xyzw]) \+ \k<type>\k<n>\((?<offsets>[^()]*)\);\r$",
            System.Text.RegularExpressions.RegexOptions.Multiline);
        foreach (System.Text.RegularExpressions.Match match in declaration.Matches(body).Reverse())
        {
            string name = match.Groups["name"].Value;
            string[] offsets = match.Groups["offsets"].Value.Split(", ");
            if (offsets.Length != int.Parse(match.Groups["n"].Value, System.Globalization.CultureInfo.InvariantCulture))
            {
                continue;
            }
            string rest = body[(match.Index + match.Length)..];
            var uses = System.Text.RegularExpressions.Regex.Matches(rest, $@"(?<![\w.]){name}\b(?<swizzle>\.[xyzw]+)?(?<assigned>\s*[-+*/%|&^<>]*=(?!=))?");
            if (uses.Count == 0 || uses.Any(use => !use.Groups["swizzle"].Success || use.Groups["assigned"].Success))
            {
                continue;
            }
            List<int> read = [.. uses.SelectMany(use => use.Groups["swizzle"].Value[1..]).Select(c => "xyzw".IndexOf(c)).Distinct().Order()];
            if (read.Count == offsets.Length || read.Any(lane => lane >= offsets.Length))
            {
                continue;
            }
            string type = match.Groups["type"].Value;
            string scalar = match.Groups["scalar"].Value;
            string value = read.Count == 1
                ? offsets[read[0]] switch
                {
                    "0" => scalar,
                    string negative when negative.StartsWith('-') => $"{scalar} - {negative[1..]}",
                    string positive => $"{scalar} + {positive}",
                }
                : $"{scalar} + {type}{read.Count}({string.Join(", ", read.Select(lane => offsets[lane]))})";
            string line = $"{match.Groups["indent"].Value}{type}{(read.Count == 1 ? "" : read.Count)} {name} = {value};\r";
            rest = System.Text.RegularExpressions.Regex.Replace(rest, $@"(?<![\w.]){name}\.(?<swizzle>[xyzw]+)\b", use =>
            {
                string lanes = use.Groups["swizzle"].Value;
                return read.Count == 1 && lanes.Length == 1 ? name
                    : $"{name}.{string.Concat(lanes.Select(c => "xyzw"[read.IndexOf("xyzw".IndexOf(c))]))}";
            });
            // Read once, as the next line's subscript: `g0[x + 4] = ...`, as a
            // one-lane index needs no name.
            string nextLine = rest.TrimStart('\n').Split("\r\n", 2)[0];
            if (read.Count == 1 && uses.Count == 1 && nextLine.StartsWith(match.Groups["indent"].Value + "\t") == false
                && nextLine.StartsWith(match.Groups["indent"].Value) && nextLine.Contains($"[{name}]"))
            {
                body = body[..match.Index] + rest.TrimStart('\n').Replace($"[{name}]", $"[{value}]");
                continue;
            }
            body = body[..match.Index] + line + rest;
        }
        return body;
    }

    // Iterations an unrolled sum needs before it is written as a loop again.
    private const int RerollMinimumCount = 3;

    // One lane's unrolled sum: its top, the add nodes joining it, the iterations'
    // terms in counter order with the leaves each pairs with the first's, and the
    // addends that are no iteration.
    private sealed record UnrolledSum(
        HlslTreeNode Top,
        List<HlslTreeNode> Chain,
        List<HlslTreeNode> Iterations,
        List<List<(HlslTreeNode First, HlslTreeNode Leaf)>> Leaves,
        List<int> Varying,
        List<HlslTreeNode> Rest)
    {
        // The uniform a guarded sum's loop runs up to, or null for a fixed count.
        public RegisterInputNode Bound { get; init; }

        // A sum of one sample at offsets on a grid, null for iterations over arrays.
        public TapGrid Grid { get; init; }

        // Every iteration subtracted, `n.xz -= ...`: the loop subtracts its term.
        public bool Subtracted { get; init; }

        // A max or min chain's top, which the loop folds the term in with; null
        // for a sum.
        public Operation Fold { get; init; }
    }

    // A tap's coordinate lane: its base, moved by Factor times a counter times
    // Offset; Axis -1 for a lane no tap moves, 0 for the (inner) column counter,
    // 1 for the row counter.
    private sealed record TapLane(HlslTreeNode Base, HlslTreeNode Offset, int Axis, float Factor);

    // Starts and Counts by axis: [columns] or [columns, rows].
    // First is a texture sample, or a groupshared vector element whose lanes are
    // its column (Inputs[1]) and row (Inputs[0]).
    private sealed record TapGrid(HlslTreeNode First, TapLane[] Lanes, int[] Starts, int[] Counts)
    {
        // A weighted kernel's weights, `tap * w[i]`; null for a sum of bare taps.
        public TapWeights Weights { get; init; }

        // Taps between texels: each moved lane's counter times Stride plus Bias.
        public (float Bias, float Stride) Between { get; init; } = (0, 1);

        // The term of one tap at the counters' starts, null where none is alone.
        public HlslTreeNode StartTerm { get; init; }

        // A tap inside more: the first term, with First in it, and the nodes every
        // term reads alike, which the loop's term reads in place.
        public (HlslTreeNode Term, HashSet<HlslTreeNode> Shared)? Around { get; init; }

        // A groupshared element's input each lane is: [column, row] of a vector's
        // lane, [address] of a one-dimensional array's element.
        public int[] LaneInputs { get; init; }

        // Taps alike but for their immediate texel offsets: Lanes are the offset's
        // components, and the loop's tap takes the counters as its offset.
        public bool MovesOffsets { get; init; }
    }

    // How a weighted kernel's counters read its weights.
    private enum WeightIndex
    {
        // `w[i]`: an array's elements, or one register's components, in turn.
        InTurn,
        // `w[abs(i)]`: a kernel symmetric about counter 0, the taps either side
        // sharing one.
        ByDistance,
        // `w[j * 3 + i]`: a grid's weights row by row in one array.
        RowMajor,
        // `w[j][i]`: a row of the grid per element, a column per component.
        RowComponents,
        // One literal every tap is weighted by alike.
        Constant,
    }

    // Reads: the weights' reads in counter order (the center's on, for
    // ByDistance). Key: the array element counter 0 reads (row 0's x for
    // RowComponents); null for a register's components. Columns: a grid's width.
    // ColumnStart: the column counter's start, at component 0 (RowComponents).
    // First: the weight is the product's first factor, `w[i] * tap`.
    // Table: literal weights fxc folded into the taps, declared as a table and read
    // in turn, by distance or row by row; TableOffset is added to the index.
    private sealed record TapWeights(HlslTreeNode[] Reads, RegisterComponentKey Key, WeightIndex Index,
        int Columns = 0, int ColumnStart = 0, bool First = false)
    {
        public float[] Table { get; init; }

        public int TableOffset { get; init; }
    }

    /// <summary>
    /// Writes a sum fxc unrolled from a loop over constant arrays as the loop again:
    /// `float4 t0 = 0; for (int i = 0; i &lt; 8; i++) { t0 += tex2D(s, uv +
    /// offsets[i].xy) * offsets[i].z; }`, not eight samples and eight products. The
    /// iterations are alike but for the array elements they read, one apart, and
    /// a register's components in turn (`w[i]`). fxc unrolls the loop again, as it
    /// did the original.
    /// </summary>
    private List<HlslTreeNode[]> RerollSums(IList<HlslTreeNode[]> registerGroups)
    {
        var assignments = new List<HlslTreeNode[]>();
        // By the group they were found under, and how deep in another sum: lanes
        // of one variable.
        var origins = new Dictionary<UnrolledSum, (int Group, int Depth)>(ReferenceEqualityComparer.Instance);
        var sums = new List<UnrolledSum>();
        var seen = HlslTreeNode.NewNodeSet();
        _sumSearchGroups = registerGroups;
        for (int g = 0; g < registerGroups.Count; g++)
        {
            foreach ((UnrolledSum sum, int depth) in FindUnrolledSums(registerGroups[g]
                .Select(root => root is TempAssignmentNode assignment ? assignment.Value : root), seen))
            {
                origins[sum] = (g, depth);
                sums.Add(sum);
            }
        }
        (_sumSearchGroups, _sumSearchLive) = (null, null);
        while (sums.Count != 0)
        {
            // The lanes of one loop: as many iterations, from the same element of
            // whatever arrays they share.
            UnrolledSum first = sums[0];
            Dictionary<object, int> firstStarts = IterationStarts(first);
            List<UnrolledSum> lanes = first.Grid != null ? [.. sums.Where(lane => IsSameGrid(first, lane))] : [.. sums.Where(lane => lane.Iterations.Count == first.Iterations.Count
                && Equals(lane.Bound?.RegisterComponentKey, first.Bound?.RegisterComponentKey)
                && IterationStarts(lane) is var starts
                && starts.Keys.Any(firstStarts.ContainsKey)
                && starts.All(start => !firstStarts.TryGetValue(start.Key, out int other) || other == start.Value))];
            sums.RemoveAll(lanes.Contains);
            if (!IsClosed(lanes, registerGroups) || IsSwizzledSampleSum(lanes))
            {
                continue;
            }
            // A variable per group and depth, of at most four lanes, all in one
            // loop: what their iterations share is computed once. Or per vector
            // the sums are read as, where those cut across the groups.
            // Within a group, by the group's lanes reaching each: a lane's own sum
            // in the lane's place, and one they share (`wsum` under every lane's
            // `sum / max(wsum, e)`) apart from them.
            Dictionary<UnrolledSum, (string Reach, int Place)> reach = ReachingLanes(lanes, origins, registerGroups);
            List<List<UnrolledSum>> variables = [.. lanes
                .GroupBy(lane => (origins[lane], lane.Subtracted, reach[lane].Reach))
                .SelectMany(variable => variable.OrderBy(lane => reach[lane].Place).Chunk(4))
                .Select(chunk => chunk.ToList())];
            if (ReadVectors(lanes, variables) is { } read)
            {
                variables = [.. lanes
                    .GroupBy(lane => read.TryGetValue(lane, out var vector)
                        ? (-1, -1, vector.Vector, lane.Subtracted)
                        : (origins[lane].Group, origins[lane].Depth, -1, lane.Subtracted))
                    .SelectMany(variable => variable
                        .OrderBy(lane => read.TryGetValue(lane, out var vector) ? vector.Lane : 0)
                        .Chunk(4))
                    .Select(chunk => chunk.ToList())];
            }
            assignments.AddRange(Reroll(variables, registerGroups));
        }
        return assignments;
    }

    // For each sum, which lanes of its register group reach it: "one" for a sum
    // only one lane reaches, placed at that lane, else the lanes themselves.
    private static Dictionary<UnrolledSum, (string Reach, int Place)> ReachingLanes(List<UnrolledSum> lanes,
        Dictionary<UnrolledSum, (int Group, int Depth)> origins, IList<HlslTreeNode[]> registerGroups)
    {
        var reach = new Dictionary<UnrolledSum, (string, int)>(ReferenceEqualityComparer.Instance);
        var reachable = new Dictionary<(int, int), HashSet<HlslTreeNode>>();
        foreach (UnrolledSum lane in lanes)
        {
            int group = origins[lane].Group;
            HlslTreeNode[] roots = registerGroups[group];
            var reaching = new List<int>();
            for (int i = 0; i < roots.Length; i++)
            {
                if (!reachable.TryGetValue((group, i), out HashSet<HlslTreeNode> nodes))
                {
                    nodes = HlslTreeNode.NewNodeSet();
                    nodes.UnionWith(Reachable([roots[i] is TempAssignmentNode assignment ? assignment.Value : roots[i]]));
                    reachable[(group, i)] = nodes;
                }
                if (nodes.Contains(lane.Top))
                {
                    reaching.Add(i);
                }
            }
            reach[lane] = reaching.Count == 1 ? ("one", reaching[0]) : (string.Join(",", reaching), 0);
        }
        return reach;
    }

    /// <summary>
    /// The vectors a loop's sums are read as after it, each sum's vector and lane,
    /// when they split the sums otherwise than the register groups: fxc packs
    /// `dx` and `dz` of `cross(dz, dx)` across two registers by its own choice,
    /// and lanes named after the registers read as `cross(float3(t2.y, t1.xw),
    /// ...)`. A vector is a group of the sums alone, or either side of a cross
    /// of them; one inside another is the same vector. Null where they agree
    /// with the variables made from the groups, or not with each other.
    /// </summary>
    private Dictionary<UnrolledSum, (int Vector, int Lane)> ReadVectors(List<UnrolledSum> lanes,
        List<List<UnrolledSum>> variables)
    {
        var sumOf = new Dictionary<HlslTreeNode, UnrolledSum>(ReferenceEqualityComparer.Instance);
        foreach (UnrolledSum lane in lanes)
        {
            sumOf[lane.Top] = lane;
        }
        bool AreSums(IList<HlslTreeNode> vector) => vector.Count >= 2
            && vector.All(sumOf.ContainsKey)
            && vector.Distinct(ReferenceEqualityComparer.Instance).Count() == vector.Count;
        var vectors = new List<HlslTreeNode[]>();
        HashSet<HlslTreeNode> seen = HlslTreeNode.NewNodeSet();
        foreach (HlslTreeNode top in sumOf.Keys)
        {
            foreach (HlslTreeNode reader in top.Outputs)
            {
                if (reader is GroupNode group && seen.Add(group) && AreSums(group.Inputs))
                {
                    vectors.Add([.. group.Inputs]);
                }
                if (reader is not MultiplyOperation)
                {
                    continue;
                }
                foreach (GroupNode crossed in reader.Outputs.OfType<SubtractOperation>()
                    .SelectMany(subtract => subtract.Outputs).OfType<GroupNode>())
                {
                    if (!seen.Add(crossed))
                    {
                        continue;
                    }
                    for (int i = 0; i + 3 <= crossed.Inputs.Count; i++)
                    {
                        if (_grouper.CrossProductGrouper.TryGetContext([.. crossed.Inputs.Skip(i).Take(3)]) is var (a, b)
                            && AreSums(a) && AreSums(b))
                        {
                            vectors.Add(a);
                            vectors.Add(b);
                        }
                    }
                }
            }
        }
        // Or read lane by lane by one instruction, in its lanes' order: an
        // average's `0.25 * sum`, one mul.
        if (vectors.Count == 0)
        {
            foreach (var instruction in sumOf.Keys
                .Where(top => top.Outputs.Count == 1 && top.Outputs[0] is Operation { SourceInstruction: > 0 })
                .GroupBy(top => top.Outputs[0].SourceInstruction))
            {
                HlslTreeNode[] vector = [.. instruction.OrderBy(top => top.Outputs[0].SourceComponent)];
                // In the sums' own lanes too: read swizzled, the loop would add
                // swizzled terms (`t1 += color.Load(t0, i).zyxw`).
                if (AreSums(vector) && vector.Select(top => top.Outputs[0].SourceComponent).Distinct().Count() == vector.Length
                    && vector.All(top => top.SourceComponent == top.Outputs[0].SourceComponent))
                {
                    vectors.Add(vector);
                }
            }
        }
        var read = new Dictionary<UnrolledSum, (int Vector, int Lane)>(ReferenceEqualityComparer.Instance);
        var members = new List<HlslTreeNode[]>();
        foreach (HlslTreeNode[] vector in vectors.OrderByDescending(vector => vector.Length))
        {
            // One with a lane taken is inside the vector taking it, else the
            // vectors disagree.
            if (read.TryGetValue(sumOf[vector[0]], out var taken))
            {
                if (!vector.All(members[taken.Vector].Contains))
                {
                    return null;
                }
                continue;
            }
            if (vector.Any(top => read.ContainsKey(sumOf[top])))
            {
                return null;
            }
            for (int lane = 0; lane < vector.Length; lane++)
            {
                read[sumOf[vector[lane]]] = (members.Count, lane);
            }
            members.Add(vector);
        }
        // Only where a vector spans two of the variables: else the lanes keep
        // the order their groups give them.
        return members.Any(vector => vector.Select(top => variables.FindIndex(variable => variable.Contains(sumOf[top])))
                .Distinct().Count() > 1)
            ? read
            : null;
    }

    // The sums under the roots, top-down, whose iterations reroll; not those
    // inside one.
    private List<(UnrolledSum Sum, int Depth)> FindUnrolledSums(IEnumerable<HlslTreeNode> roots, HashSet<HlslTreeNode> seen)
    {
        var sums = new List<(UnrolledSum, int)>();
        foreach (HlslTreeNode root in roots)
        {
            var stack = new Stack<(HlslTreeNode Node, bool InChain, int Depth)>();
            stack.Push((root, false, 0));
            while (stack.Count != 0)
            {
                (HlslTreeNode node, bool inChain, int depth) = stack.Pop();
                if (node is TempVariableNode || !seen.Add(node))
                {
                    continue;
                }
                if ((node is AddOperation or SubtractOperation && !inChain ? TryUnrolledSum(node) ?? TryFlaggedSum(node) ?? TryBlendedSum(node)
                    : node is LinearInterpolateOperation or MoveConditionalOperation && !inChain ? TryBlendedSum(node)
                    : node is MaximumOperation or MinimumOperation or MultiplyOperation && !inChain ? TryUnrolledFold((Operation)node)
                    : node is CompareOperation ? TryGuardedSum(node) : null) is UnrolledSum sum)
                {
                    sums.Add((sum, depth));
                    // What fxc added beside the iterations can hold another sum
                    // (`albedo * diffuse` beside the specular terms).
                    foreach (HlslTreeNode addend in Enumerable.Reverse(sum.Rest))
                    {
                        stack.Push((addend, false, depth + 1));
                    }
                    continue;
                }
                foreach (HlslTreeNode input in node.Inputs.Reverse())
                {
                    // A signed chain's subtracts and negations are in it; an add under
                    // a subtract is still tried as a sum of its own.
                    stack.Push((input, input.Outputs.Count == 1
                        && (node is AddOperation && input is AddOperation
                            || node is MaximumOperation or MinimumOperation or MultiplyOperation && input.GetType() == node.GetType()
                            || node is SubtractOperation or NegateOperation && input is SubtractOperation or NegateOperation), depth));
                }
            }
        }
        return sums;
    }

    // Where the first iteration reads each array (its element) or register (its
    // component).
    private Dictionary<object, int> IterationStarts(UnrolledSum sum)
    {
        var starts = new Dictionary<object, int>();
        foreach (int p in sum.Varying)
        {
            if (sum.Leaves[0][p].Leaf is ConstantNode { IntegerValue: int sample })
            {
                starts[nameof(ResourceLoadNode.SampleIndex)] = sample;
                continue;
            }
            if (sum.Leaves[0][p].Leaf is ConstantNode)
            {
                // A table's literals, by their values: the lanes of one tap read the same.
                if (_tabledLiterals || ResourceElements(sum.Leaves, sum.Varying) == null)
                {
                    starts["literals " + string.Join(", ", sum.Leaves.Select(l => ((ConstantNode)l[p].Leaf).Value))] = 0;
                }
                continue;
            }
            if (ResourceArrayElement(sum.Leaves[0][p].Leaf) is var (resourceArray, resourceElement))
            {
                starts[resourceArray] = resourceElement;
                continue;
            }
            RegisterComponentKey key = ((RegisterInputNode)sum.Leaves[0][p].Leaf).RegisterComponentKey;
            if (sum.Leaves[1][p].Leaf is RegisterInputNode second
                && second.RegisterComponentKey.RegisterKey.Equals(key.RegisterKey))
            {
                starts[key.RegisterKey] = key.ComponentIndex;
            }
            else if (ConstantArrayElement(key) is var (declaration, element, _))
            {
                starts[declaration] = element;
            }
            else if (BufferArrayElement(key) is var (array, bufferElement, _))
            {
                starts[array] = bufferElement;
            }
        }
        return starts;
    }

    // While sums are searched for: the groups, and what their statements reach.
    private IList<HlslTreeNode[]> _sumSearchGroups;
    private HashSet<HlslTreeNode> _sumSearchLive;

    // One reader that a statement reaches, beside readers the templates replaced
    // (a copy of the sum fxc's last mad made, which nothing writes).
    private bool IsReadOnceLive(HlslTreeNode node)
    {
        if (_sumSearchGroups == null)
        {
            return false;
        }
        _sumSearchLive ??= LiveValues(_sumSearchGroups);
        return node.Outputs.Count(_sumSearchLive.Contains) == 1;
    }

    // While a max or min chain is tried as a loop: the chain's operation.
    private Type _foldChain;

    /// <summary>
    /// A max or min fxc unrolled, `c = max(c, tap(k))`, found as a sum is: a chain
    /// of the one operation over terms alike but for what they read. Not a term
    /// that is two taps or a dot of them, which only a sum splits so.
    /// </summary>
    private UnrolledSum TryUnrolledFold(Operation top)
    {
        if (top is MaximumOperation { IsUnsigned: true } or MinimumOperation { IsUnsigned: true })
        {
            return null;
        }
        _foldChain = top.GetType();
        UnrolledSum fold;
        try
        {
            fold = TryUnrolledSum(top, signed: false);
        }
        finally
        {
            _foldChain = null;
        }
        if (fold == null || fold.Bound != null
            || fold.Iterations.Any(term => term is not TextureLoadOutputNode && WeightedTaps(term)?.Length > 1))
        {
            return null;
        }
        // With nothing beside the iterations, the first is the value the loop
        // starts from: a one-axis grid's tap at its start. A product starts from 1.
        if (fold.Rest.Count == 0 && top is not MultiplyOperation
            && (fold.Grid?.Counts.Length != 1 || fold.Grid.StartTerm == null))
        {
            return null;
        }
        return fold with { Fold = top };
    }

    // Read only by copies of one value, each lane of a broadcast `mul oC0, r0.x,
    // r0.y` computing it again: as good as read once.
    private static bool IsReadByCopies(HlslTreeNode node)
    {
        return node.Outputs.Count > 1 && node.Outputs.Skip(1).All(reader => reader.GetType() == node.Outputs[0].GetType()
            && NodeGrouper.AreNodesEquivalent(reader, node.Outputs[0]));
    }

    private UnrolledSum TryUnrolledSum(HlslTreeNode top)
    {
        return TryUnrolledSum(top, signed: false) ?? TryUnrolledSum(top, signed: true)
            ?? WithSteppedLiterals(() => TryUnrolledSum(top, signed: false))
            ?? WithTabledLiterals(() => TryUnrolledSum(top, signed: false));
    }

    // Taps whose iterations differ in literals alone, offsets of no pattern (a
    // Poisson disk's): a loop over a table of them the writer declares, tried last.
    private bool _tabledLiterals;

    private UnrolledSum WithTabledLiterals(Func<UnrolledSum> attempt)
    {
        _tabledLiterals = true;
        try
        {
            return attempt();
        }
        finally
        {
            _tabledLiterals = false;
        }
    }

    // A tabled loop's literal positions: the float literals that vary, at most a
    // float4 of them, each its own node in the first iteration and read nowhere
    // else in it, so the copy can read each from its column of the table. The
    // iteration takes a texture sample: a table of anything else is just a sum
    // written longer. Null where they are no such table.
    private List<int> TabledLiterals(HlslTreeNode first,
        List<List<(HlslTreeNode First, HlslTreeNode Leaf)>> leaves, List<int> varying)
    {
        List<int> positions = [.. varying.Where(p => leaves[0][p].Leaf is ConstantNode { IntegerValue: null })];
        if (positions.Count == 0 || positions.Count > 4
            || positions.Any(p => leaves[0].Count(pair => ReferenceEquals(pair.Leaf, leaves[0][p].Leaf)) != 1)
            || !IterationNodes(first, leaves[0]).Any(node => node is TextureLoadOutputNode))
        {
            return null;
        }
        return positions;
    }

    // Iterations may differ in a literal that steps with a resource array's
    // element (`t[k].Sample(s, uv + k * 0.01)`); tried only where nothing matched
    // without, so no sum that rerolls otherwise is read another way.
    private bool _steppedLiterals;

    private UnrolledSum WithSteppedLiterals(Func<UnrolledSum> attempt)
    {
        _steppedLiterals = true;
        try
        {
            return attempt();
        }
        finally
        {
            _steppedLiterals = false;
        }
    }

    // A literal that may step from iteration to iteration: a float, in the
    // stepped-literal attempt.
    private bool IsSteppedLiteral(HlslTreeNode node) => (_steppedLiterals || _tabledLiterals) && node is ConstantNode { IntegerValue: null };

    // A resource array's element read by a literal index, `t[2]`: its array's name
    // and the element.
    private (string Array, int Element)? ResourceArrayElement(HlslTreeNode node)
    {
        if (node is not RegisterInputNode register || node is IndexedResourceNode
            || register.RegisterComponentKey.RegisterKey is not D3D10RegisterKey
                { OperandType: OperandType.Resource or OperandType.UnorderedAccessView })
        {
            return null;
        }
        var element = System.Text.RegularExpressions.Regex.Match(
            _registers.GetRegisterName(register.RegisterComponentKey.RegisterKey), @"^(\w+)\[(\d+)\]$");
        return element.Success
            ? (element.Groups[1].Value, int.Parse(element.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture))
            : null;
    }

    // The step of literals read beside a resource array's elements: each literal
    // the element times it, as fxc folds `k * step`. Null where they do not step so.
    private static float? LiteralStep(float[] literals, int[] elements)
    {
        int at = Array.FindIndex(elements, element => element != 0);
        if (at < 0)
        {
            return null;
        }
        float step = literals[at] / elements[at];
        for (int m = 0; m < literals.Length; m++)
        {
            if ((float)(elements[m] * step) != literals[m])
            {
                return null;
            }
        }
        return step;
    }

    // Per iteration, the element a sum's resource array position reads; null for none.
    private int[] ResourceElements(List<List<(HlslTreeNode First, HlslTreeNode Leaf)>> leaves, List<int> varying)
    {
        foreach (int p in varying)
        {
            if (ResourceArrayElement(leaves[0][p].Leaf) is not null)
            {
                return [.. leaves.Select(l => ResourceArrayElement(l[p].Leaf)?.Element ?? -1)];
            }
        }
        return null;
    }

    /// <summary>
    /// With <paramref name="signed"/>, through subtracts and negations too: `n.xz
    /// -= cos(phase) * w.xy` per wave is `-a - b - c`, a sum whose iterations are
    /// all subtracted. What is no iteration must then be added.
    /// </summary>
    private UnrolledSum TryUnrolledSum(HlslTreeNode top, bool signed)
    {
        var chain = new List<HlslTreeNode>();
        var terms = new List<HlslTreeNode>();
        HashSet<HlslTreeNode> negative = HlslTreeNode.NewNodeSet();
        var stack = new Stack<(HlslTreeNode Node, bool Negative)>();
        stack.Push((top, false));
        // Where each addend sits: how deep in the chain, and which operand.
        var places = new Dictionary<HlslTreeNode, (int Depth, int Operand)>(ReferenceEqualityComparer.Instance);
        while (stack.Count != 0)
        {
            (HlslTreeNode node, bool negated) = stack.Pop();
            bool linked = ReferenceEquals(node, top) || node.Outputs.Count == 1 || IsReadOnceLive(node)
                || IsReadByCopies(node);
            if ((_foldChain == null ? node is AddOperation : node.GetType() == _foldChain) && linked)
            {
                chain.Add(node);
                int depth = places.TryGetValue(node, out var place) ? place.Depth + 1 : 0;
                places[node.Inputs[1]] = (depth, 1);
                places[node.Inputs[0]] = (depth, 0);
                stack.Push((node.Inputs[1], negated));
                stack.Push((node.Inputs[0], negated));
            }
            else if (signed && node is SubtractOperation subtract && linked)
            {
                chain.Add(node);
                stack.Push((subtract.Subtrahend, !negated));
                stack.Push((subtract.Minuend, negated));
            }
            else if (signed && node is NegateOperation negate && !ReferenceEquals(node, top) && linked)
            {
                chain.Add(node);
                stack.Push((negate.Value, !negated));
            }
            else
            {
                terms.Add(node);
                if (negated)
                {
                    negative.Add(node);
                }
            }
        }
        if (terms.Count < RerollMinimumCount || signed && negative.Count == 0 && !terms.Any(term => term.Inputs.Any(input => input is NegateOperation)))
        {
            return null;
        }
        // Alike terms, each class against its first.
        var classes = new List<List<HlslTreeNode>>();
        foreach (HlslTreeNode term in terms)
        {
            // Signed, alike and adding with the same sign: its own sign, flipped by
            // each negation only one of the two has.
            List<HlslTreeNode> alike = classes.FirstOrDefault(c => !signed
                ? MatchIteration(c[0], term, [])
                : new Negations() is var negations && MatchIteration(c[0], term, [], negations)
                    && (negative.Contains(term) ^ negations.Count % 2 == 1) == negative.Contains(c[0]));
            if (alike != null)
            {
                alike.Add(term);
            }
            else
            {
                classes.Add([term]);
            }
        }
        List<HlslTreeNode> members = classes.OrderByDescending(c => c.Count).First();
        if (members.Count < RerollMinimumCount
            || PairLeaves(members, signed) is not var (leaves, varying))
        {
            return signed ? null : TryTapGrid(top, chain, terms);
        }
        // Signed: what is no iteration is added.
        if (signed && terms.Any(term => negative.Contains(term) && !members.Contains(term)))
        {
            return null;
        }
        // In counter order, then paired again against the first iteration.
        int order = varying.FirstOrDefault(p => leaves[0][p].Leaf is not ConstantNode { IntegerValue: null }, varying[0]);
        members = [.. Enumerable.Range(0, members.Count).OrderBy(m => Position(leaves[m][order].Leaf)).Select(m => members[m])];
        // Only a table's literals vary: in the order fxc added them, the first
        // deepest in the chain, and of the deepest add the second operand (fxc
        // adds the next tap to the sum so far, operands either way round).
        if (_tabledLiterals && leaves[0][order].Leaf is ConstantNode { IntegerValue: null })
        {
            members = [.. members.OrderByDescending(m => places.TryGetValue(m, out var place) ? place.Depth : 0)
                .ThenByDescending(m => places.TryGetValue(m, out var place) ? place.Operand : 0)];
        }
        if (PairLeaves(members, signed) is not var (ordered, orderedVarying)
            || !orderedVarying.SequenceEqual(varying))
        {
            return signed ? null : TryTapGrid(top, chain, terms);
        }
        if (!ReadsAnArrayInTurn(members[0], ordered, varying))
        {
            return signed ? null : TryTapGrid(top, chain, terms);
        }
        HashSet<HlslTreeNode> iterations = HlslTreeNode.NewNodeSet();
        iterations.UnionWith(members);
        // The loop takes the first iteration's term as it is, so its sign.
        return new UnrolledSum(top, chain, members, ordered, varying,
            [.. terms.Where(t => !iterations.Contains(t))])
        {
            Subtracted = negative.Contains(members[0]),
        };
    }

    // Whether the iterations read an array in turn, which makes them a loop (also
    // through an index read in turn, `bones[idx[i]]`), and otherwise only a
    // register's components in turn. Components alone are a dot or a matrix
    // product (a preshader's `mul(p, mul(world, viewProjection))`).
    private bool ReadsAnArrayInTurn(HlslTreeNode first,
        List<List<(HlslTreeNode First, HlslTreeNode Leaf)>> leaves, List<int> varying)
    {
        // A structured buffer's element is an array's too, where its address reads
        // what changes per iteration: `bones[blendindices[i]]`, not lanes of one
        // element in turn.
        HashSet<HlslTreeNode> varyingLeaves = HlslTreeNode.NewNodeSet();
        varyingLeaves.UnionWith(varying.Select(p => leaves[0][p].Leaf));
        bool readsAnArray = IterationNodes(first, leaves[0]).Any(node => node is RelativeAddressNode
            || node is LoadStructuredNode load && Reachable([load.Address]).Any(varyingLeaves.Contains));
        int[] elements = ResourceElements(leaves, varying);
        foreach (int p in varying)
        {
            // Literals stepping with a resource array's element, or a table's.
            if (leaves[0][p].Leaf is ConstantNode { IntegerValue: null })
            {
                if (elements == null && _tabledLiterals)
                {
                    if (TabledLiterals(first, leaves, varying) == null)
                    {
                        return false;
                    }
                    readsAnArray = true;
                    continue;
                }
                if (elements == null
                    || LiteralStep([.. leaves.Select(l => ((ConstantNode)l[p].Leaf).Value)], elements) == null)
                {
                    return false;
                }
                continue;
            }
            // A resource array's elements in turn; the loop starts at the first, so
            // nothing else may count from 0.
            if (ResourceArrayElement(leaves[0][p].Leaf) is var (array, _))
            {
                if (!leaves.Select((l, k) => ResourceArrayElement(l[p].Leaf) is var (other, element)
                        && other == array && element == elements[0] + k).All(inTurn => inTurn)
                    || elements[0] != 0 && varying.Any(q => leaves[0][q].Leaf is RegisterInputNode
                        && ResourceArrayElement(leaves[0][q].Leaf) == null
                        || leaves[0][q].Leaf is ConstantNode { IntegerValue: not null }))
                {
                    return false;
                }
                readsAnArray = true;
                continue;
            }
            // Samples of a multisampled texel in turn, from the first; a tile's
            // elements, or its row's vectors a byte offset apart, likewise.
            if (leaves[0][p].Leaf is ConstantNode)
            {
                int step = IsSharedIndex(leaves[0][p].Leaf) ? SharedIndexStep(leaves, p) : 1;
                if (step <= 0
                    || !leaves.Select((l, k) => ((ConstantNode)l[p].Leaf).IntegerValue == k * step).All(inTurn => inTurn))
                {
                    return false;
                }
                readsAnArray = true;
                continue;
            }
            RegisterComponentKey[] keys = [.. leaves.Select(l => ((RegisterInputNode)l[p].Leaf).RegisterComponentKey)];
            if (IsArrayElementPerIteration(keys))
            {
                readsAnArray = true;
            }
            else if (IsPackedComponentPerIteration(keys))
            {
                readsAnArray = true;
            }
            else if (!IsComponentPerIteration(keys)
                && !IsColorIndexPerIteration(keys, [.. leaves.Select(l => l[p].Leaf)]))
            {
                return false;
            }
        }
        return readsAnArray;
    }

    // Samples summed swizzled, as fxc does for an average it returns swizzled: a
    // loop would add `Load(t0, i).zyxw`, where the sum written out reads plainly.
    // The sample lanes each lane reads alone, past what all lanes read (a
    // tonemap's max), are in the lanes' order; a lane over (`t0.wxyz` into yzw
    // beside a weight in x) is in order.
    private bool IsSwizzledSampleSum(List<UnrolledSum> lanes)
    {
        if (lanes.Count < 2 || !lanes.Any(lane => lane.Grid == null
            && lane.Varying.Any(p => lane.Leaves[0][p].Leaf is ConstantNode { IntegerValue: not null })))
        {
            return false;
        }
        List<(int Lane, HashSet<(object, int)> Reads)> reads = [.. lanes.Select(lane => (lane.Top.SourceComponent,
            IterationNodes(lane.Iterations[0], lane.Leaves[0]).OfType<ResourceLoadNode>()
                .Where(load => load.HasSampleIndex)
                .Select(load => ((object)load.Resource.RegisterComponentKey.RegisterKey, load.ComponentIndex))
                .ToHashSet()))];
        HashSet<(object, int)> shared = [.. reads[0].Reads.Where(read => reads.All(r => r.Reads.Contains(read)))];
        int[] own = [.. reads.OrderBy(r => r.Lane)
            .Select(r => r.Reads.Except(shared).ToList())
            .Where(rest => rest.Count == 1)
            .Select(rest => rest[0].Item2)];
        return own.Zip(own.Skip(1)).Any(pair => pair.Second <= pair.First);
    }

    // The step of a groupshared index's literals from one iteration to the next.
    private static int SharedIndexStep(List<List<(HlslTreeNode First, HlslTreeNode Leaf)>> leaves, int p)
    {
        return leaves.Count > 1 && leaves[1][p].Leaf is ConstantNode { IntegerValue: int step } ? step : 0;
    }

    // A literal read only as a groupshared element's index or byte offset: a tile's
    // row or column read in turn, `ta[gt.y][k] * tb[k][gt.x]`.
    private static bool IsSharedIndex(HlslTreeNode node)
    {
        return node is ConstantNode { IntegerValue: >= 0 } && node.Outputs.Count != 0
            && node.Outputs.All(reader => reader is LoadStructuredNode
                {
                    IsRaw: false,
                    Value: RegisterInputNode { RegisterComponentKey.RegisterKey: D3D10RegisterKey { OperandType: OperandType.ThreadGroupSharedMemory } },
                } load
                && (ReferenceEquals(load.Address, node) ^ ReferenceEquals(load.ByteOffset, node))
                && !ReferenceEquals(load.Value, node));
    }

    // A literal read as a multisample load's sample index, and only so.
    private static bool IsSampleIndex(HlslTreeNode node)
    {
        return node.Outputs.Count != 0 && node.Outputs.All(reader => reader is ResourceLoadNode { HasSampleIndex: true } load
            && ReferenceEquals(load.SampleIndex, node)
            && !load.Inputs.Where((_, i) => i != load.Inputs.IndexOf(node)).Any(input => ReferenceEquals(input, node)));
    }

    // Worth a name before the loop: a call, or arithmetic beyond a sign on a read.
    private static bool IsLoopInvariantWork(HlslTreeNode leaf)
    {
        return CostsAnInstruction(leaf)
            || leaf is Operation && IsNameable(leaf)
                && !(leaf is NegateOperation or AbsoluteOperation or MoveOperation
                    && leaf.Inputs[0] is RegisterInputNode or ConstantNode);
    }

    // `bones[blendindices[i]]`: D3DCOLORtoUBYTE4 reads a color's bgra, so the
    // indices in turn are the input's z, y, x, w, each only scaled to an address.
    private static bool IsColorIndexPerIteration(RegisterComponentKey[] keys, List<HlslTreeNode> reads)
    {
        RegisterComponentKey[] lanes = [.. keys.Select(key => new RegisterComponentKey(key.RegisterKey,
            key.ComponentIndex switch { 0 => 2, 2 => 0, int c => c }))];
        return lanes[0].ComponentIndex == 0 && IsComponentPerIteration(lanes)
            && reads.All(read => read.Outputs.Count != 0 && read.Outputs.All(NodeCompiler.IsColorIndex));
    }

    /// <summary>
    /// A loop up to a uniform (`for (int i = 0; i &lt; lightCount; i++)`) over a
    /// constant array, which a pixel shader cannot index: fxc unrolls it to the
    /// array's length and keeps each iteration's sum only while the counter is
    /// under the bound, `skip ? previous : term + previous`. The skips are break
    /// flags it carries in float lanes; rather than read them, each is evaluated
    /// for whole bounds and must skip iteration k exactly when k &gt;= bound.
    /// </summary>
    private UnrolledSum TryGuardedSum(HlslTreeNode top)
    {
        var chain = new List<HlslTreeNode>();
        var terms = new List<HlslTreeNode>();
        var skips = new List<(HlslTreeNode Condition, bool WhenGreaterEqual)>();
        HlslTreeNode node = top;
        while (node is CompareOperation select
            && (ReferenceEquals(node, top) || node.Outputs.All(chain.Contains)))
        {
            HlslTreeNode previous;
            HlslTreeNode taken;
            bool whenGreaterEqual;
            if (select.LessValue is AddOperation lessAdd && TermBeside(lessAdd, select.GreaterEqualValue) is not null)
            {
                (previous, taken, whenGreaterEqual) = (select.GreaterEqualValue, lessAdd, true);
            }
            else if (select.GreaterEqualValue is AddOperation geAdd && TermBeside(geAdd, select.LessValue) is not null)
            {
                (previous, taken, whenGreaterEqual) = (select.LessValue, geAdd, false);
            }
            else
            {
                break;
            }
            // The sum so far is read by the select and the add only.
            HlslTreeNode added = TermBeside((AddOperation)taken, previous);
            HlslTreeNode sumSoFar = taken.Inputs.First(input => !ReferenceEquals(input, added));
            chain.Add(select);
            chain.Add(taken);
            terms.Add(added);
            skips.Add((select.Value, whenGreaterEqual));
            if (!ReferenceEquals(sumSoFar, previous))
            {
                // The first: the value it starts from, read twice as equal constants.
                node = previous;
                break;
            }
            node = previous;
        }
        // The first iteration of a sum starting from 0 is no add, only the term
        // or the 0: `cmp r0, -c8.x, 0, r0`, `bound <= 0 ? 0 : term`.
        if (terms.Count != 0 && node is CompareOperation first && node.Outputs.All(chain.Contains))
        {
            (HlslTreeNode start, HlslTreeNode term, bool whenGreaterEqual) =
                ConstantMatcher.IsZero(first.GreaterEqualValue) ? (first.GreaterEqualValue, first.LessValue, true)
                : ConstantMatcher.IsZero(first.LessValue) ? (first.LessValue, first.GreaterEqualValue, false)
                : (null, null, false);
            if (term != null && term is not ConstantNode && MatchIteration(terms[^1], term, []))
            {
                chain.Add(first);
                terms.Add(term);
                skips.Add((first.Value, whenGreaterEqual));
                node = start;
            }
        }
        if (terms.Count < RerollMinimumCount)
        {
            return null;
        }
        // Bottom up: iteration 0 first.
        terms.Reverse();
        skips.Reverse();
        if (!terms.Skip(1).All(term => MatchIteration(terms[0], term, []))
            || PairLeaves(terms) is not var (leaves, varying)
            || !ReadsAnArrayInTurn(terms[0], leaves, varying))
        {
            return null;
        }
        // The skips read one uniform, the bound, and constants.
        var bounds = new List<RegisterInputNode>();
        foreach (HlslTreeNode leaf in skips.SelectMany(skip => Reachable([skip.Condition])).Where(n => n.Inputs.Count == 0))
        {
            if (leaf is RegisterInputNode { RegisterComponentKey.RegisterKey: D3D9RegisterKey { Type: RegisterType.Const } } read)
            {
                if (!bounds.Any(bound => bound.RegisterComponentKey.Equals(read.RegisterComponentKey)))
                {
                    bounds.Add(read);
                }
            }
            else if (leaf is not ConstantNode)
            {
                return null;
            }
        }
        if (bounds.Count != 1)
        {
            return null;
        }
        RegisterComponentKey boundKey = bounds[0].RegisterComponentKey;
        for (int bound = -1; bound <= terms.Count + 1; bound++)
        {
            var values = new Dictionary<HlslTreeNode, float?>(ReferenceEqualityComparer.Instance);
            for (int k = 0; k < terms.Count; k++)
            {
                if (Evaluate(skips[k].Condition, boundKey, bound, values) is not float condition
                    || (skips[k].WhenGreaterEqual ? condition >= 0 : condition < 0) != (k >= bound))
                {
                    return null;
                }
            }
        }
        if (!CoversItsArrays(terms.Count, leaves, varying))
        {
            return null;
        }
        return new UnrolledSum(top, chain, terms, leaves, varying, [node]) { Bound = bounds[0] };
    }

    // The other addend of an add reading the previous sum (or a constant equal to it).
    private static HlslTreeNode TermBeside(AddOperation add, HlslTreeNode previous)
    {
        for (int i = 0; i < 2; i++)
        {
            if (SameValue(add.Inputs[i], previous))
            {
                return add.Inputs[1 - i];
            }
        }
        return null;
    }

    // A skip condition's value with the bound uniform set, or null where it reads
    // anything this does not compute.
    /// <summary>
    /// TryGuardedSum's loop where there is no select: vs_2_0 unrolls `for (int i
    /// = 0; i &lt; count; i++) c += term` to the array's length, each term times a
    /// flag that is 1 while the counter it carries in float lanes, `slt` by `slt`,
    /// is under the bound, and 0 after. Each flag is evaluated for whole bounds,
    /// and must be 1 for iteration k exactly when k &lt; bound.
    /// </summary>
    private UnrolledSum TryFlaggedSum(HlslTreeNode top)
    {
        var chain = new List<HlslTreeNode>();
        var products = new List<HlslTreeNode>();
        var stack = new Stack<HlslTreeNode>();
        stack.Push(top);
        while (stack.Count != 0)
        {
            HlslTreeNode node = stack.Pop();
            // Read once, or by copies of the top: a scalar sum broadcast, `mad o1,
            // r0.w, r0.y, r0.x`, adds its last term in each lane.
            if (node is AddOperation && (ReferenceEquals(node, top) || node.Outputs.Count == 1
                || IsReadByCopies(node) && node.Outputs.Contains(top)))
            {
                chain.Add(node);
                stack.Push(node.Inputs[1]);
                stack.Push(node.Inputs[0]);
            }
            else
            {
                products.Add(node);
            }
        }
        if (products.Count < RerollMinimumCount)
        {
            return null;
        }
        // Each a product of the flag, which reads only the bound and constants, and the term.
        var bounds = new List<RegisterComponentKey>();
        bool IsFlag(HlslTreeNode factor)
        {
            var leaves = Reachable([factor]).Where(n => n.Inputs.Count == 0).ToList();
            if (!leaves.All(leaf => leaf is ConstantNode
                || leaf is RegisterInputNode { RegisterComponentKey.RegisterKey: D3D9RegisterKey { Type: RegisterType.Const } }))
            {
                return false;
            }
            foreach (RegisterInputNode read in leaves.OfType<RegisterInputNode>())
            {
                if (!bounds.Contains(read.RegisterComponentKey))
                {
                    bounds.Add(read.RegisterComponentKey);
                }
            }
            return leaves.OfType<RegisterInputNode>().Any();
        }
        var terms = new List<HlslTreeNode>();
        var flags = new List<HlslTreeNode>();
        foreach (HlslTreeNode product in products)
        {
            if (product is not MultiplyOperation multiply)
            {
                return null;
            }
            int flag = IsFlag(multiply.Factor1) ? 0 : IsFlag(multiply.Factor2) ? 1 : -1;
            if (flag < 0 || bounds.Count != 1)
            {
                return null;
            }
            flags.Add(multiply.Inputs[flag]);
            terms.Add(multiply.Inputs[1 - flag]);
            chain.Add(multiply);
        }
        // In counter order: the flag that holds for the fewest bounds last.
        int Holds(HlslTreeNode flag)
        {
            int count = 0;
            for (int bound = 0; bound <= terms.Count; bound++)
            {
                if (Evaluate(flag, bounds[0], bound, new(ReferenceEqualityComparer.Instance)) is not float value)
                {
                    return -1;
                }
                count += value != 0 ? 1 : 0;
            }
            return count;
        }
        int[] holds = [.. flags.Select(Holds)];
        if (holds.Any(h => h < 0))
        {
            return null;
        }
        int[] order = [.. Enumerable.Range(0, terms.Count).OrderByDescending(k => holds[k])];
        terms = [.. order.Select(k => terms[k])];
        flags = [.. order.Select(k => flags[k])];
        for (int bound = -1; bound <= terms.Count + 1; bound++)
        {
            var values = new Dictionary<HlslTreeNode, float?>(ReferenceEqualityComparer.Instance);
            for (int k = 0; k < terms.Count; k++)
            {
                if (Evaluate(flags[k], bounds[0], bound, values) is not float flag
                    || flag != (k < bound ? 1 : 0))
                {
                    return null;
                }
            }
        }
        if (!terms.Skip(1).All(term => MatchIteration(terms[0], term, []))
            || PairLeaves(terms) is not var (leaves, varying)
            || !ReadsAnArrayInTurn(terms[0], leaves, varying))
        {
            return null;
        }
        if (!CoversItsArrays(terms.Count, leaves, varying))
        {
            return null;
        }
        RegisterInputNode boundRead = Reachable(flags).OfType<RegisterInputNode>()
            .First(read => read.RegisterComponentKey.Equals(bounds[0]));
        return new UnrolledSum(top, chain, terms, leaves, varying, []) { Bound = boundRead };
    }

    /// <summary>
    /// TryFlaggedSum's loop as vs_3_0 flattens it: each iteration is taken in by
    /// whichever of three it chose, `flag * term + sum`, `lerp(sum, term + sum,
    /// flag)` or `test ? term + sum : sum`, the first only times its flag. The
    /// flags (or tests) are evaluated for whole bounds as there.
    /// </summary>
    private UnrolledSum TryBlendedSum(HlslTreeNode top)
    {
        var chain = new List<HlslTreeNode>();
        var terms = new List<HlslTreeNode>();
        // Each iteration's flag, a value of 1 or 0, or the test that takes it.
        var flags = new List<HlslTreeNode>();
        var bounds = new List<RegisterComponentKey>();
        bool IsFlag(HlslTreeNode factor)
        {
            var leaves = Reachable([factor]).Where(n => n.Inputs.Count == 0).ToList();
            if (!leaves.All(leaf => leaf is ConstantNode
                || leaf is RegisterInputNode { RegisterComponentKey.RegisterKey: D3D9RegisterKey { Type: RegisterType.Const } }))
            {
                return false;
            }
            foreach (RegisterInputNode read in leaves.OfType<RegisterInputNode>())
            {
                if (!bounds.Contains(read.RegisterComponentKey))
                {
                    bounds.Add(read.RegisterComponentKey);
                }
            }
            return leaves.OfType<RegisterInputNode>().Any();
        }
        (HlslTreeNode Flag, HlslTreeNode Term)? Flagged(HlslTreeNode node) =>
            node is MultiplyOperation product
                ? IsFlag(product.Factor1) ? (product.Factor1, product.Factor2)
                : IsFlag(product.Factor2) ? (product.Factor2, product.Factor1)
                : null
                : null;
        HlslTreeNode node = top;
        bool blended = false;
        while (true)
        {
            // Below the top, read by the chain alone, or by copies of the top: a
            // scalar sum broadcast, `o.color = c`, adds its last term in each lane.
            if (!ReferenceEquals(node, top) && !node.Outputs.All(chain.Contains)
                && !(IsReadByCopies(node) && node.Outputs.Contains(top)))
            {
                return null;
            }
            if (node is AddOperation add)
            {
                int side = Flagged(add.Inputs[0]) != null ? 0 : Flagged(add.Inputs[1]) != null ? 1 : -1;
                if (side < 0 || add.Inputs[side].Outputs.Count != 1)
                {
                    return null;
                }
                (HlslTreeNode flag, HlslTreeNode term) = Flagged(add.Inputs[side]).Value;
                chain.Add(add);
                chain.Add(add.Inputs[side]);
                flags.Add(flag);
                terms.Add(term);
                node = add.Inputs[1 - side];
                continue;
            }
            HlslTreeNode test, taken, previous;
            if (node is LinearInterpolateOperation lerp)
            {
                (test, taken, previous) = (lerp.Inputs[0], lerp.Inputs[1], lerp.Inputs[2]);
                if (!IsFlag(test))
                {
                    return null;
                }
            }
            else if (node is MoveConditionalOperation { Condition: ComparisonNode condition } select)
            {
                (test, taken, previous) = (condition, select.Source1, select.Source2);
                if (!IsFlag(condition))
                {
                    return null;
                }
            }
            else
            {
                break;
            }
            if (taken is not AddOperation takenAdd || takenAdd.Outputs.Count != 1)
            {
                return null;
            }
            HlslTreeNode added = TermBeside(takenAdd, previous);
            // The sum so far a product fxc took again in a mad, `mad r1, flag, t0,
            // t1` beside `mul r0, t0, flag`: the copy is the chain's too.
            if (added == null)
            {
                int copy = Array.FindIndex([.. takenAdd.Inputs], input => input.Outputs.Count == 1
                    && IsSameProduct(input, previous));
                if (copy < 0)
                {
                    return null;
                }
                chain.Add(takenAdd.Inputs[copy]);
                added = takenAdd.Inputs[1 - copy];
            }
            chain.Add(node);
            chain.Add(takenAdd);
            flags.Add(test);
            terms.Add(added);
            blended = true;
            node = previous;
        }
        // The first iteration: its term times its flag.
        if (!blended || (ReferenceEquals(node, top) ? null : Flagged(node)) is not var (firstFlag, firstTerm)
            || !node.Outputs.All(chain.Contains))
        {
            return null;
        }
        chain.Add(node);
        flags.Add(firstFlag);
        terms.Add(firstTerm);
        if (terms.Count < RerollMinimumCount || bounds.Count != 1)
        {
            return null;
        }
        terms.Reverse();
        flags.Reverse();
        for (int bound = -1; bound <= terms.Count + 1; bound++)
        {
            var values = new Dictionary<HlslTreeNode, float?>(ReferenceEqualityComparer.Instance);
            for (int k = 0; k < terms.Count; k++)
            {
                bool? holds = flags[k] is ComparisonNode test
                    ? EvaluateTest(test, bounds[0], bound, values)
                    : Evaluate(flags[k], bounds[0], bound, values) is float flag && (flag == 0 || flag == 1) ? flag == 1 : null;
                if (holds != (k < bound))
                {
                    return null;
                }
            }
        }
        if (!terms.Skip(1).All(term => MatchIteration(terms[0], term, []))
            || PairLeaves(terms) is not var (leaves, varying)
            || !ReadsAnArrayInTurn(terms[0], leaves, varying))
        {
            return null;
        }
        if (!CoversItsArrays(terms.Count, leaves, varying))
        {
            return null;
        }
        RegisterInputNode boundRead = Reachable(flags).OfType<RegisterInputNode>()
            .First(read => read.RegisterComponentKey.Equals(bounds[0]));
        return new UnrolledSum(top, chain, terms, leaves, varying, []) { Bound = boundRead };
    }

    /// <summary>
    /// Whether a loop up to a uniform, rerolled from these iterations, reads the
    /// arrays it steps through from their first element to their last. fxc unrolls
    /// such a loop to the array's length; where fewer iterations were found (the
    /// last one fused elsewhere), `i &lt; count` would run on past them and the
    /// rest would be added again after the loop.
    /// </summary>
    private bool CoversItsArrays(int count, List<List<(HlslTreeNode First, HlslTreeNode Leaf)>> leaves, List<int> varying)
    {
        bool any = false;
        foreach (int p in varying)
        {
            if (leaves[0][p].Leaf is RegisterInputNode read
                && ConstantArrayElement(read.RegisterComponentKey) is var (declaration, element, _))
            {
                if (element != 0 || declaration.TypeInfo.NumElements != count)
                {
                    return false;
                }
                any = true;
            }
        }
        return any;
    }

    private static bool IsSameProduct(HlslTreeNode a, HlslTreeNode b)
    {
        return a is MultiplyOperation x && b is MultiplyOperation y
            && (ReferenceEquals(x.Factor1, y.Factor1) && ReferenceEquals(x.Factor2, y.Factor2)
                || ReferenceEquals(x.Factor1, y.Factor2) && ReferenceEquals(x.Factor2, y.Factor1));
    }

    private static float? Evaluate(HlslTreeNode node, RegisterComponentKey bound, float value,
        Dictionary<HlslTreeNode, float?> values)
    {
        if (values.TryGetValue(node, out float? known))
        {
            return known;
        }
        float? Input(int i) => Evaluate(node.Inputs[i], bound, value, values);
        float? result = node switch
        {
            ConstantNode constant => constant.IntegerValue is null ? constant.Value : null,
            RegisterInputNode read when read.RegisterComponentKey.Equals(bound) => value,
            MoveOperation => Input(0),
            NegateOperation => -Input(0),
            AbsoluteOperation => Input(0) is float a ? Math.Abs(a) : null,
            AddOperation => Input(0) + Input(1),
            SubtractOperation => Input(0) - Input(1),
            MultiplyOperation => Input(0) * Input(1),
            MinimumOperation => Input(0) is float a && Input(1) is float b ? Math.Min(a, b) : null,
            MaximumOperation => Input(0) is float a && Input(1) is float b ? Math.Max(a, b) : null,
            CompareOperation => Input(0) is float c ? (c >= 0 ? Input(1) : Input(2)) : null,
            SignLessOperation => Input(0) is float a && Input(1) is float b ? (a < b ? 1 : 0) : null,
            SignGreaterOrEqualOperation => Input(0) is float a && Input(1) is float b ? (a >= b ? 1 : 0) : null,
            LinearInterpolateOperation => Input(0) is float s && Input(1) is float to && Input(2) is float from
                ? from + s * (to - from) : null,
            MoveConditionalOperation { Condition: ComparisonNode test }
                => EvaluateTest(test, bound, value, values) is bool taken ? (taken ? Input(1) : Input(2)) : null,
            _ => null,
        };
        values[node] = result;
        return result;
    }

    // A float test's outcome with the bound uniform set, or null.
    private static bool? EvaluateTest(ComparisonNode test, RegisterComponentKey bound, float value,
        Dictionary<HlslTreeNode, float?> values)
    {
        if (test.IsInteger)
        {
            return null;
        }
        return Evaluate(test.Left, bound, value, values) is float l && Evaluate(test.Right, bound, value, values) is float r
            ? test.Comparison switch
            {
                IfComparison.LT => l < r,
                IfComparison.GE => l >= r,
                IfComparison.GT => l > r,
                IfComparison.LE => l <= r,
                IfComparison.EQ => l == r,
                IfComparison.NE => l != r,
                _ => null,
            }
            : null;
    }

    // Where a register read sits in counter order: by register, then component.
    // A color index counts in its bgra order: `blendindices.x` is the input's z.
    private static int Position(HlslTreeNode leaf)
    {
        if (leaf is ConstantNode constant)
        {
            return constant.IntegerValue ?? 0;
        }
        RegisterComponentKey key = ((RegisterInputNode)leaf).RegisterComponentKey;
        int component = leaf.Outputs.Count != 0 && leaf.Outputs.All(NodeCompiler.IsColorIndex)
            ? key.ComponentIndex switch { 0 => 2, 2 => 0, int c => c }
            : key.ComponentIndex;
        // A constant buffer's register is its offset, the number its slot.
        int register = key.RegisterKey is D3D10RegisterKey { ConstantBufferOffset: int offset }
            ? key.RegisterKey.Number * 65536 + offset
            : key.RegisterKey.Number;
        return register * 4 + component;
    }

    // `a[i].x`: one constant array's elements in turn, the same component of each,
    // a struct's or a matrix's registers apart.
    private bool IsArrayElementPerIteration(RegisterComponentKey[] keys)
    {
        if (BufferArrayElement(keys[0]) is var (array, firstElement, member))
        {
            return keys.Select(BufferArrayElement).Select((element, k) => element is var (name, index, offset)
                    && name == array && index == firstElement + k && offset == member)
                .All(inTurn => inTurn)
                && keys.All(key => key.ComponentIndex == keys[0].ComponentIndex);
        }
        if (ConstantArrayElement(keys[0]) is not var (declaration, _, firstRegister)
            || declaration.TypeInfo.NumElements < keys.Length)
        {
            return false;
        }
        int stride = Math.Max(declaration.RegistersPerElement, 1);
        for (int k = 0; k < keys.Length; k++)
        {
            if (ConstantArrayElement(keys[k]) is not var (other, _, register)
                || register != firstRegister + k * stride
                || keys[k].ComponentIndex != keys[0].ComponentIndex
                || !ReferenceEquals(other, declaration))
            {
                return false;
            }
        }
        return true;
    }

    // A ConstantBuffer<T> array's element a register is in, and its offset in the
    // element: each element is a buffer of its own, `CB0[k][0]` for lights[k].
    private (string Array, int Element, int Offset)? BufferArrayElement(RegisterComponentKey key)
    {
        return key.RegisterKey is D3D10RegisterKey { OperandType: OperandType.ConstantBuffer, ConstantBufferOffset: int offset }
            && _registers.FindConstantOfComponent(key) is D3D10ConstantDeclaration { ArrayName: string array } element
            ? (array, element.ArrayElement, offset)
            : null;
    }

    // The constant array a register is in, its element and register: an SM3
    // constant register, or a register of a constant buffer.
    private (ConstantDeclaration Declaration, int Element, int Register)? ConstantArrayElement(RegisterComponentKey key)
    {
        if (key.RegisterKey is D3D9RegisterKey { Type: RegisterType.Const } d3d9
            && _registers.FindConstant(d3d9) is D3D9ConstantDeclaration d3d9Declaration)
        {
            return (d3d9Declaration,
                (d3d9.Number - d3d9Declaration.RegisterIndex) / Math.Max(d3d9Declaration.RegistersPerElement, 1),
                d3d9.Number);
        }
        if (key.RegisterKey is D3D10RegisterKey { OperandType: OperandType.ConstantBuffer, ConstantBufferOffset: int offset } d3d10
            && _registers.FindConstantOfComponent(key) is ConstantDeclaration d3d10Declaration
            && d3d10Declaration.TypeInfo.NumElements > 1)
        {
            return (d3d10Declaration,
                _registers.GetConstantBufferElementOffset(d3d10, d3d10Declaration) / Math.Max(d3d10Declaration.RegistersPerElement, 1),
                offset);
        }
        return null;
    }

    private static bool IsConstantRegister(RegisterComponentKey key)
    {
        return key.RegisterKey is D3D9RegisterKey { Type: RegisterType.Const }
            or D3D10RegisterKey { OperandType: OperandType.ConstantBuffer };
    }

    // `w[i]`: one register's components in turn.
    /// <summary>
    /// A float4 array read a component at a time from its start, on into its
    /// next elements: weights packed four to a register, `weights[i / 4][i % 4]`.
    /// </summary>
    private bool IsPackedComponentPerIteration(RegisterComponentKey[] keys)
    {
        if (keys.Length <= 4
            || ConstantArrayElement(keys[0]) is not var (declaration, _, _)
            || declaration.TypeInfo is not { Rows: 1, Columns: 4 }
            || declaration.RegistersPerElement != 1
            || declaration.TypeInfo.NumElements * 4 < keys.Length)
        {
            return false;
        }
        for (int k = 0; k < keys.Length; k++)
        {
            if (ConstantArrayElement(keys[k]) is not var (other, element, _)
                || !ReferenceEquals(other, declaration)
                || element != k / 4
                || keys[k].ComponentIndex != k % 4)
            {
                return false;
            }
        }
        return true;
    }

    // `weights[i / 4][i % 4]`: the element's lanes, one index, picked from.
    private static VectorComponentNode PackedComponent(RegisterKey array, LoopCounterNode counter)
    {
        var element = new DivisionOperation(counter, new ConstantNode(4)) { IsSigned = true };
        return new VectorComponentNode(new GroupNode([.. Enumerable.Range(0, 4).Select(c =>
                new RelativeAddressNode(new RegisterComponentKey(array, c), element) { IndexCountsElements = true })]),
            new ModuloOperation(counter, new ConstantNode(4)) { IsSigned = true });
    }

    private bool IsOneFloat4Array(RegisterComponentKey a, RegisterComponentKey b)
    {
        return ConstantArrayElement(a) is var (declaration, _, _)
            && declaration.TypeInfo is { Rows: 1, Columns: 4, NumElements: > 1 }
            && ConstantArrayElement(b) is var (other, _, _)
            && ReferenceEquals(declaration, other);
    }

    private static bool IsComponentPerIteration(RegisterComponentKey[] keys)
    {
        for (int k = 0; k < keys.Length; k++)
        {
            if (!keys[k].RegisterKey.Equals(keys[0].RegisterKey)
                || keys[k].ComponentIndex != keys[0].ComponentIndex + k
                || keys[k].ComponentIndex > 3)
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// Each iteration's leaves paired with the first's, and the positions where they
    /// differ, all register reads; null where an iteration is otherwise unlike.
    /// The first pairs with itself in the second's walk, so a value all iterations
    /// share is one leaf for each.
    /// </summary>
    private (List<List<(HlslTreeNode First, HlslTreeNode Leaf)>> Leaves, List<int> Varying)? PairLeaves(
        List<HlslTreeNode> members, bool signed = false)
    {
        var leaves = new List<List<(HlslTreeNode First, HlslTreeNode Leaf)>>();
        for (int k = 1; k < members.Count; k++)
        {
            var pairs = new List<(HlslTreeNode, HlslTreeNode)>();
            if (!MatchIteration(members[0], members[k], pairs, signed ? new Negations() : null)
                || leaves.Count != 0 && pairs.Count != leaves[0].Count)
            {
                return null;
            }
            leaves.Add(pairs);
        }
        leaves.Insert(0, [.. leaves[0].Select(pair => (pair.First, pair.First))]);
        var varying = new List<int>();
        for (int p = 0; p < leaves[0].Count; p++)
        {
            HlslTreeNode first = leaves[0][p].Leaf;
            if (leaves.All(l => ReferenceEquals(l[p].Leaf, first)
                || l[p].Leaf is ConstantNode constant && first is ConstantNode firstConstant
                    && constant.IntegerValue == firstConstant.IntegerValue && constant.Value.Equals(firstConstant.Value)))
            {
                continue;
            }
            // A multisample load's sample index, a literal per iteration.
            if (!leaves.All(l => l[p].Leaf is RegisterInputNode)
                && !leaves.All(l => l[p].Leaf is ConstantNode { IntegerValue: not null } && IsSampleIndex(l[p].Leaf))
                && !leaves.All(l => IsSharedIndex(l[p].Leaf))
                && !leaves.All(l => IsSteppedLiteral(l[p].Leaf)))
            {
                return null;
            }
            varying.Add(p);
        }
        return varying.Count == 0 ? null : (leaves, varying);
    }

    /// <summary>
    /// Whether two terms are one iteration apart: the same operations over the
    /// same values, but for the registers they read. Leaves are paired in
    /// the first's order; a commutative operation may have its operands swapped
    /// (fxc picks an order per instruction).
    /// </summary>
    private bool MatchIteration(HlslTreeNode a, HlslTreeNode b, List<(HlslTreeNode, HlslTreeNode)> leaves,
        Negations negations = null)
    {
        if (ReferenceEquals(a, b))
        {
            leaves.Add((a, b));
            return true;
        }
        // A signed sum's iterations may differ by a negation fxc folded into one
        // of them (`cos(p) * -w` beside `- cos(p) * w`), counted to sign it.
        if (negations != null && (a is NegateOperation) != (b is NegateOperation))
        {
            int count = negations.Count++;
            if (MatchIteration(a is NegateOperation negatedA ? negatedA.Value : a,
                b is NegateOperation negatedB ? negatedB.Value : b, leaves, negations))
            {
                return true;
            }
            negations.Count = count;
            return false;
        }
        if (a is RegisterInputNode ra && b is RegisterInputNode rb)
        {
            // Elements of a constant array, or components of one register, or
            // both of a float4 array packed a component to an iteration.
            if (!(ra.RegisterComponentKey.ComponentIndex == rb.RegisterComponentKey.ComponentIndex
                    && IsConstantRegister(ra.RegisterComponentKey)
                    && IsConstantRegister(rb.RegisterComponentKey))
                && !ra.RegisterComponentKey.RegisterKey.Equals(rb.RegisterComponentKey.RegisterKey)
                && !IsOneFloat4Array(ra.RegisterComponentKey, rb.RegisterComponentKey)
                && !(ResourceArrayElement(ra) is var (arrayA, _) && ResourceArrayElement(rb) is var (arrayB, _)
                    && arrayA == arrayB))
            {
                return false;
            }
            leaves.Add((a, b));
            return true;
        }
        if (a is ConstantNode { IntegerValue: not null } sa && b is ConstantNode { IntegerValue: not null }
            && (IsSampleIndex(sa) && IsSampleIndex(b) || IsSharedIndex(sa) && IsSharedIndex(b)))
        {
            leaves.Add((a, b));
            return true;
        }
        if (IsSteppedLiteral(a) && IsSteppedLiteral(b))
        {
            leaves.Add((a, b));
            return true;
        }
        if (a is ConstantNode ca && b is ConstantNode cb)
        {
            if (ca.Value != cb.Value && !(float.IsNaN(ca.Value) && float.IsNaN(cb.Value)) || ca.IntegerValue != cb.IntegerValue)
            {
                return false;
            }
            leaves.Add((a, b));
            return true;
        }
        if (a.Inputs.Count == 0 || a is TempVariableNode || b is TempVariableNode
            || a.GetType() != b.GetType() || a.Inputs.Count != b.Inputs.Count
            || !HasSameOwnState(a, b))
        {
            return false;
        }
        int mark = leaves.Count;
        int negationMark = negations?.Count ?? 0;
        bool inOrder = true;
        for (int i = 0; i < a.Inputs.Count && inOrder; i++)
        {
            inOrder = MatchIteration(a.Inputs[i], b.Inputs[i], leaves, negations);
        }
        if (inOrder)
        {
            return true;
        }
        leaves.RemoveRange(mark, leaves.Count - mark);
        if (negations != null)
        {
            negations.Count = negationMark;
        }
        if (a.Inputs.Count == 2 && a is AddOperation or MultiplyOperation or MinimumOperation or MaximumOperation
            && MatchIteration(a.Inputs[0], b.Inputs[1], leaves, negations)
            && MatchIteration(a.Inputs[1], b.Inputs[0], leaves, negations))
        {
            return true;
        }
        leaves.RemoveRange(mark, leaves.Count - mark);
        if (negations != null)
        {
            negations.Count = negationMark;
        }
        return false;
    }

    // Negations skipped matching two iterations.
    private sealed class Negations
    {
        public int Count { get; set; }
    }

    // Static, and the decompiler runs on several threads at once (the tests do):
    // a plain Dictionary filled lazily corrupts.
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<Type, System.Reflection.PropertyInfo[]> _ownState = new();

    // The node's own fields (a component, a comparison, a cast's type), not its inputs.
    private static bool HasSameOwnState(HlslTreeNode a, HlslTreeNode b, string ignoring = null)
    {
        Type type = a.GetType();
        if (!_ownState.TryGetValue(type, out System.Reflection.PropertyInfo[] properties))
        {
            properties = [.. type.GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)
                .Where(property => property.DeclaringType != typeof(HlslTreeNode)
                    && property.GetIndexParameters().Length == 0
                    && property.CanRead
                    && !typeof(HlslTreeNode).IsAssignableFrom(property.PropertyType)
                    && !typeof(System.Collections.IEnumerable).IsAssignableFrom(property.PropertyType)
                    || property.PropertyType == typeof(string)
                    || property.PropertyType == typeof(int[]))];
            _ownState[type] = properties;
        }
        foreach (System.Reflection.PropertyInfo property in properties)
        {
            // A groupshared element's offset from the instruction, when the byte
            // offset input is a literal: the literals are paired as leaves.
            if (a is LoadStructuredNode { ByteOffset: ConstantNode } && b is LoadStructuredNode { ByteOffset: ConstantNode }
                && property.Name is nameof(LoadStructuredNode.ElementByteOffset) or nameof(LoadStructuredNode.MemberByteOffset))
            {
                continue;
            }
            // A D3D10 sample's component is the lane it was written to; the texture
            // operand, an input, carries the channel.
            if (a is TextureLoadOutputNode { Texture: not null } && property.Name == nameof(TextureLoadOutputNode.ComponentIndex))
            {
                continue;
            }
            // A multiply's context is rebuilt per recovery: the same matrix by its fields.
            if (a is MatrixMultiplyOutputNode lane && property.Name == nameof(MatrixMultiplyOutputNode.Matrix))
            {
                if (!lane.HasSameMatrix((MatrixMultiplyOutputNode)b))
                {
                    return false;
                }
                continue;
            }
            if (property.Name == ignoring)
            {
                continue;
            }
            object x = property.GetValue(a);
            object y = property.GetValue(b);
            if (x is int[] xs && y is int[] ys ? !xs.SequenceEqual(ys) : !Equals(x, y))
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// One sample taken at offsets on a grid and summed, as a blur or PCF kernel
    /// fxc unrolled: `uv.xy + float2(-1, 0) * texel.xy` and the like, every
    /// coordinate lane its base moved by a multiple of one offset lane. The
    /// multiples run through a range on one axis, or through every point of a
    /// rectangle on two lanes, once each. Null otherwise.
    /// </summary>
    private UnrolledSum TryTapGrid(HlslTreeNode top, List<HlslTreeNode> chain, List<HlslTreeNode> terms)
    {
        if (!terms.Any(term => term is TextureLoadOutputNode
            || WeightedTaps(term)?.Any(entry => entry.Tap is TextureLoadOutputNode) == true))
        {
            return TryGroupSharedGrid(top, chain, terms, weighted: false) ?? TryGroupSharedGrid(top, chain, terms, weighted: true)
                ?? TryTapGrid(top, chain, terms, weighted: false, nested: true);
        }
        return TryTapGrid(top, chain, terms, weighted: false) ?? TryTapGrid(top, chain, terms, weighted: true)
            ?? TryTapGrid(top, chain, terms, weighted: false, nested: true)
            ?? TryOffsetGrid(top, chain, terms, weighted: false) ?? TryOffsetGrid(top, chain, terms, weighted: true);
    }

    /// <summary>
    /// One sample summed at immediate texel offsets on a grid, a PCF kernel's
    /// `SampleCmpLevelZero(cmp, uv, z, int2(x, y))` fxc unrolled: the coordinates
    /// are the same in every tap, and the offsets run through a range on one axis
    /// or through every point of a rectangle, as moved coordinates do for
    /// TryTapGrid. Weighted, each tap times its weight, `tap * w[i + 2]`, read as
    /// TryTapGrid's weights are. Null otherwise.
    /// </summary>
    private UnrolledSum TryOffsetGrid(HlslTreeNode top, List<HlslTreeNode> chain, List<HlslTreeNode> terms, bool weighted)
    {
        (HlslTreeNode Tap, HlslTreeNode Weight, bool WeightFirst)[] TapsOf(HlslTreeNode term) => weighted
            ? WeightedTaps(term) is { } found
                && found.All(entry => entry.Tap is TextureLoadOutputNode { SampleOffsets: not null }) ? found : null
            : term is TextureLoadOutputNode { SampleOffsets: not null } bare ? [(bare, null, false)] : null;
        if (terms.FirstOrDefault(term => TapsOf(term) != null) is not HlslTreeNode firstTerm)
        {
            return null;
        }
        var first = (TextureLoadOutputNode)TapsOf(firstTerm)[0].Tap;
        bool IsAlike(HlslTreeNode node) => node is TextureLoadOutputNode tap
            && tap.GetType() == first.GetType() && tap.Inputs.Count == first.Inputs.Count
            && HasSameOwnState(first, tap, ignoring: nameof(TextureLoadOutputNode.SampleOffsets))
            && tap.Inputs.Zip(first.Inputs).All(pair => NodeGrouper.AreNodesEquivalent(pair.First, pair.Second));
        List<HlslTreeNode> tapTerms = [.. terms.Where(term => TapsOf(term) is { } found
            && found.All(entry => IsAlike(entry.Tap)))];
        // Per tap, a pair term's two in turn.
        var entries = tapTerms.SelectMany(TapsOf).ToList();
        List<HlslTreeNode> taps = [.. entries.Select(entry => entry.Tap)];
        if (taps.Count < RerollMinimumCount)
        {
            return null;
        }
        int lanes = first.SampleOffsets.Length;
        var factors = new float[taps.Count, lanes];
        for (int t = 0; t < taps.Count; t++)
        {
            for (int l = 0; l < lanes; l++)
            {
                factors[t, l] = ((TextureLoadOutputNode)taps[t]).SampleOffsets[l];
            }
        }
        // A component no tap moves is zero in every tap: GridOf takes only those
        // as unmoved, so the counters alone are the offset.
        if (GridOf(factors, taps.Count, lanes) is not var (axes, laneFactors, starts, counts))
        {
            return null;
        }
        TapWeights weights = null;
        if (weighted)
        {
            HlslTreeNode[] reads = [.. entries.Select(entry => entry.Weight)];
            weights = WeightsOf(reads, factors, axes, laneFactors, starts, counts);
            if (weights == null && counts.Length == 1)
            {
                // Weights running against the offsets: the counter runs the other way.
                float[] flipped = [.. laneFactors.Select(factor => -factor)];
                int[] flippedStarts = [-(starts[0] + counts[0] - 1)];
                weights = WeightsOf(reads, factors, axes, flipped, flippedStarts, counts);
                if (weights != null)
                {
                    (laneFactors, starts) = (flipped, flippedStarts);
                }
            }
            if (weights == null)
            {
                return null;
            }
            weights = weights with { First = entries.Count(entry => entry.WeightFirst) * 2 > entries.Count };
        }
        TapLane[] tapLanes = [.. Enumerable.Range(0, lanes).Select(l => new TapLane(null, null, axes[l], laneFactors[l]))];
        HlslTreeNode startTerm = StartTerm(tapTerms, taps, factors, axes, laneFactors, starts);
        HashSet<HlslTreeNode> iterations = HlslTreeNode.NewNodeSet();
        iterations.UnionWith(tapTerms);
        // Every tap reads the same coordinates, compare value and resources, and
        // a weighted one its weights.
        List<HlslTreeNode> shared = [.. first.Inputs, .. weights?.Reads ?? []];
        List<List<(HlslTreeNode First, HlslTreeNode Leaf)>> leaves = [.. tapTerms.Select(term =>
            shared.Select(leaf => (leaf, leaf)).ToList())];
        return new UnrolledSum(top, chain, tapTerms, leaves, [],
            [.. terms.Where(t => !iterations.Contains(t))])
        {
            Grid = new TapGrid(first, tapLanes, starts, counts)
            {
                Weights = weights,
                StartTerm = startTerm,
                MovesOffsets = true,
            },
        };
    }

    // A weighted kernel's weights, `reads[t]` tap t's, as its counters read
    // them; null where they read none in turn.
    private TapWeights WeightsOf(HlslTreeNode[] reads, float[,] factors, int[] axes, float[] laneFactors,
        int[] starts, int[] counts)
    {
        int columnLane = Array.IndexOf(axes, 0);
        int rowLane = Array.IndexOf(axes, 1);
        if (columnLane < 0)
        {
            return null;
        }
        // Each tap's place in counter order, rows outer.
        int Counter(int t, int lane) => (int)MathF.Round(factors[t, lane] / laneFactors[lane]);
        int columns = counts[0];
        var byPlace = new HlslTreeNode[reads.Length];
        for (int t = 0; t < reads.Length; t++)
        {
            int column = Counter(t, columnLane) - starts[0];
            int row = rowLane < 0 ? 0 : Counter(t, rowLane) - starts[1];
            int place = row * columns + column;
            if (column < 0 || column >= columns || place < 0 || place >= reads.Length || byPlace[place] != null)
            {
                return null;
            }
            byPlace[place] = reads[t];
        }
        // Where counter 0 is in the order, when it is in it.
        int atZero = rowLane < 0 ? -starts[0] : -starts[1] * columns - starts[0];
        bool zeroInside = atZero >= 0 && atZero < byPlace.Length;
        if (byPlace.All(read => read is ConstantNode))
        {
            return LiteralWeightsOf(byPlace, atZero, starts, counts);
        }
        if (!byPlace.All(read => read is RegisterInputNode))
        {
            return null;
        }
        RegisterComponentKey[] keys = [.. byPlace.Select(read => ((RegisterInputNode)read).RegisterComponentKey)];
        if (counts.Length == 1)
        {
            if (IsArrayElementPerIteration(keys) && zeroInside)
            {
                return new TapWeights(byPlace, keys[atZero], WeightIndex.InTurn);
            }
            if (starts[0] == 0 && IsComponentPerIteration(keys))
            {
                return new TapWeights(byPlace, null, WeightIndex.InTurn);
            }
            // Symmetric about the center: from it on in turn, mirrored before it.
            if (starts[0] < 0 && zeroInside
                && keys[atZero..] is var fromCenter
                && Enumerable.Range(0, atZero).All(p => atZero - p < fromCenter.Length
                    && keys[p].Equals(fromCenter[atZero - p])))
            {
                if (IsArrayElementPerIteration(fromCenter))
                {
                    return new TapWeights(byPlace[atZero..], fromCenter[0], WeightIndex.ByDistance);
                }
                if (IsComponentPerIteration(fromCenter))
                {
                    return new TapWeights(byPlace[atZero..], null, WeightIndex.ByDistance);
                }
            }
            return null;
        }
        if (IsArrayElementPerIteration(keys) && zeroInside)
        {
            return new TapWeights(byPlace, keys[atZero], WeightIndex.RowMajor, columns);
        }
        // A row per element, from component x: `kernel[j][i]`.
        int rows = counts[1];
        RegisterComponentKey[] rowFirsts = [.. Enumerable.Range(0, rows).Select(r => keys[r * columns])];
        if (columns <= 4 && rowFirsts[0].ComponentIndex == 0
            && IsArrayElementPerIteration(rowFirsts)
            && Enumerable.Range(0, rows).All(r => IsComponentPerIteration(keys[(r * columns)..((r + 1) * columns)]))
            && -starts[1] is int rowAtZero && rowAtZero >= 0 && rowAtZero < rows)
        {
            return new TapWeights(byPlace, rowFirsts[rowAtZero], WeightIndex.RowComponents, columns, starts[0]);
        }
        return null;
    }

    // Literal weights in counter order: one alike for every tap, or a table read
    // by distance from the center where the kernel is symmetric, else in turn.
    private static TapWeights LiteralWeightsOf(HlslTreeNode[] byPlace, int atZero, int[] starts, int[] counts)
    {
        float[] values = [.. byPlace.Select(read => ((ConstantNode)read).Value)];
        if (values.Any(float.IsNaN))
        {
            return null;
        }
        if (values.All(value => value == values[0]))
        {
            return new TapWeights(byPlace, null, WeightIndex.Constant);
        }
        if (counts.Length == 2)
        {
            return new TapWeights(byPlace, null, WeightIndex.RowMajor, counts[0])
            {
                Table = values,
                TableOffset = -(starts[1] * counts[0] + starts[0]),
            };
        }
        if (starts[0] < 0 && atZero >= 0 && atZero < values.Length
            && Enumerable.Range(0, atZero).All(p => 2 * atZero - p < values.Length && values[p] == values[2 * atZero - p]))
        {
            return new TapWeights(byPlace[atZero..], null, WeightIndex.ByDistance) { Table = values[atZero..] };
        }
        return new TapWeights(byPlace, null, WeightIndex.InTurn) { Table = values, TableOffset = -starts[0] };
    }

    // A weighted kernel's term as its taps: `tap * w[i]`, or two taps one weight
    // apart from the center, `w * (a + b)`, as fxc factors a symmetric kernel.
    private static (HlslTreeNode Tap, HlslTreeNode Weight, bool WeightFirst)[] WeightedTaps(HlslTreeNode term)
    {
        if (WeightedTap(term) is var (tap, weight, first))
        {
            return [(tap, weight, first)];
        }
        // A row of taps fxc took as one dot with its weights: `dot(w.xyz, float3(a, b, c))`.
        if (term is DotProductOperation { X: GroupNode x, Y: GroupNode y })
        {
            for (int i = 0; i < 2; i++)
            {
                (GroupNode weights, GroupNode taps) = i == 0 ? (x, y) : (y, x);
                if (weights.Inputs.All(weight => weight is ConstantNode) && taps.Inputs.All(IsTap))
                {
                    return [.. taps.Inputs.Zip(weights.Inputs, (tap, weight) => (tap, weight, i == 0))];
                }
            }
            return null;
        }
        if (term is MultiplyOperation product)
        {
            for (int i = 0; i < 2; i++)
            {
                if (product.Inputs[i] is AddOperation { Addend1: var a, Addend2: var b } pair
                    && IsTap(a) && IsTap(b)
                    && product.Inputs[1 - i] is ConstantNode literal)
                {
                    return [(a, literal, i == 1), (b, literal, i == 1)];
                }
            }
        }
        return null;
    }

    // A weighted kernel's term, `tap * w[i]`: the tap and its weight, a constant
    // register or a literal.
    // A sample, or a groupshared vector's element.
    private static bool IsTap(HlslTreeNode node) => node is TextureLoadOutputNode or LoadStructuredNode { IsRaw: false };

    private static (HlslTreeNode Tap, HlslTreeNode Weight, bool WeightFirst)? WeightedTap(HlslTreeNode term)
    {
        if (term is not MultiplyOperation product)
        {
            return null;
        }
        for (int i = 0; i < 2; i++)
        {
            if (product.Inputs[i] is HlslTreeNode tap && IsTap(tap)
                && product.Inputs[1 - i] is HlslTreeNode weight
                && (weight is RegisterInputNode read ? IsConstantRegister(read.RegisterComponentKey) : weight is ConstantNode))
            {
                return (tap, weight, i == 1);
            }
        }
        return null;
    }

    private UnrolledSum TryTapGrid(HlslTreeNode top, List<HlslTreeNode> chain, List<HlslTreeNode> terms, bool weighted,
        bool nested = false)
    {
        (HlslTreeNode Tap, HlslTreeNode Weight, bool WeightFirst)[] TapsOf(HlslTreeNode term) => weighted
            ? WeightedTaps(term) is { } found && found.All(entry => entry.Tap is TextureLoadOutputNode) ? found : null
            : nested ? NestedTap(term) is TextureLoadOutputNode inner ? [(inner, null, false)] : null
            : term is TextureLoadOutputNode bare ? [(bare, null, false)] : null;
        if (terms.FirstOrDefault(term => TapsOf(term) != null) is not HlslTreeNode firstTerm)
        {
            return null;
        }
        var first = (TextureLoadOutputNode)TapsOf(firstTerm)[0].Tap;
        int lanes = first.TextureCoordinateInputs.Count();
        List<HlslTreeNode> tapTerms = [.. terms.Where(term => TapsOf(term) is { } found
            && found.All(entry => IsSameTap(first, (TextureLoadOutputNode)entry.Tap, lanes)))];
        // Per tap, a pair term's two in turn.
        var entries = tapTerms.SelectMany(TapsOf).ToList();
        List<TextureLoadOutputNode> taps = [.. entries.Select(entry => (TextureLoadOutputNode)entry.Tap)];
        // A tap inside more, `exp(-tap * len)`: what is around it alike in every
        // term, read in place where every term reads the same node.
        HashSet<HlslTreeNode> aroundShared = null;
        if (nested)
        {
            if (firstTerm is TextureLoadOutputNode)
            {
                return null;
            }
            aroundShared = SharedAroundTaps(tapTerms, taps);
            if (aroundShared == null)
            {
                return null;
            }
        }
        if (taps.Count < RerollMinimumCount || lanes == 0)
        {
            return null;
        }
        var bases = new HlslTreeNode[lanes];
        var offsets = new HlslTreeNode[lanes];
        var factors = new float[taps.Count, lanes];
        for (int l = 0; l < lanes; l++)
        {
            // The base is what some tap reads bare, or what every tap adds to.
            List<HlslTreeNode> candidates = [.. taps.SelectMany(tap => BaseCandidates(tap.Inputs[1 + l]))];
            foreach (HlslTreeNode candidate in candidates)
            {
                var found = new (float Factor, HlslTreeNode Offset)?[taps.Count];
                for (int t = 0; t < taps.Count; t++)
                {
                    found[t] = MovedFrom(taps[t].Inputs[1 + l], candidate);
                }
                List<HlslTreeNode> moved = [.. found.Where(f => f?.Offset != null).Select(f => f.Value.Offset)];
                if (found.All(f => f != null)
                    && moved.All(offset => NodeGrouper.AreNodesEquivalent(offset, moved.FirstOrDefault() ?? offset)))
                {
                    bases[l] = candidate;
                    offsets[l] = moved.FirstOrDefault();
                    for (int t = 0; t < taps.Count; t++)
                    {
                        factors[t, l] = found[t].Value.Factor;
                    }
                    break;
                }
            }
            if (bases[l] == null)
            {
                return null;
            }
        }
        // Taps between texels, `(float2(j, i) * 2 - 0.5) * texel`: factors of no
        // whole step, a grid once the least is taken off and the step divided out.
        (float Bias, float Stride) between = (0, 1);
        if (BetweenTexels(factors, taps.Count, lanes, whole: GridOf(factors, taps.Count, lanes) == null) is { } shifted)
        {
            (factors, between) = shifted;
        }
        if (GridOf(factors, taps.Count, lanes) is not var (axes, laneFactors, starts, counts)
            || between.Bias != 0 && laneFactors.Any(factor => factor is not (0 or 1)))
        {
            return null;
        }
        // Weighted: the taps' weights in counter order read in turn.
        TapWeights weights = null;
        if (weighted)
        {
            HlslTreeNode[] reads = [.. entries.Select(entry => entry.Weight)];
            weights = WeightsOf(reads, factors, axes, laneFactors, starts, counts);
            if (weights == null && counts.Length == 1)
            {
                // `uv - float2(i, 0) * texel` beside `w[i]`: the counter runs the
                // other way, the lanes moved by minus it.
                float[] flipped = [.. laneFactors.Select(factor => -factor)];
                int[] flippedStarts = [-(starts[0] + counts[0] - 1)];
                weights = WeightsOf(reads, factors, axes, flipped, flippedStarts, counts);
                if (weights != null)
                {
                    (laneFactors, starts) = (flipped, flippedStarts);
                }
            }
            if (weights == null)
            {
                return null;
            }
            weights = weights with { First = entries.Count(entry => entry.WeightFirst) * 2 > entries.Count };
        }
        TapLane[] tapLanes = [.. Enumerable.Range(0, lanes).Select(l => new TapLane(bases[l], offsets[l], axes[l], laneFactors[l]))];
        HlslTreeNode startTerm = StartTerm(tapTerms, entries.Select(entry => entry.Tap).ToList(), factors, axes, laneFactors, starts);
        HashSet<HlslTreeNode> iterations = HlslTreeNode.NewNodeSet();
        iterations.UnionWith(tapTerms);
        // An iteration's own nodes are its coordinates: what every tap reads alike
        // beside them (a compare value, the base, the offset) is named before the
        // loop where it is work.
        List<HlslTreeNode> shared = [.. first.Inputs.Where((input, i) => i == 0 || i > lanes),
            .. bases, .. offsets.Where(offset => offset != null), .. weights?.Reads ?? [], .. aroundShared ?? []];
        List<List<(HlslTreeNode First, HlslTreeNode Leaf)>> leaves = [.. tapTerms.Select(term =>
            shared.Select(leaf => (leaf, leaf)).ToList())];
        return new UnrolledSum(top, chain, tapTerms, leaves, [],
            [.. terms.Where(t => !iterations.Contains(t))])
        {
            Grid = new TapGrid(first, tapLanes, starts, counts)
            {
                Weights = weights,
                StartTerm = startTerm,
                Around = nested ? (firstTerm, aroundShared) : null,
                Between = between,
            },
        };
    }

    /// <summary>
    /// A sum of groupshared vector elements around one, `tile[y + i][x + j]` for a
    /// 3x3 box: fxc unrolls it into reads at constant row and column offsets from
    /// one base, which make a grid as a texture's taps do.
    /// </summary>
    private UnrolledSum TryGroupSharedGrid(HlslTreeNode top, List<HlslTreeNode> chain, List<HlslTreeNode> terms, bool weighted)
    {
        // A vector's lane of a two-dimensional array, `tile[y][x]`, or an element
        // of a one-dimensional one at a fixed byte offset, `line[x]`.
        bool IsVectorElement(HlslTreeNode term) => term is LoadStructuredNode { IsRaw: false, Inputs: [_, var offset, RegisterInputNode resource] } element
            && (element.VectorLane >= 0
                ? _registers.IsDwordAddressedThreadGroupSharedMemory(resource.RegisterComponentKey.RegisterKey)
                : resource.RegisterComponentKey.RegisterKey is D3D10RegisterKey { OperandType: OperandType.ThreadGroupSharedMemory } key
                    && !_registers.IsDwordAddressedThreadGroupSharedMemory(key)
                    && !_registers.RawThreadGroupSharedMemory.Contains(key.Number)
                    && offset is ConstantNode);
        (HlslTreeNode Tap, HlslTreeNode Weight, bool WeightFirst)[] TapsOf(HlslTreeNode term) => weighted
            ? WeightedTaps(term) is { } found && found.All(entry => IsVectorElement(entry.Tap)) ? found : null
            : IsVectorElement(term) ? [(term, null, false)] : null;
        if (terms.FirstOrDefault(term => TapsOf(term) != null) is not HlslTreeNode firstTerm)
        {
            return null;
        }
        var first = (LoadStructuredNode)TapsOf(firstTerm)[0].Tap;
        bool IsAlike(HlslTreeNode tap) => tap is LoadStructuredNode element && element.VectorLane == first.VectorLane
            && NodeGrouper.AreNodesEquivalent(element.Inputs[2], first.Inputs[2])
            && (first.VectorLane >= 0 || NodeGrouper.AreNodesEquivalent(element.Inputs[1], first.Inputs[1]));
        List<HlslTreeNode> tapTerms = [.. terms.Where(term => TapsOf(term) is { } found && found.All(entry => IsAlike(entry.Tap)))];
        var entries = tapTerms.SelectMany(TapsOf).ToList();
        List<LoadStructuredNode> taps = [.. entries.Select(entry => (LoadStructuredNode)entry.Tap)];
        if (taps.Count < RerollMinimumCount)
        {
            return null;
        }
        // An index as a variable part and a constant: `x + 2` is (x, 2), `2` (null, 2);
        // a variable assigned once, as what it holds (`t0.y` of `x + uint4(4, 3, 5, 2)`).
        (HlslTreeNode Variable, int Constant) Split(HlslTreeNode index) => index switch
        {
            TempVariableNode variable when SingleAssignedValue(variable) is HlslTreeNode value
                && Split(value) is var (inner, k) && inner is not TempVariableNode => (inner, k),
            ConstantNode { IntegerValue: int k } => (null, k),
            AddOperation { Addend2: ConstantNode { IntegerValue: int k } } add => (add.Addend1, k),
            AddOperation { Addend1: ConstantNode { IntegerValue: int k } } add => (add.Addend2, k),
            _ => (index, 0),
        };
        int[] laneInputs = first.VectorLane >= 0 ? [1, 0] : [0];
        int lanes = laneInputs.Length;
        var bases = new HlslTreeNode[lanes];
        var factors = new float[taps.Count, lanes];
        for (int l = 0; l < lanes; l++)
        {
            var split = taps.Select(tap => Split(tap.Inputs[laneInputs[l]])).ToList();
            HlslTreeNode variable = split[0].Variable;
            if (!split.All(s => s.Variable == null ? variable == null
                : variable != null && NodeGrouper.AreNodesEquivalent(s.Variable, variable)))
            {
                return null;
            }
            bases[l] = variable;
            for (int t = 0; t < taps.Count; t++)
            {
                factors[t, l] = split[t].Constant;
            }
        }
        if (GridOf(factors, taps.Count, lanes) is not var (axes, laneFactors, starts, counts)
            || Enumerable.Range(0, lanes).Any(l => axes[l] != -1 && laneFactors[l] != 1))
        {
            return null;
        }
        TapWeights weights = null;
        if (weighted)
        {
            weights = WeightsOf([.. entries.Select(entry => entry.Weight)], factors, axes, laneFactors, starts, counts);
            if (weights == null)
            {
                return null;
            }
            weights = weights with { First = entries.Count(entry => entry.WeightFirst) * 2 > entries.Count };
        }
        // A lane no tap moves keeps its whole index.
        TapLane[] tapLanes = [.. Enumerable.Range(0, lanes).Select(l => new TapLane(
            axes[l] == -1 ? first.Inputs[laneInputs[l]] : bases[l], null, axes[l], 1))];
        HashSet<HlslTreeNode> iterations = HlslTreeNode.NewNodeSet();
        iterations.UnionWith(tapTerms);
        List<HlslTreeNode> shared = [first.Inputs[2], .. tapLanes.Select(lane => lane.Base).Where(b => b != null),
            .. weights?.Reads ?? []];
        List<List<(HlslTreeNode First, HlslTreeNode Leaf)>> leaves = [.. tapTerms.Select(term =>
            shared.Select(leaf => (leaf, leaf)).ToList())];
        return new UnrolledSum(top, chain, tapTerms, leaves, [],
            [.. terms.Where(t => !iterations.Contains(t))])
        {
            Grid = new TapGrid(first, tapLanes, starts, counts)
            {
                Weights = weights,
                LaneInputs = laneInputs,
                StartTerm = StartTerm(tapTerms, [.. taps.Cast<HlslTreeNode>()], factors, axes, laneFactors, starts),
            },
        };
    }

    // The one sample in a term, not under another; null for none or several.
    private static TextureLoadOutputNode NestedTap(HlslTreeNode term)
    {
        TextureLoadOutputNode found = null;
        var stack = new Stack<HlslTreeNode>([term]);
        while (stack.Count != 0)
        {
            HlslTreeNode node = stack.Pop();
            if (node is TextureLoadOutputNode tap)
            {
                if (found != null && !ReferenceEquals(found, tap))
                {
                    return null;
                }
                found = tap;
                continue;
            }
            foreach (HlslTreeNode input in node.Inputs)
            {
                stack.Push(input);
            }
        }
        return found;
    }

    // The nodes around the taps every term reads by reference; null unless the
    // terms are otherwise alike node for node, each tap where the first's is.
    private static HashSet<HlslTreeNode> SharedAroundTaps(List<HlslTreeNode> terms, List<TextureLoadOutputNode> taps)
    {
        HashSet<HlslTreeNode> Around(HlslTreeNode term, HlslTreeNode tap)
        {
            HashSet<HlslTreeNode> nodes = HlslTreeNode.NewNodeSet();
            var stack = new Stack<HlslTreeNode>([term]);
            while (stack.Count != 0)
            {
                HlslTreeNode node = stack.Pop();
                if (!ReferenceEquals(node, tap) && nodes.Add(node))
                {
                    foreach (HlslTreeNode input in node.Inputs)
                    {
                        stack.Push(input);
                    }
                }
            }
            return nodes;
        }
        List<HashSet<HlslTreeNode>> arounds = [.. terms.Select((term, t) => Around(term, taps[t]))];
        HashSet<HlslTreeNode> common = HlslTreeNode.NewNodeSet();
        common.UnionWith(arounds[0]);
        foreach (HashSet<HlslTreeNode> around in arounds.Skip(1))
        {
            common.IntersectWith(around);
        }
        bool Alike(HlslTreeNode a, HlslTreeNode b, HlslTreeNode tapA, HlslTreeNode tapB)
        {
            if (ReferenceEquals(a, tapA) || ReferenceEquals(b, tapB))
            {
                return ReferenceEquals(a, tapA) && ReferenceEquals(b, tapB);
            }
            if (ReferenceEquals(a, b) && common.Contains(a))
            {
                return true;
            }
            return a.GetType() == b.GetType() && a.Inputs.Count == b.Inputs.Count && HasSameOwnState(a, b)
                && (a.Inputs.Count != 0 || NodeGrouper.AreNodesEquivalent(a, b))
                && a.Inputs.Zip(b.Inputs).All(pair => Alike(pair.First, pair.Second, tapA, tapB));
        }
        for (int t = 1; t < terms.Count; t++)
        {
            if (!Alike(terms[0], terms[t], taps[0], taps[t]))
            {
                return null;
            }
        }
        return common;
    }

    // The term that is the one tap at every counter's start; null if none is.
    private static HlslTreeNode StartTerm(List<HlslTreeNode> terms, List<HlslTreeNode> taps, float[,] factors,
        int[] axes, float[] laneFactors, int[] starts)
    {
        for (int t = 0; t < taps.Count; t++)
        {
            if (Enumerable.Range(0, axes.Length).All(l => axes[l] == -1 || factors[t, l] == laneFactors[l] * starts[axes[l]])
                && terms.SingleOrDefault(term => ReferenceEquals(term, taps[t])
                    || WeightedTaps(term) is [var only] && ReferenceEquals(only.Tap, taps[t])) is HlslTreeNode term)
            {
                return term;
            }
        }
        return null;
    }

    // Lanes of one grid: the same taps' other components, over the same counts.
    private static bool IsSameGrid(UnrolledSum first, UnrolledSum lane)
    {
        if (lane.Grid is not TapGrid grid || !grid.Starts.SequenceEqual(first.Grid.Starts)
            || !grid.Counts.SequenceEqual(first.Grid.Counts)
            || !grid.Lanes.Select(l => l.Axis).SequenceEqual(first.Grid.Lanes.Select(l => l.Axis))
            || lane.Iterations.Count != first.Iterations.Count
            || grid.Between != first.Grid.Between
            || (grid.Weights == null) != (first.Grid.Weights == null)
            || grid.Weights != null && !grid.Weights.Reads.Zip(first.Grid.Weights.Reads).All(pair => pair switch
            {
                (ConstantNode a, ConstantNode b) => a.Value == b.Value,
                (RegisterInputNode a, RegisterInputNode b) => a.RegisterComponentKey.Equals(b.RegisterComponentKey),
                _ => false,
            }))
        {
            return false;
        }
        // A weighted term is a product per lane; its tap is the lanes' one sample.
        static HlslTreeNode TapOf(HlslTreeNode term) => WeightedTaps(term)?[0].Tap ?? term;
        // The same term is the same tap, though fxc compared two taps in one
        // instruction (`cmp r0.yz` of a nested PCF tap's terms).
        return first.Iterations.All(tap => lane.Iterations.Any(other => ReferenceEquals(other, tap))
            || lane.Iterations.Count(other => HlslTreeNode.IsSameInstruction(TapOf(other), TapOf(tap))) == 1);
    }

    private static bool IsSameTap(TextureLoadOutputNode first, TextureLoadOutputNode tap, int lanes)
    {
        if (tap.GetType() != first.GetType() || tap.Inputs.Count != first.Inputs.Count
            || tap.TextureCoordinateInputs.Count() != lanes || !HasSameOwnState(first, tap))
        {
            return false;
        }
        for (int i = 0; i < tap.Inputs.Count; i++)
        {
            if ((i == 0 || i > lanes) && !NodeGrouper.AreNodesEquivalent(first.Inputs[i], tap.Inputs[i]))
            {
                return false;
            }
        }
        return true;
    }

    private static IEnumerable<HlslTreeNode> BaseCandidates(HlslTreeNode lane)
    {
        yield return lane;
        if (lane is AddOperation or SubtractOperation or MultiplyAddOperation)
        {
            foreach (HlslTreeNode input in lane.Inputs)
            {
                yield return input;
            }
        }
    }

    // The lane as its base moved by factor times offset; (0, null) for the base
    // itself, null for anything else.
    private static (float Factor, HlslTreeNode Offset)? MovedFrom(HlslTreeNode lane, HlslTreeNode laneBase)
    {
        // `mad(-texel, k, uv)`, the taps before the center: moved by -k.
        return MovedFromSigned(lane, laneBase) is (float factor, NegateOperation negated)
            ? (-factor, negated.Value)
            : MovedFromSigned(lane, laneBase);
    }

    private static (float Factor, HlslTreeNode Offset)? MovedFromSigned(HlslTreeNode lane, HlslTreeNode laneBase)
    {
        if (NodeGrouper.AreNodesEquivalent(lane, laneBase))
        {
            return (0, null);
        }
        static (float, HlslTreeNode) Scaled(HlslTreeNode offset, float sign)
        {
            if (offset is MultiplyOperation product)
            {
                for (int i = 0; i < 2; i++)
                {
                    if (product.Inputs[i] is ConstantNode { Value: not 0 } factor && !float.IsNaN(factor.Value)
                        && product.Inputs[1 - i] is not ConstantNode)
                    {
                        return (sign * factor.Value, product.Inputs[1 - i]);
                    }
                }
            }
            return (sign, offset);
        }
        switch (lane)
        {
            case AddOperation add when NodeGrouper.AreNodesEquivalent(add.Addend1, laneBase) && add.Addend2 is not ConstantNode:
                return Scaled(add.Addend2, 1);
            case AddOperation add when NodeGrouper.AreNodesEquivalent(add.Addend2, laneBase) && add.Addend1 is not ConstantNode:
                return Scaled(add.Addend1, 1);
            case SubtractOperation subtract when NodeGrouper.AreNodesEquivalent(subtract.Minuend, laneBase) && subtract.Subtrahend is not ConstantNode:
                return Scaled(subtract.Subtrahend, -1);
            case MultiplyAddOperation mad when NodeGrouper.AreNodesEquivalent(mad.Addend, laneBase):
                if (mad.Factor1 is ConstantNode { Value: not 0 } k1 && !float.IsNaN(k1.Value) && mad.Factor2 is not ConstantNode)
                {
                    return (k1.Value, mad.Factor2);
                }
                if (mad.Factor2 is ConstantNode { Value: not 0 } k2 && !float.IsNaN(k2.Value) && mad.Factor1 is not ConstantNode)
                {
                    return (k2.Value, mad.Factor1);
                }
                return null;
            default:
                return null;
        }
    }

    // How the taps' factors make a grid: per lane its axis and factor, and per
    // axis where it starts and how many it counts. One axis where every lane is
    // a fixed multiple of one whole number running through a range; else two
    // lanes of whole numbers covering a rectangle.
    private static (int[] Axes, float[] Factors, int[] Starts, int[] Counts)? GridOf(float[,] factors, int taps, int lanes)
    {
        static bool IsWhole(float value) => value == MathF.Floor(value) && MathF.Abs(value) < 64;
        int[] varying = [.. Enumerable.Range(0, lanes).Where(l => Enumerable.Range(0, taps).Any(t => factors[t, l] != 0))];
        if (varying.Length == 0)
        {
            return null;
        }
        // One axis: steps along the first varying lane.
        int lead = varying[0];
        if (Enumerable.Range(0, taps).All(t => IsWhole(factors[t, lead])))
        {
            var laneFactors = new float[lanes];
            bool fits = true;
            foreach (int l in varying)
            {
                float? ratio = null;
                for (int t = 0; t < taps && fits; t++)
                {
                    float step = factors[t, lead];
                    if (step == 0)
                    {
                        fits = factors[t, l] == 0;
                        continue;
                    }
                    float r = factors[t, l] / step;
                    fits = ratio == null || ratio == r;
                    ratio = r;
                }
                laneFactors[l] = ratio ?? 0;
            }
            int[] steps = [.. Enumerable.Range(0, taps).Select(t => (int)factors[t, lead]).Order()];
            // Every other texel, `float2(2 * i, 0)`: a counter by the common step.
            int stride = steps.Zip(steps.Skip(1)).Aggregate(0, (g, pair) => Gcd(g, pair.Second - pair.First));
            if (fits && stride > 0 && steps[0] % stride == 0
                && steps.Zip(steps.Skip(1)).All(pair => pair.Second == pair.First + stride))
            {
                return ([.. Enumerable.Range(0, lanes).Select(l => laneFactors[l] == 0 ? -1 : 0)],
                    [.. laneFactors.Select(factor => factor * stride)], [steps[0] / stride], [taps]);
            }
        }
        // Two axes: columns along the first varying lane, rows along the second.
        if (varying.Length != 2
            || !Enumerable.Range(0, taps).All(t => IsWhole(factors[t, varying[0]]) && IsWhole(factors[t, varying[1]])))
        {
            return null;
        }
        var points = new HashSet<(int, int)>(Enumerable.Range(0, taps)
            .Select(t => ((int)factors[t, varying[0]], (int)factors[t, varying[1]])));
        int x0 = points.Min(p => p.Item1), x1 = points.Max(p => p.Item1);
        int y0 = points.Min(p => p.Item2), y1 = points.Max(p => p.Item2);
        if (points.Count != taps || (x1 - x0 + 1) * (y1 - y0 + 1) != taps || x1 == x0 || y1 == y0)
        {
            return null;
        }
        int[] axes = [.. Enumerable.Range(0, lanes).Select(l => l == varying[0] ? 0 : l == varying[1] ? 1 : -1)];
        float[] unit = [.. Enumerable.Range(0, lanes).Select(l => axes[l] == -1 ? 0f : 1f)];
        return (axes, unit, [x0, y0], [x1 - x0 + 1, y1 - y0 + 1]);
    }

    // The offset register's component in line with an unmoved lane, from a
    // moved lane whose base is in line with its base too: texel.y beside texel.x
    // for uv.y beside uv.x. Null where there is none, as for `t.y` beside `t.x`
    // in another order, which is no one vector anyway.
    private HlslTreeNode UnmovedOffset(TapGrid grid, int lane)
    {
        HlslTreeNode unmovedBase = grid.Lanes[lane].Base;
        for (int l = 0; l < grid.Lanes.Length; l++)
        {
            if (grid.Lanes[l].Offset is RegisterInputNode { RegisterComponentKey: var key }
                && grid.Lanes[l].Base is IHasComponentIndex movedBase
                && unmovedBase is IHasComponentIndex inLine
                && inLine.ComponentIndex - movedBase.ComponentIndex == lane - l
                && _templateMatcher.CanGroupComponents(grid.Lanes[l].Base, unmovedBase, allowMatrixColumn: false)
                && key.ComponentIndex + lane - l is int component && component >= 0
                && component < _registers.GetRegisterMaskedLength(key.RegisterKey))
            {
                return new RegisterInputNode(new RegisterComponentKey(key.RegisterKey, component));
            }
        }
        return null;
    }

    // Factors of no whole step, every moved lane from one least value by one
    // whole multiple of a step: the factors less it over the step, and the two.
    // With whole, whole factors too (odd ones, `2 * i - 3`) on one lane, which
    // make no grid as they are. Null where the factors are whole otherwise, or make no such grid.
    private static (float[,] Factors, (float Bias, float Stride) Between)? BetweenTexels(float[,] factors, int taps, int lanes,
        bool whole)
    {
        int[] moved = [.. Enumerable.Range(0, lanes).Where(l => Enumerable.Range(0, taps).Any(t => factors[t, l] != 0))];
        // Whole on two lanes, `(2 * k - 1) * texel` per lane costs fxc a mad
        // more than the taps unrolled: a one-lane kernel only.
        bool allWhole = moved.All(l => Enumerable.Range(0, taps).All(t => factors[t, l] == MathF.Floor(factors[t, l])));
        if (moved.Length == 0 || allWhole && (!whole || moved.Length != 1))
        {
            return null;
        }
        float bias = factors[0, moved[0]];
        foreach (int l in moved)
        {
            for (int t = 0; t < taps; t++)
            {
                bias = MathF.Min(bias, factors[t, l]);
            }
        }
        // Each moved lane reaches the least, and steps from it in whole multiples
        // of the smallest step.
        float stride = 0;
        foreach (int l in moved)
        {
            for (int t = 0; t < taps; t++)
            {
                float step = factors[t, l] - bias;
                if (step > 0 && (stride == 0 || step < stride))
                {
                    stride = step;
                }
            }
        }
        if (stride == 0 || !allWhole && bias == MathF.Floor(bias) && stride == MathF.Floor(stride))
        {
            return null;
        }
        var shifted = new float[taps, lanes];
        foreach (int l in moved)
        {
            if (!Enumerable.Range(0, taps).Any(t => factors[t, l] == bias))
            {
                return null;
            }
            for (int t = 0; t < taps; t++)
            {
                float multiple = (factors[t, l] - bias) / stride;
                if (multiple != MathF.Round(multiple) || bias + MathF.Round(multiple) * stride != factors[t, l])
                {
                    return null;
                }
                shifted[t, l] = MathF.Round(multiple);
            }
        }
        return (shifted, (bias, stride));
    }

    private static int Gcd(int a, int b)
    {
        return b == 0 ? Math.Abs(a) : Gcd(b, a % b);
    }

    // The first tap taken at the counters' offset: each moved lane its base plus
    // the counter times its factor times its offset.
    private readonly Dictionary<(HlslTreeNode, RerolledLoop), HlslTreeNode> _tapIndices = new(
        new TupleReferenceComparer());

    private sealed class TupleReferenceComparer : IEqualityComparer<(HlslTreeNode, RerolledLoop)>
    {
        public bool Equals((HlslTreeNode, RerolledLoop) x, (HlslTreeNode, RerolledLoop) y) =>
            ReferenceEquals(x.Item1, y.Item1) && ReferenceEquals(x.Item2, y.Item2);

        public int GetHashCode((HlslTreeNode, RerolledLoop) obj) => HashCode.Combine(
            System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(obj.Item1),
            System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(obj.Item2));
    }

    private HlslTreeNode TapTerm(TapGrid grid, LoopCounterNode columns, LoopCounterNode rows)
    {
        if (grid.First is LoadStructuredNode element)
        {
            // Column then row: `tile[y + i][x + j]`.
            var indices = element.Inputs.ToList();
            for (int l = 0; l < grid.Lanes.Length; l++)
            {
                TapLane lane = grid.Lanes[l];
                LoopCounterNode counter = lane.Axis == 0 ? columns : rows;
                // One index node per base and loop, shared by the element's lanes:
                // a copy each reads as repeated text and is named in the loop.
                indices[grid.LaneInputs[l]] = lane.Axis == -1 ? lane.Base
                    : lane.Base == null ? counter
                    : _tapIndices.TryGetValue((lane.Base, counter.Loop), out HlslTreeNode index) ? index
                    : _tapIndices[(lane.Base, counter.Loop)] = new AddOperation(lane.Base, counter);
            }
            return Weighted(grid, element.CloneReading(indices), columns, rows);
        }
        var first = (TextureLoadOutputNode)grid.First;
        if (grid.MovesOffsets)
        {
            // The same coordinates, offset by the counters: `int2(j, i)`.
            var moved = (TextureLoadOutputNode)first.CloneReading(first.Inputs);
            moved.OffsetCounters = [.. grid.Lanes.Select(lane => lane.Axis == -1
                ? new ConstantNode(0)
                : Counted(lane.Axis == 0 ? columns : rows, lane.Factor))];
            return Weighted(grid, moved, columns, rows);
        }
        int lanes = grid.Lanes.Length;
        var inputs = first.Inputs.ToList();
        for (int l = 0; l < lanes; l++)
        {
            TapLane lane = grid.Lanes[l];
            if (lane.Axis == -1)
            {
                // Beside a moved lane, moved by nothing: `uv.xy + float2(i, 0) *
                // texel.xy` is one mad per two taps once fxc unrolls it, where a
                // bare `uv.y` lane is a mov per tap.
                inputs[1 + l] = UnmovedOffset(grid, l) is HlslTreeNode unmoved
                    ? new AddOperation(lane.Base, new MultiplyOperation(new ConstantNode(0), unmoved))
                    : lane.Base;
                continue;
            }
            // An int counter in a float constructor: `float2(j, i) * texel`.
            HlslTreeNode count = lane.Axis == 0 ? columns : rows;
            if (lane.Factor == -1)
            {
                count = new NegateOperation(count);
            }
            else if (lane.Factor != 1)
            {
                count = new MultiplyOperation(new ConstantNode(lane.Factor), count);
            }
            // Between texels: `(float2(j, i) * 2 - 0.5) * texel`.
            if (grid.Between.Stride != 1)
            {
                count = new MultiplyOperation(count, new ConstantNode(grid.Between.Stride));
            }
            if (grid.Between.Bias != 0)
            {
                count = new AddOperation(count, new ConstantNode(grid.Between.Bias));
            }
            inputs[1 + l] = new AddOperation(lane.Base, new MultiplyOperation(count, lane.Offset));
        }
        return Weighted(grid, first.CloneReading(inputs), columns, rows);
    }

    // A counter times a whole factor: `i`, `-i`, `2 * i`.
    private static HlslTreeNode Counted(LoopCounterNode counter, float factor) => factor switch
    {
        1 => counter,
        -1 => new NegateOperation(counter),
        _ => new MultiplyOperation(new ConstantNode((int)factor), counter),
    };

    // A tap times its weight, for a weighted grid.
    private HlslTreeNode Weighted(TapGrid grid, HlslTreeNode tap, LoopCounterNode columns, LoopCounterNode rows)
    {
        if (grid.Weights == null)
        {
            return tap;
        }
        // The weight in turn: `w[i]` of an array, else of one register's components.
        // One read for every lane, as fxc's one register: `t * w[i]`, not a
        // float4 of four reads.
        TapWeights weights = grid.Weights;
        if (weights.Index == WeightIndex.Constant)
        {
            return weights.First ? new MultiplyOperation(weights.Reads[0], tap) : new MultiplyOperation(tap, weights.Reads[0]);
        }
        // A literal table is one per values, shared by a sample's lanes.
        HlslTreeNode anchor = weights.Reads[0];
        LiteralTable table = null;
        if (weights.Table != null)
        {
            (table, anchor) = _pendingLiteralTables.FirstOrDefault(pending => pending.Table.Width == 1
                && pending.Table.Values.SequenceEqual(weights.Table));
            if (table == null)
            {
                string name = _pendingLiteralTables.Count == 0 ? "weights" : $"weights{_pendingLiteralTables.Count}";
                (table, anchor) = (new LiteralTable(name, weights.Table), weights.Reads[0]);
                _pendingLiteralTables.Add((table, anchor));
            }
        }
        if (!_tapIndices.TryGetValue((anchor, columns.Loop), out HlslTreeNode weight))
        {
            HlslTreeNode Read(HlslTreeNode index) => table != null
                ? new LiteralTableNode(table, weights.TableOffset != 0
                    ? new AddOperation(index, new ConstantNode(weights.TableOffset)) : index)
                : weights.Key != null
                ? new RelativeAddressNode(weights.Key, index) { IndexCountsElements = true }
                : new VectorComponentNode(new GroupNode(ComponentsInTurn(weights.Reads)), index);
            weight = weights.Index switch
            {
                WeightIndex.ByDistance => Read(new AbsoluteOperation(columns)),
                WeightIndex.RowMajor => Read(new AddOperation(new MultiplyOperation(rows, new ConstantNode(weights.Columns)), columns)),
                WeightIndex.RowComponents => new VectorComponentNode(
                    new GroupNode([.. Enumerable.Range(0, 4).Select(c => (HlslTreeNode)new RelativeAddressNode(
                        new RegisterComponentKey(weights.Key.RegisterKey, c), rows) { IndexCountsElements = true })]),
                    weights.ColumnStart == 0 ? columns : new AddOperation(columns, new ConstantNode(-weights.ColumnStart))),
                _ => Read(columns),
            };
            _tapIndices[(anchor, columns.Loop)] = weight;
        }
        return weights.First ? new MultiplyOperation(weight, tap) : new MultiplyOperation(tap, weight);
    }

    // Whether nothing but the sums reads a node inside an iteration. A reader no
    // statement reaches is one the templates replaced, and reads nothing.
    private bool IsClosed(List<UnrolledSum> lanes, IList<HlslTreeNode[]> registerGroups)
    {
        HashSet<HlslTreeNode> live = null;
        HashSet<HlslTreeNode> inside = HlslTreeNode.NewNodeSet();
        foreach (UnrolledSum lane in lanes)
        {
            inside.UnionWith(lane.Chain);
            for (int k = 0; k < lane.Iterations.Count; k++)
            {
                inside.UnionWith(IterationNodes(lane.Iterations[k], lane.Leaves[k]));
            }
        }
        foreach (UnrolledSum lane in lanes)
        {
            for (int k = 0; k < lane.Iterations.Count; k++)
            {
                foreach (HlslTreeNode node in IterationNodes(lane.Iterations[k], lane.Leaves[k]))
                {
                    if (!node.Outputs.All(inside.Contains)
                        && node.Outputs.Any(reader => !inside.Contains(reader)
                            && (live ??= LiveValues(registerGroups)).Contains(reader)))
                    {
                        return false;
                    }
                }
            }
        }
        return true;
    }

    // A statement may still hold a value from before the templates (a return's
    // `mad(x, rcp(a), c)` that became `x / a + c`): it is live as it is now.
    private HashSet<HlslTreeNode> LiveValues(IList<HlslTreeNode[]> registerGroups)
    {
        var roots = new List<HlslTreeNode>();
        new StatementVisitor([.. _functionStatements]).Visit(statement =>
        {
            roots.AddRange(statement.Outputs.Values);
            roots.AddRange(statement.Inputs.Values);
            roots.AddRange(statement.HeldNodes);
        });
        HashSet<HlslTreeNode> live = HlslTreeNode.NewNodeSet();
        live.UnionWith(Reachable(roots.Where(root => root != null).Select(_templateMatcher.Current)));
        live.UnionWith(Reachable(registerGroups.SelectMany(g => g)));
        return live;
    }

    // An iteration's own operations: everything under it down to its leaves.
    private static HashSet<HlslTreeNode> IterationNodes(HlslTreeNode term, List<(HlslTreeNode First, HlslTreeNode Leaf)> leaves)
    {
        HashSet<HlslTreeNode> stop = HlslTreeNode.NewNodeSet();
        foreach (var (_, leaf) in leaves)
        {
            stop.Add(leaf);
        }
        HashSet<HlslTreeNode> nodes = HlslTreeNode.NewNodeSet();
        var stack = new Stack<HlslTreeNode>([term]);
        while (stack.Count != 0)
        {
            HlslTreeNode node = stack.Pop();
            if (stop.Contains(node) || !nodes.Add(node))
            {
                continue;
            }
            foreach (HlslTreeNode input in node.Inputs)
            {
                stack.Push(input);
            }
        }
        return nodes;
    }

    /// <summary>
    /// A rerolled loop's body: what its term repeats is named inside it, as in
    /// any statement. Once per loop.
    /// </summary>
    private (IList<string> Lines, IList<string> Terms) CompileLoopBody(RerolledLoop loop, IList<IList<HlslTreeNode>> terms)
    {
        if (loop.Body is { } body)
        {
            return body;
        }
        loop.Counter = GetLoopVariableName(_loopDepth);
        if (loop.Inner != null)
        {
            loop.Inner.Counter = GetLoopVariableName(_loopDepth + 1);
        }
        string enclosingLoopVariable = _compiler.LoopVariableName;
        _compiler.LoopVariableName = loop.Counter;
        _loopDepth++;
        _blockCounters.Push([]);
        var namedStructures = SaveNamedStructures();
        bool enclosingRerolledBody = _inRerolledBody;
        _inRerolledBody = true;
        try
        {
            List<HlslTreeNode[]> roots = [.. terms.Select(variable => variable.ToArray())];
            List<string> lines = [.. CompileSharedSubexpressions(roots).Select(named => named.Text)];
            List<string> compiled = [.. roots.Select(root => _compiler.Compile(root))];
            loop.Body = (lines, compiled);
            return (lines, compiled);
        }
        finally
        {
            _inRerolledBody = enclosingRerolledBody;
            RestoreNamedStructures(namedStructures);
            _blockCounters.Pop();
            _loopDepth--;
            _compiler.LoopVariableName = enclosingLoopVariable;
        }
    }

    // The components a counter indexes: from x, the whole register (`w[i]`, not
    // `w.xyz[i]`); from further on, those read (`w.yzw[i]`).
    private HlslTreeNode[] ComponentsInTurn(IEnumerable<HlslTreeNode> read)
    {
        HlslTreeNode[] components = [.. read];
        RegisterComponentKey first = ((RegisterInputNode)components[0]).RegisterComponentKey;
        int length = _registers.GetRegisterMaskedLength(first.RegisterKey);
        if (first.ComponentIndex != 0 || length <= components.Length || length > 4)
        {
            return components;
        }
        return [.. Enumerable.Range(0, length).Select(c => c < components.Length
            ? components[c]
            : new RegisterInputNode(new RegisterComponentKey(first.RegisterKey, c)))];
    }

    private List<HlslTreeNode[]> Reroll(List<List<UnrolledSum>> variables, IList<HlslTreeNode[]> registerGroups)
    {
        List<UnrolledSum> lanes = [.. variables.SelectMany(variable => variable)];
        TempVariableNode[] laneVariables = [.. variables.SelectMany(variable =>
            CreateTempVariables([.. variable.Select(lane => lane.Top)]))];
        TapGrid grid = lanes[0].Grid;
        RerolledLoop inner = grid?.Counts.Length == 2 ? new RerolledLoop(grid.Counts[0]) { Start = grid.Starts[0] } : null;
        // A resource array's elements count from the first read: `t[i]` from 1.
        int[] elements = grid == null ? ResourceElements(lanes[0].Leaves, lanes[0].Varying) : null;
        // A fold with nothing beside it starts from its first tap and loops over the rest.
        int skipped = lanes[0].Fold is MaximumOperation or MinimumOperation && lanes[0].Rest.Count == 0 ? 1 : 0;
        var loop = grid == null
            ? new RerolledLoop(lanes[0].Iterations.Count) { Bound = lanes[0].Bound, Start = elements?[0] ?? 0 }
            : new RerolledLoop(grid.Counts[^1] - skipped) { Start = grid.Starts[^1] + skipped, Inner = inner };
        var counter = new LoopCounterNode();
        // The term is the first iteration's operations copied, over reads indexed by
        // the counter; shared between lanes as the originals were.
        var copies = new Dictionary<HlslTreeNode, HlslTreeNode>(ReferenceEqualityComparer.Instance);
        var terms = new HlslTreeNode[lanes.Count];
        var subtracted = new bool[lanes.Count];
        var unsigned = new HlslTreeNode[lanes.Count];
        for (int c = 0; c < lanes.Count; c++)
        {
            UnrolledSum lane = lanes[c];
            if (lane.Grid != null)
            {
                terms[c] = TapTerm(lane.Grid, new LoopCounterNode { Loop = inner ?? loop }, new LoopCounterNode { Loop = loop });
                if (lane.Grid.Around is var (around, aroundShared))
                {
                    HlslTreeNode tap = terms[c];
                    HlslTreeNode CopyAround(HlslTreeNode node) => ReferenceEquals(node, lane.Grid.First) ? tap
                        : aroundShared.Contains(node) ? node
                        : node.CloneReading([.. node.Inputs.Select(CopyAround)]);
                    terms[c] = CopyAround(around);
                }
                continue;
            }
            // Literals of no step are a table's columns, `offsets[i]`.
            if (ResourceElements(lane.Leaves, lane.Varying) == null
                && TabledLiterals(lane.Iterations[0], lane.Leaves, lane.Varying) is { } tabled
                && !tabled.Any(p => copies.ContainsKey(lane.Leaves[0][p].Leaf)))
            {
                // What moves a sample's coordinates is a table of offsets, the
                // rest (a tap's weight) one of weights.
                HashSet<HlslTreeNode> within = IterationNodes(lane.Iterations[0], lane.Leaves[0]);
                bool MovesTap(HlslTreeNode node) => node.Outputs.Any(reader => within.Contains(reader)
                    && (reader is TextureLoadOutputNode || MovesTap(reader)));
                foreach (var columns in tabled.GroupBy(p => MovesTap(lane.Leaves[0][p].Leaf)).OrderByDescending(g => g.Key))
                {
                    List<int> part = [.. columns];
                    string kind = columns.Key ? "offsets" : "weights";
                    int taken = _pendingLiteralTables.Count(pending => pending.Table.Name.StartsWith(kind, StringComparison.Ordinal));
                    var table = new LiteralTable(taken == 0 ? kind : $"{kind}{taken}",
                        [.. lane.Leaves.SelectMany(l => part.Select(p => ((ConstantNode)l[p].Leaf).Value))], part.Count);
                    _pendingLiteralTables.Add((table, lane.Leaves[0][part[0]].Leaf));
                    for (int column = 0; column < part.Count; column++)
                    {
                        copies[lane.Leaves[0][part[column]].Leaf] = part.Count == 1
                            ? new LiteralTableNode(table, counter)
                            : new LiteralTableNode(table, counter, column);
                    }
                }
            }
            foreach (int p in lane.Varying)
            {
                if (copies.ContainsKey(lane.Leaves[0][p].Leaf))
                {
                    continue;
                }
                if (lane.Leaves[0][p].Leaf is ConstantNode { IntegerValue: not null } sampleIndex)
                {
                    int step = IsSharedIndex(sampleIndex) ? SharedIndexStep(lane.Leaves, p) : 1;
                    copies.TryAdd(sampleIndex, step == 1 ? counter : new MultiplyOperation(counter, new ConstantNode(step)));
                    continue;
                }
                if (lane.Leaves[0][p].Leaf is ConstantNode literal)
                {
                    float step = LiteralStep([.. lane.Leaves.Select(l => ((ConstantNode)l[p].Leaf).Value)],
                        ResourceElements(lane.Leaves, lane.Varying)).Value;
                    copies.TryAdd(literal, new MultiplyOperation(counter, new ConstantNode(step)));
                    continue;
                }
                if (ResourceArrayElement(lane.Leaves[0][p].Leaf) is var (_, element))
                {
                    var resource = (RegisterInputNode)lane.Leaves[0][p].Leaf;
                    var key = (D3D10RegisterKey)resource.RegisterComponentKey.RegisterKey;
                    copies.TryAdd(resource, new IndexedResourceNode(new RegisterComponentKey(
                        new D3D10RegisterKey(key.OperandType, key.Number - element),
                        resource.RegisterComponentKey.ComponentIndex), counter));
                    continue;
                }
                var leaf = (RegisterInputNode)lane.Leaves[0][p].Leaf;
                if (copies.ContainsKey(leaf))
                {
                    continue;
                }
                RegisterComponentKey[] keys = [.. lane.Leaves.Select(l => ((RegisterInputNode)l[p].Leaf).RegisterComponentKey)];
                copies[leaf] = IsColorIndexPerIteration(keys, [.. lane.Leaves.Select(l => l[p].Leaf)])
                    ? new VectorComponentNode(new GroupNode([.. lane.Leaves.Select(l => l[p].Leaf)]), counter)
                    : IsComponentPerIteration(keys)
                    ? new VectorComponentNode(new GroupNode(ComponentsInTurn(lane.Leaves.Select(l => l[p].Leaf))), counter)
                    : IsPackedComponentPerIteration(keys)
                    ? PackedComponent(keys[0].RegisterKey, counter)
                    // A ConstantBuffer<T> array's element is a buffer: `lights[i].color`.
                    : BufferArrayElement(leaf.RegisterComponentKey) != null
                    ? new IndexedResourceNode(leaf.RegisterComponentKey, counter)
                    : new RelativeAddressNode(leaf.RegisterComponentKey, counter) { IndexCountsElements = true };
            }
            HashSet<HlslTreeNode> operations = IterationNodes(lane.Iterations[0], lane.Leaves[0]);
            HlslTreeNode Copy(HlslTreeNode node)
            {
                if (copies.TryGetValue(node, out HlslTreeNode copy))
                {
                    return copy;
                }
                if (!operations.Contains(node))
                {
                    return node;
                }
                copy = node.CloneReading([.. node.Inputs.Select(Copy)]);
                copies[node] = copy;
                return copy;
            }
            terms[c] = Copy(lane.Iterations[0]);
            // A multiply's lane nothing reads (a projection's z) is copied with the
            // ones read: the copy is still one multiply, `float4 t0 = mul(...)`.
            foreach (MatrixMultiplyOutputNode multiply in copies.Keys.OfType<MatrixMultiplyOutputNode>().ToList())
            {
                foreach (MatrixMultiplyOutputNode unread in multiply.Lanes() ?? [])
                {
                    if (unread.Outputs.Count == 0 && !copies.ContainsKey(unread))
                    {
                        copies[unread] = unread.CloneReading([.. unread.Inputs.Select(Copy)]);
                    }
                }
            }
            unsigned[c] = terms[c];
            subtracted[c] = lane.Subtracted;
            // `t -= a * b`, not `t += -a * b`: a negation on top of the term, or
            // on a factor of it, turns the add into a subtract.
            if (terms[c] is NegateOperation { Value: HlslTreeNode negated })
            {
                terms[c] = negated;
                subtracted[c] = !subtracted[c];
            }
            else if (terms[c] is MultiplyOperation product
                && product.Inputs.Count(input => input is NegateOperation) == 1)
            {
                terms[c] = new MultiplyOperation(
                    product.Factor1 is NegateOperation first ? first.Value : product.Factor1,
                    product.Factor2 is NegateOperation second ? second.Value : product.Factor2);
                subtracted[c] = !subtracted[c];
            }
        }
        // A variable's lanes are written with one sign: unflipped unless all flip.
        int offset = 0;
        foreach (List<UnrolledSum> variable in variables)
        {
            IEnumerable<int> range = Enumerable.Range(offset, variable.Count);
            if (range.Any(c => subtracted[c] != subtracted[offset]))
            {
                foreach (int c in range)
                {
                    terms[c] = unsigned[c];
                    subtracted[c] = lanes[c].Subtracted;
                }
            }
            offset += variable.Count;
        }
        // What every iteration reads alike and fxc computed once (a normalized
        // view vector, a world position) is named before the loop, not computed
        // in it.
        var groups = new List<HlslTreeNode[]>();
        List<HlslTreeNode> shared = [.. lanes
            .SelectMany(lane => lane.Leaves[0].Select(pair => pair.Leaf))
            .Where(IsLoopInvariantWork)
            .Distinct(ReferenceEqualityComparer.Instance)
            .Cast<HlslTreeNode>()];
        // A dot inside another invariant that is a lane of invariant dots (`t2.z -
        // bias` beside the t2.xy a sample reads) is named with them, as one product.
        List<HlslTreeNode> siblings = [.. Reachable(shared)
            .Where(node => node is DotProductOperation && !shared.Contains(node)
                && shared.Any(leaf => leaf is DotProductOperation
                    && _templateMatcher.CanGroupComponents(leaf, node, allowMatrixColumn: true)))];
        shared.AddRange(siblings);
        var invariants = new List<HlslTreeNode>();
        // A projection divided by its w is named first, whole, as outside a loop:
        // `float4 t1 = mul(p, invProj);`, then `t1.xyz / t1.w`, not the mul twice.
        List<MatrixMultiplyOutputNode[]> projections = [.. shared
            .OfType<DivisionOperation>()
            .Select(divide => divide.Divisor is MatrixMultiplyOutputNode { RowCount: 4, ComponentIndex: 3 } w
                && w.Lanes() is MatrixMultiplyOutputNode[] all && DividedByW(all) != null ? all : null)
            .Where(all => all != null && !all.Any(shared.Contains))
            .DistinctBy(all => (HlslTreeNode)all[3], ReferenceEqualityComparer.Instance)];
        foreach (MatrixMultiplyOutputNode[] projection in projections)
        {
            TempVariableNode[] named = CreateTempVariables(projection);
            groups.Add([.. projection.Select((lane, i) => (HlslTreeNode)NameSubexpression(lane, named[i]))]);
            invariants.AddRange(named);
        }
        while (shared.Count != 0)
        {
            HlslTreeNode first = shared[0];
            // Lanes of one vector are one variable, also where each was its own
            // instruction (a `mul` by a matrix's rows, a cross product).
            List<HlslTreeNode> instruction = [.. shared
                .Where(leaf => ReferenceEquals(leaf, first) || HlslTreeNode.IsSameInstruction(leaf, first)
                    || Operation.IsSameKind(first, leaf)
                        && _templateMatcher.CanGroupComponents(first, leaf, allowMatrixColumn: true))
                .OrderBy(leaf => leaf.SourceInstruction).ThenBy(leaf => leaf.SourceComponent)
                .Take(4)];
            shared.RemoveAll(instruction.Contains);
            TempVariableNode[] named = CreateTempVariables(instruction);
            groups.Add([.. instruction.Select((leaf, i) => (HlslTreeNode)NameSubexpression(leaf, named[i]))]);
            invariants.AddRange(named);
        }
        // An addend reading another of the loop's sums can only be added after it.
        HashSet<HlslTreeNode> tops = HlslTreeNode.NewNodeSet();
        tops.UnionWith(lanes.Select(lane => lane.Top));
        var assignment = new HlslTreeNode[lanes.Count];
        for (int c = 0; c < lanes.Count; c++)
        {
            UnrolledSum lane = lanes[c];
            TempVariableNode variable = laneVariables[c];
            // An addend fxc added first is the value the loop starts from (`light =
            // ambient`); one it added last, at the top, is added after the loop:
            // the other way round costs an instruction.
            bool IsAfter(HlslTreeNode addend) => lane.Top.Inputs.Contains(addend)
                || Reachable([addend]).Any(tops.Contains);
            List<HlslTreeNode> before = [.. lane.Rest.Where(addend => lane.Fold != null || !IsAfter(addend))];
            List<HlslTreeNode> after = [.. lane.Rest.Where(addend => lane.Fold == null && IsAfter(addend))];
            HlslTreeNode Join(HlslTreeNode a, HlslTreeNode b) => lane.Fold switch
            {
                MaximumOperation => new MaximumOperation(a, b),
                MinimumOperation => new MinimumOperation(a, b),
                MultiplyOperation => new MultiplyOperation(a, b),
                _ => new AddOperation(a, b),
            };
            // A max or min with nothing beside it starts from the tap at the start.
            HlslTreeNode startTap = lane.Fold is MaximumOperation or MinimumOperation && before.Count == 0
                ? lane.Grid.StartTerm : null;
            HlslTreeNode initialValue = startTap ?? (before.Count == 0
                ? new ConstantNode(lane.Fold is MultiplyOperation ? 1 : 0)
                : before.Skip(1).Aggregate(before[0], Join));
            // The iterations and the adds joining them are read no more.
            HashSet<HlslTreeNode> dropped = HlslTreeNode.NewNodeSet();
            dropped.UnionWith(lane.Chain);
            for (int k = 0; k < lane.Iterations.Count; k++)
            {
                if (!ReferenceEquals(lane.Iterations[k], startTap))
                {
                    dropped.UnionWith(IterationNodes(lane.Iterations[k], lane.Leaves[k]));
                }
            }
            // The sum's readers read the variable, plus what fxc added after it.
            HlslTreeNode top = lane.Top;
            HlslTreeNode total = after.Aggregate((HlslTreeNode)variable, (sum, addend) => new AddOperation(sum, addend));
            foreach (HlslTreeNode reader in top.Outputs.ToList())
            {
                for (int i = 0; i < reader.Inputs.Count; i++)
                {
                    if (ReferenceEquals(reader.Inputs[i], top))
                    {
                        reader.Inputs[i] = total;
                        total.Outputs.Add(reader);
                    }
                }
                top.Outputs.Remove(reader);
            }
            for (int g = 0; g < registerGroups.Count; g++)
            {
                registerGroups[g] = [.. registerGroups[g].Select(root => ReferenceEquals(root, top) ? total : root)];
            }
            foreach (HlslTreeNode node in dropped)
            {
                foreach (HlslTreeNode input in node.Inputs)
                {
                    input.Outputs.Remove(node);
                }
            }
            assignment[c] = new TempAssignmentNode(variable, new RerolledSumNode(initialValue, terms[c], loop, invariants)
            {
                Subtracted = subtracted[c],
                Fold = lane.Fold switch
                {
                    MaximumOperation => "max",
                    MinimumOperation => "min",
                    MultiplyOperation => "*",
                    _ => null,
                },
            });
        }
        groups.Add(assignment);
        return groups;
    }

    // A name taken inside a statement reads the new value of an assignment there
    // where a node in it was recorded reading that value: else the sort takes
    // `t1 = t0.x >> 1` for a read of the old t0.x, which the variable cannot tell
    // apart, and puts it before the assignment.
    private void InheritNewValueReads(List<HlslTreeNode[]> named, IList<HlslTreeNode[]> registerGroups)
    {
        List<TempAssignmentNode> assignments = [.. registerGroups.SelectMany(g => g).OfType<TempAssignmentNode>()
            .Where(assignment => assignment.NewValueReaders.Count != 0)];
        if (assignments.Count == 0)
        {
            return;
        }
        Dictionary<TempAssignmentNode, HashSet<HlslTreeNode>> readers = assignments.ToDictionary(
            assignment => assignment, NewValueReaders);
        foreach (TempAssignmentNode name in named.SelectMany(g => g).OfType<TempAssignmentNode>())
        {
            HashSet<HlslTreeNode> inside = HlslTreeNode.NewNodeSet();
            var stack = new Stack<HlslTreeNode>([name.Value]);
            while (stack.Count != 0)
            {
                HlslTreeNode node = stack.Pop();
                if (node is TempVariableNode || !inside.Add(node))
                {
                    continue;
                }
                foreach (HlslTreeNode input in HlslTreeNode.TraversableInputs(node))
                {
                    stack.Push(input);
                }
            }
            foreach (TempAssignmentNode assignment in assignments)
            {
                if (!ReferenceEquals(assignment, name)
                    && !name.DependsOnNewValueOf.Contains(assignment)
                    && readers[assignment].Overlaps(inside))
                {
                    name.DependsOnNewValueOf.Add(assignment);
                }
            }
        }
    }

    /// <summary>
    /// The nodes the finalizer recorded reading an assignment's new value, as the
    /// templates have left them: a reader folded into the one reading it (`x + -t`
    /// into `x - t`), or itself rewritten (`-c + t` into `t - c`), is its result;
    /// one folded into the variable (`t + 0`) passes the read to its readers.
    /// </summary>
    private HashSet<HlslTreeNode> NewValueReaders(TempAssignmentNode written)
    {
        HashSet<HlslTreeNode> readers = HlslTreeNode.NewNodeSet();
        readers.UnionWith(written.NewValueReaders);
        // Until nothing more: a reduction reading a reader's result reads the new
        // value too. A dot built lane by lane, `dot(xy) + z * c` and then that plus
        // the w lane, is two reductions, and the first's result is an input of
        // the second, not one of the recorded readers.
        var done = new HashSet<HlslTreeNode>(ReferenceEqualityComparer.Instance);
        bool grew = true;
        while (grew)
        {
            grew = false;
            foreach ((HlslTreeNode reduced, HlslTreeNode result) in _templateMatcher.Replacements)
            {
                if (done.Contains(reduced)
                    || !(readers.Contains(reduced) || reduced.Inputs.Any(readers.Contains)))
                {
                    continue;
                }
                done.Add(reduced);
                grew = true;
                HlslTreeNode current = _templateMatcher.Current(result);
                readers.Add(current);
                readers.Add(result);
                // Folded into the variable itself (`t + 0`): its readers read the
                // new value now.
                if (ReferenceEquals(current, written.TempVariable))
                {
                    readers.UnionWith(reduced.Outputs.Select(_templateMatcher.Current));
                }
            }
        }
        return readers;
    }

    // The loads statements have named, with the statement that named them.
    private readonly Dictionary<HlslTreeNode, (TempVariableNode Variable, IStatement Statement)> _namedLoads =
        new(ReferenceEqualityComparer.Instance);

    /// <summary>
    /// Reads a load an earlier statement named through that name, where in scope.
    /// Reloading costs an instruction, and after a store it reads the stored value.
    /// </summary>
    private void ReadEarlierNames(IList<HlslTreeNode[]> registerGroups)
    {
        if (_namedLoads.Count == 0 || _currentStatement == null)
        {
            return;
        }
        HashSet<HlslTreeNode> reachable = HlslTreeNode.NewNodeSet();
        foreach (HlslTreeNode node in Reachable(registerGroups.SelectMany(g => g)))
        {
            reachable.Add(node);
        }
        foreach (HlslTreeNode node in reachable.ToList())
        {
            if (!_namedLoads.TryGetValue(node, out var named)
                || ReferenceEquals(named.Statement, _currentStatement)
                || !IsInScopeAfter(named.Statement, _currentStatement))
            {
                continue;
            }
            Rewire(node, named.Variable, reachable);
            for (int g = 0; g < registerGroups.Count; g++)
            {
                for (int i = 0; i < registerGroups[g].Length; i++)
                {
                    if (ReferenceEquals(registerGroups[g][i], node))
                    {
                        registerGroups[g][i] = named.Variable;
                    }
                }
            }
        }
    }

    // Values named for later statements to read too (SharedWithLaterStatements).
    private readonly HashSet<HlslTreeNode> _namedForLater = HlslTreeNode.NewNodeSet();

    /// <summary>
    /// A computation this statement writes that a later statement of its block
    /// reads as well: named here, once, and read by name there. Named only there,
    /// it was written out in full here first: `uint t7 = c ? t4 ^ (t4 >> 16) : t2;
    /// uint t8 = t4 ^ (t4 >> 16);`.
    /// </summary>
    private List<HlslTreeNode[]> SharedWithLaterStatements(
        List<(HlslTreeNode[] Nodes, string Text)> recording,
        HashSet<HlslTreeNode> grouped,
        HashSet<HlslTreeNode> roots)
    {
        if (_currentStatement == null
            || FindPlace(_functionStatements, _currentStatement) is not (IList<IStatement> body, int index)
            || index + 1 >= body.Count)
        {
            return null;
        }
        HashSet<HlslTreeNode> later = null;
        foreach ((HlslTreeNode[] nodes, string text) in recording.OrderByDescending(r => r.Text.Length))
        {
            // Read three times or more, and no address: an index or a byte offset
            // stays in its subscript, and the member lookup needs it there.
            if (nodes is not [Operation node] || text.Length < 12
                || !IsNameable(node) || roots.Contains(node) || grouped.Contains(node)
                // A cast of a constant or an input is a read, not a computation.
                || node is ConvertOperation { Value: not Operation }
                || node.Outputs.Distinct(ReferenceEqualityComparer.Instance).Count() < 3
                || node.Outputs.Any(reader => reader is TempAssignmentNode
                    or LoadStructuredNode or ResourceLoadNode or TextureLoadOutputNode
                    or RelativeAddressNode or IndexableTempLoadNode))
            {
                continue;
            }
            later ??= ValuesOf(body.Skip(index + 1));
            if (later.Contains(node))
            {
                _namedForLater.Add(node);
                return [[node]];
            }
        }
        return null;
    }

    private void RecordNames(List<HlslTreeNode[]> named)
    {
        if (_currentStatement == null)
        {
            return;
        }
        foreach (TempAssignmentNode assignment in named.SelectMany(g => g).OfType<TempAssignmentNode>())
        {
            // Or a fetch named half (DroppedHalfCast's): later readers read the cast.
            if ((assignment.Value is LoadStructuredNode or TextureLoadOutputNode or ResourceLoadNode
                    || assignment.Value is ConvertOperation { TargetType: "half", Value: TextureLoadOutputNode }
                    || _namedForLater.Contains(assignment.Value))
                && !_namedLoads.ContainsKey(assignment.Value))
            {
                _namedLoads[assignment.Value] = (assignment.TempVariable, _currentStatement);
            }
        }
    }

    // Whether `later` follows `earlier` in its body (at any depth), so its names are in scope.
    private bool IsInScopeAfter(IStatement earlier, IStatement later)
    {
        if (FindPlace(_functionStatements, earlier) is not (IList<IStatement> body, int index))
        {
            return false;
        }
        for (int k = index + 1; k < body.Count; k++)
        {
            bool found = false;
            new StatementVisitor([body[k]]).Visit(statement => found |= ReferenceEquals(statement, later));
            if (found)
            {
                return true;
            }
        }
        return false;
    }

    private bool AreRowsOfOneProduct(TempVariableNode[] variables, Dictionary<TempVariableNode, HlslTreeNode[]> scalars)
    {
        MatrixMultiplicationGrouper matrices = _grouper.MatrixMultiplicationGrouper;
        DotProductOperation[] dots = [.. variables.Select(v => ((TempAssignmentNode)scalars[v][0]).Value).OfType<DotProductOperation>()];
        return dots.Length == variables.Length && dots.Length >= 2
            && dots.Skip(1).All(dot => matrices.AreRowsOfOneMatrix(dots[0], dot));
    }

    // The rows of one product grouped as a register's lanes, each its own
    // variable (fxc moved each lane on its own): one variable, lanes in order.
    private void MergeProductRows(HlslTreeNode[] lanes)
    {
        // Lanes of one instruction numbered apart (WidenWithSiblingLanes) are one
        // variable, in lane order.
        if (lanes.Length >= 2
            && lanes.All(lane => lane is TempAssignmentNode assignment
                && NodeGrouper.AreOwnLanesOfOneInstruction((TempAssignmentNode)lanes[0], assignment)
                    == !ReferenceEquals(lane, lanes[0]))
            && lanes.Select(lane => ((TempAssignmentNode)lane).TempVariable.DeclarationIndex).Distinct().Count() > 1)
        {
            TempVariableNode[] variables = [.. lanes.Cast<TempAssignmentNode>()
                .OrderBy(lane => lane.Value.SourceComponent).Select(lane => lane.TempVariable)];
            int? number = variables.Select(variable => variable.DeclarationIndex).Where(n => n != null).Min();
            for (int i = 0; i < variables.Length; i++)
            {
                variables[i].DeclarationIndex = number;
                variables[i].ComponentIndex = i;
                variables[i].VariableSize = variables.Length;
            }
            return;
        }
        if (lanes.Length < 2
            || !lanes.All(lane => lane is TempAssignmentNode { IsReassignment: false, Value: DotProductOperation })
            || lanes.Select(lane => ((TempAssignmentNode)lane).TempVariable).Distinct(ReferenceEqualityComparer.Instance).Count() != lanes.Length
            || !AreRowsOfOneProduct([.. lanes.Select(lane => ((TempAssignmentNode)lane).TempVariable)],
                lanes.ToDictionary(lane => ((TempAssignmentNode)lane).TempVariable, lane => new[] { lane })))
        {
            return;
        }
        TempVariableNode first = ((TempAssignmentNode)lanes[0]).TempVariable;
        for (int i = 0; i < lanes.Length; i++)
        {
            TempVariableNode variable = ((TempAssignmentNode)lanes[i]).TempVariable;
            variable.DeclarationIndex = first.DeclarationIndex;
            variable.ComponentIndex = i;
            variable.VariableSize = lanes.Length;
        }
    }

    // Dot products that are rows of one matrix, in row register order.
    private TempVariableNode[] InMatrixRowOrder(
        TempVariableNode[] variables, Dictionary<TempVariableNode, HlslTreeNode[]> scalars)
    {
        MatrixMultiplicationGrouper matrices = _grouper.MatrixMultiplicationGrouper;
        var rows = new List<(TempVariableNode Variable, int Register)>();
        foreach (TempVariableNode variable in variables)
        {
            if (((TempAssignmentNode)scalars[variable][0]).Value is not DotProductOperation dot
                || !variables.All(other => ReferenceEquals(other, variable)
                    || (((TempAssignmentNode)scalars[other][0]).Value is DotProductOperation otherDot
                        && matrices.AreRowsOfOneMatrix(dot, otherDot)))
                || matrices.MatrixRowRegister(dot) is not int register)
            {
                return variables;
            }
            rows.Add((variable, register));
        }
        return [.. rows.OrderBy(r => r.Register).Select(r => r.Variable)];
    }

    /// <summary>
    /// Drops a name whose every lane is another name's lane: `float2 t5 = t4.xz;`
    /// where the pair was named first, read by two mads, and the whole vector
    /// after it, for a third reader. Its readers read the whole one's lanes,
    /// which rejoin: `float3(t5.x, t4.y, t5.y)` is `t4` again.
    /// </summary>
    private static bool FoldLaneAliases(List<HlslTreeNode[]> assignments, IList<HlslTreeNode[]> registerGroups)
    {
        bool folded = false;
        var assigned = HlslTreeNode.NewNodeSet();
        foreach (HlslTreeNode[] group in assignments)
        {
            foreach (TempAssignmentNode assignment in group.OfType<TempAssignmentNode>())
            {
                assigned.Add(assignment.TempVariable);
            }
        }
        foreach (HlslTreeNode[] group in assignments.ToList())
        {
            if (group.Length == 0
                || !group.All(node => node is TempAssignmentNode { Value: TempVariableNode lane }
                    && assigned.Contains(lane) && !group.Any(other => ReferenceEquals(((TempAssignmentNode)other).TempVariable, lane))))
            {
                continue;
            }
            var replacements = new Dictionary<HlslTreeNode, HlslTreeNode>(ReferenceEqualityComparer.Instance);
            foreach (TempAssignmentNode assignment in group.Cast<TempAssignmentNode>())
            {
                TempVariableNode alias = assignment.TempVariable;
                HlslTreeNode lane = assignment.Value;
                lane.Outputs.Remove(assignment);
                foreach (HlslTreeNode reader in alias.Outputs.ToList())
                {
                    for (int i = 0; i < reader.Inputs.Count; i++)
                    {
                        if (ReferenceEquals(reader.Inputs[i], alias))
                        {
                            reader.Inputs[i] = lane;
                            lane.Outputs.Add(reader);
                        }
                    }
                }
                alias.Outputs.Clear();
                replacements[alias] = lane;
            }
            for (int g = 0; g < registerGroups.Count; g++)
            {
                registerGroups[g] = [.. registerGroups[g].Select(root =>
                    replacements.TryGetValue(root, out HlslTreeNode lane) ? lane : root)];
            }
            assignments.Remove(group);
            folded = true;
        }
        return folded;
    }

    /// <summary>
    /// Drops a register's variable whose every lane is a name hoisted for its
    /// statement: `float3 t0 = t2.xyz;` beside `float4 t2 = t1 / t1.w;`, which a
    /// reader needed whole. Its readers, later statements' too, read the name's
    /// lanes, which rejoin: `float4(t0, t2.w)` is `t2`. Only at the function's top
    /// level, where the name is in scope for all of them, and for a variable
    /// written only here, by no loop.
    /// </summary>
    private int? FoldStatementAliases(List<HlslTreeNode[]> assignments, IList<HlslTreeNode[]> registerGroups)
    {
        int? freed = null;
        var assigned = HlslTreeNode.NewNodeSet();
        foreach (TempAssignmentNode assignment in assignments.SelectMany(g => g).OfType<TempAssignmentNode>())
        {
            assigned.Add(assignment.TempVariable);
        }
        // A store or test holds what it reads outside the graph: one the variable
        // cannot be taken out of keeps it.
        var heldUnnamed = HlslTreeNode.NewNodeSet();
        new StatementVisitor(_functionStatements).Visit(statement =>
        {
            foreach (HeldSlot slot in statement.HeldSlots.Where(slot => !slot.IsNamed))
            {
                heldUnnamed.UnionWith(slot.Nodes);
            }
        });
        for (int g = registerGroups.Count - 1; g >= 0; g--)
        {
            HlslTreeNode[] group = registerGroups[g];
            // A reassignment counts where it is the variable's only assignment: the
            // finalizer marks one so, and the writer declares it when it writes it.
            HlslTreeNode[] aliases = [.. group.Where(node => node is TempAssignmentNode { Value: TempVariableNode lane } assignment
                && (!assignment.IsReassignment || ReferenceEquals(SingleAssignedValue(assignment.TempVariable), lane))
                && assigned.Contains(lane)
                && !heldUnnamed.Contains(assignment.TempVariable)
                && lane.TypeName == assignment.TempVariable.TypeName
                && assignment.TempVariable.WritingInstructions.Count == 1
                && assignment.OldValueReaders.Count == 0
                && !assignment.TempVariable.Outputs.Any(reader => reader is PhiNode))];
            // Some of a register's lanes only where other instructions wrote the rest
            // (a projection's depth beside the uv made from it): its readers read the
            // name, so nothing reads those lanes of the register.
            if (aliases.Length == 0
                || aliases.Length != group.Length
                    && group.Except(aliases).Any(node => node is not TempAssignmentNode other
                        || aliases.Any(alias => ((TempAssignmentNode)alias).TempVariable.WritingInstructions
                            .Overlaps(other.TempVariable.WritingInstructions))))
            {
                continue;
            }
            foreach (TempAssignmentNode assignment in aliases.Cast<TempAssignmentNode>())
            {
                TempVariableNode alias = assignment.TempVariable;
                HlslTreeNode lane = assignment.Value;
                lane.Outputs.Remove(assignment);
                foreach (HlslTreeNode reader in alias.Outputs.ToList())
                {
                    for (int i = 0; i < reader.Inputs.Count; i++)
                    {
                        if (ReferenceEquals(reader.Inputs[i], alias))
                        {
                            reader.Inputs[i] = lane;
                            lane.Outputs.Add(reader);
                        }
                    }
                }
                alias.Outputs.Clear();
                // Later statements hold it too, not as graph readers: an Append's
                // element read the folded `t2` that no longer had a declaration.
                new StatementVisitor(_functionStatements).Visit(statement =>
                {
                    statement.ReplaceHeldNode(alias, lane);
                    // Or inside what they hold: a mad the template matcher took as an
                    // add still reads the variable, but no longer as its reader, and a
                    // later store reduces it again (`particlesOut[t2] = float4(dt *
                    // gravity + t3, t1)` with t3 declared nowhere).
                    foreach (HlslTreeNode node in Reachable(statement.HeldNodes.Where(held => held != null)).ToList())
                    {
                        for (int i = 0; i < node.Inputs.Count; i++)
                        {
                            if (ReferenceEquals(node.Inputs[i], alias))
                            {
                                node.Inputs[i] = lane;
                                lane.Outputs.Add(node);
                            }
                        }
                    }
                    foreach (var map in new[] { statement.Inputs, statement.Outputs })
                    {
                        foreach (RegisterComponentKey key in map.Where(e => ReferenceEquals(e.Value, alias))
                            .Select(e => e.Key).ToList())
                        {
                            map[key] = lane;
                        }
                    }
                });
                if (alias.DeclarationIndex is int index)
                {
                    freed = Math.Min(freed ?? index, index);
                }
            }
            if (aliases.Length == group.Length)
            {
                registerGroups.RemoveAt(g);
            }
            else
            {
                registerGroups[g] = [.. group.Except(aliases)];
            }
        }
        return freed;
    }

    /// <summary>
    /// Merges scalars only ever read together, in one order and more than once, into
    /// one vector variable. Decided from the compiled text, not the graph.
    /// </summary>
    private bool MergeVectorReads(
        List<HlslTreeNode[]> assignments, List<(HlslTreeNode[] Nodes, string Text)> recording)
    {
        if (recording == null)
        {
            return false;
        }
        var scalars = new Dictionary<TempVariableNode, HlslTreeNode[]>(ReferenceEqualityComparer.Instance);
        foreach (HlslTreeNode[] group in assignments)
        {
            if (group.Length == 1 && group[0] is TempAssignmentNode assignment
                && assignment.TempVariable.VariableSize == 1)
            {
                scalars[assignment.TempVariable] = group;
            }
        }
        if (scalars.Count < 2)
        {
            return false;
        }

        // Count every read of each scalar, and every 2-4 scalar run read as a vector.
        var reads = new Dictionary<TempVariableNode, List<NodeList>>(ReferenceEqualityComparer.Instance);
        var runs = new Dictionary<NodeList, int>();
        foreach ((HlslTreeNode[] nodes, _) in recording)
        {
            if (!nodes.Any(n => n is TempVariableNode v && scalars.ContainsKey(v)))
            {
                continue;
            }
            var list = new NodeList(nodes);
            foreach (TempVariableNode variable in nodes.OfType<TempVariableNode>().Where(scalars.ContainsKey))
            {
                if (!reads.TryGetValue(variable, out List<NodeList> variableReads))
                {
                    reads[variable] = variableReads = [];
                }
                variableReads.Add(list);
            }
            if (nodes.Length is >= 2 and <= 4
                && nodes.All(n => n is TempVariableNode v && scalars.ContainsKey(v))
                && nodes.Distinct(ReferenceEqualityComparer.Instance).Count() == nodes.Length)
            {
                runs[list] = runs.GetValueOrDefault(list) + 1;
            }
        }

        var merged = HlslTreeNode.NewNodeSet();
        foreach ((NodeList run, int count) in runs
            .Where(r => r.Value > 1)
            .OrderByDescending(r => r.Value * r.Key.Nodes.Length))
        {
            TempVariableNode[] variables = [.. run.Nodes.Cast<TempVariableNode>()];
            // Read only as this run, unmerged, and typed alike to share a declaration.
            // Each run read also records one lone read per component.
            if (variables.Any(merged.Contains)
                || variables.Any(v => reads[v].Any(read => !read.Equals(run) && read.Nodes.Length != 1)
                    || reads[v].Count(read => read.Nodes.Length == 1) != count)
                || variables.Any(v => v.IsInteger != variables[0].IsInteger
                    || v.IsBits != variables[0].IsBits || v.IsUnsigned != variables[0].IsUnsigned
                    || v.IsBool != variables[0].IsBool))
            {
                continue;
            }
            // Matrix rows in matrix order, so the dots regroup into one mul.
            variables = InMatrixRowOrder(variables, scalars);
            var group = new HlslTreeNode[variables.Length];
            for (int i = 0; i < variables.Length; i++)
            {
                group[i] = scalars[variables[i]][0];
                assignments.Remove(scalars[variables[i]]);
                variables[i].DeclarationIndex = variables[0].DeclarationIndex;
                variables[i].ComponentIndex = i;
                variables[i].VariableSize = variables.Length;
                merged.Add(variables[i]);
            }
            assignments.Add(group);
        }
        return merged.Count != 0;
    }

    // Closes the numbering gaps merging leaves, and resets the counter.
    private static int? FirstNumber(List<HlslTreeNode[]> assignments)
    {
        return assignments.SelectMany(group => group).OfType<TempAssignmentNode>()
            .Select(assignment => assignment.TempVariable.DeclarationIndex).Min();
    }

    private void CloseUpNumbering(List<HlslTreeNode[]> assignments, int? start = null)
    {
        List<TempVariableNode> variables = [.. assignments
            .SelectMany(group => group)
            .OfType<TempAssignmentNode>()
            .Select(assignment => assignment.TempVariable)];
        List<int> used = [.. variables.Select(v => v.DeclarationIndex.Value).Distinct().OrderBy(i => i)];
        if (used.Count == 0)
        {
            return;
        }
        int first = Math.Min(start ?? used[0], used[0]);
        var renumbered = used.Select((index, i) => (index, i)).ToDictionary(p => p.index, p => first + p.i);
        foreach (TempVariableNode variable in variables)
        {
            variable.DeclarationIndex = renumbered[variable.DeclarationIndex.Value];
        }
        _compiler.NextTempVariableIndex = first + used.Count;
    }

    /// <summary>
    /// Compiles the groups' values (not assignments) and discards the text, keeping
    /// the measurement. Also numbers the variables; see
    /// <see cref="NodeCompiler.MeasureAndNumber"/>.
    /// </summary>
    private CompileMeasurement MeasureAndNumber(IEnumerable<HlslTreeNode[]> groups)
    {
        return _compiler.MeasureAndNumber(Values(groups));
    }

    private static IEnumerable<IEnumerable<HlslTreeNode>> Values(
        IEnumerable<HlslTreeNode[]> groups)
    {
        return groups.Select(group => group.Select(root =>
            root is TempAssignmentNode assignment ? assignment.Value : root));
    }

    // Repeated text needed before naming: about the cost of a declaration line.
    private const int RepeatedTextBudget = 24;

    // The final recording of NameRepeatedText, for MergeVectorReads.
    private List<(HlslTreeNode[] Nodes, string Text)> _lastRecording;

    /// <summary>
    /// The lanes of one instruction dividing the other rows of a mul by its w row,
    /// fxc's `div r0.xyz, r0.xyz, r0.www`: named with the mul, the quotient is
    /// `t0.xyz / t0.w` once, as written, not a divide per reader.
    /// </summary>
    private static List<DivisionOperation> DividedByW(MatrixMultiplyOutputNode[] lanes)
    {
        if (lanes is not { Length: 4 })
        {
            return null;
        }
        HlslTreeNode w = lanes[3];
        // w / w too, where the instruction divided all four (`div r0, r0, r0.www`):
        // the quotient is the whole projection's, `float4 t1 = t0 / t0.w`.
        List<DivisionOperation> divides = [.. lanes
            .SelectMany(row => row.Outputs.OfType<DivisionOperation>()
                .Where(divide => ReferenceEquals(divide.Dividend, row) && ReferenceEquals(divide.Divisor, w)))
            .Distinct()];
        return divides.Count >= 2 && divides[0].SourceInstruction != 0
            && divides.All(divide => divide.SourceInstruction == divides[0].SourceInstruction)
            && divides.Select(divide => divide.Dividend).Distinct().Count() == divides.Count
            ? [.. divides.OrderBy(divide => Array.IndexOf(lanes, divide.Dividend))]
            : null;
    }

    /// <summary>
    /// The lanes of the one instruction dividing a named projection by its w, fxc's
    /// `div r0.xyz, r0.xyz, r0.www`, to name next: `t0.xyz / t0.w` once, as written,
    /// not a divide per reader (one instruction more in cascaded_shadows).
    /// </summary>
    private static HlslTreeNode[] DivideToNameAfter(HlslTreeNode[] candidate, HashSet<HlslTreeNode> reachable,
        HashSet<HlslTreeNode> roots, ISet<HlslTreeNode> named)
    {
        if (candidate.Length != 4 || candidate[3] is not MatrixMultiplyOutputNode w
            || w.Lanes() is not MatrixMultiplyOutputNode[] lanes
            || !candidate.SequenceEqual(lanes, ReferenceEqualityComparer.Instance)
            || DividedByW(lanes) is not List<DivisionOperation> divides
            || divides.Any(divide => !reachable.Contains(divide) || roots.Contains(divide)
                || named.Contains(divide) || !IsNameable(divide)
                // A statement's own assignment of a lane (the depth a later
                // statement compares) is no name: it reads the quotient's lane.
                || divide.Outputs.Any(reader => reader is TempAssignmentNode && !roots.Contains(reader))))
        {
            return null;
        }
        return [.. divides];
    }

    /// <summary>
    /// Whether the candidate reads the new value of a variable this statement
    /// reassigns: read by a group written after the reassignment. A name sorts
    /// ahead of a reassignment, where the variable still holds its old value -
    /// `t3 = tex(a[t2.x]); t2.x = i;` - and a read of the new value cannot be told
    /// from a read of the old. Left in its group, it is read after the assignment.
    /// </summary>
    /// <summary>
    /// A vector whose length is taken and which is divided by that length, the
    /// distance and direction to a light: named however short, as the source had
    /// it, not `length(lightPos - p)` and then `(lightPos - p) / t0`.
    /// </summary>
    /// <summary>
    /// A value multiplied by itself, `att * att`: written out twice it reads as two
    /// computations that happen to match, not one squared.
    /// </summary>
    private static bool IsSquared(HlslTreeNode[] lanes)
    {
        return lanes.All(lane => lane is Operation
            && lane.Outputs.OfType<MultiplyOperation>().Any(multiply =>
                ReferenceEquals(multiply.Factor1, lane) && ReferenceEquals(multiply.Factor2, lane)));
    }

    private static bool IsDividedByOwnLength(HlslTreeNode[] lanes)
    {
        if (lanes.Length < 2)
        {
            return false;
        }
        foreach (LengthOperation length in lanes[0].Outputs.OfType<GroupNode>()
            .SelectMany(group => group.Outputs.OfType<LengthOperation>()))
        {
            if (!length.X.Inputs.SequenceEqual(lanes, ReferenceEqualityComparer.Instance))
            {
                continue;
            }
            HashSet<HlslTreeNode> divisors = HlslTreeNode.NewNodeSet();
            divisors.Add(length);
            foreach (TempAssignmentNode assignment in length.Outputs.OfType<TempAssignmentNode>())
            {
                divisors.Add(assignment.TempVariable);
            }
            if (lanes.All(lane => lane.Outputs.OfType<DivisionOperation>()
                .Any(divide => ReferenceEquals(divide.Dividend, lane) && divisors.Contains(divide.Divisor))))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Dots of several vectors with one other, in consecutive instructions writing
    /// lanes of a register: a world matrix passed as instance rows, `dp4 r1.x, v2,
    /// r0` to `r1.z, v4`, read by each dp4 of the view projection. Named one by one
    /// they were `dot(i.world, v)`, `dot(i.world1, v)` and `dot(i.world2, v)`;
    /// named together they compile as `mul(float3x4(i.world, i.world1, i.world2), v)`.
    /// </summary>
    private static HlslTreeNode[] DotsReadTogether(HlslTreeNode node, HashSet<HlslTreeNode> reachable,
        HashSet<HlslTreeNode> roots, HashSet<HlslTreeNode> named)
    {
        if (node is not DotProductOperation { X: GroupNode row, Y: GroupNode vector } dot
            || row.Length < 2 || dot.SourceInstruction == 0
            // Against a constant it is a weighting, a luma, not a matrix row.
            || vector.Inputs.All(lane => lane is ConstantNode))
        {
            return null;
        }
        List<HlslTreeNode> dots = [.. reachable.OfType<DotProductOperation>()
            .Where(other => ReferenceEquals(other, dot)
                || other.X is GroupNode otherRow && otherRow.Length == row.Length
                    && other.Y is GroupNode otherVector
                    && (ReferenceEquals(otherVector, vector) || NodeGrouper.AreNodesEquivalent(otherVector.Inputs, vector.Inputs))
                    && !roots.Contains(other) && !named.Contains(other) && IsNameable(other)
                    && other.SourceInstruction != 0
                    && Math.Abs(other.SourceInstruction - dot.SourceInstruction) < 4)
            .OrderBy(other => other.SourceComponent)];
        List<int> instructions = [.. dots.Select(other => other.SourceInstruction).Order()];
        if (dots.Count is < 2 or > 4
            || dots.Select(other => other.SourceComponent).Distinct().Count() != dots.Count
            || instructions.Distinct().Count() != dots.Count
            || instructions[^1] - instructions[0] != dots.Count - 1)
        {
            return null;
        }
        return [.. dots];
    }

    private static bool ReadsOwnAssignment(HlslTreeNode[] candidate, IList<HlslTreeNode[]> registerGroups)
    {
        HashSet<HlslTreeNode> read = HlslTreeNode.NewNodeSet();
        foreach (HlslTreeNode node in Reachable(candidate))
        {
            read.Add(node);
        }
        for (int g = 0; g < registerGroups.Count; g++)
        {
            // A first assignment is sorted among the names by its number; a
            // reassignment keeps the number it had before the statement.
            foreach (TempAssignmentNode assignment in registerGroups[g].OfType<TempAssignmentNode>()
                .Where(assignment => assignment.IsReassignment))
            {
                if (!read.Contains(assignment.TempVariable) && !read.Contains(assignment))
                {
                    continue;
                }
                for (int later = g + 1; later < registerGroups.Count; later++)
                {
                    if (Reachable(registerGroups[later]).Any(node => candidate.Contains(node)))
                    {
                        return true;
                    }
                }
            }
        }
        return false;
    }

    /// <summary>
    /// A read that is only an index, written more than once, however short: the
    /// source named `uint b = i.joints[j];` once and read `sk.joints[b]` for each
    /// member, not `sk.joints[i.joints[j]]` at every read. The index may be scaled
    /// to an address on the way (`ishl` by a struct's size).
    /// </summary>
    private static bool IsComputedIndex(HlslTreeNode[] nodes)
    {
        return nodes is [HlslTreeNode node]
            && node is RelativeAddressNode or LoadStructuredNode or ResourceLoadNode or IndexableTempLoadNode
                or VectorComponentNode
            && IsOnlyAnIndex(node, 2);
    }

    private static bool IsOnlyAnIndex(HlslTreeNode node, int depth)
    {
        return node.Outputs.Count != 0 && node.Outputs.All(reader =>
            reader is RelativeAddressNode relative && ReferenceEquals(relative.Index, node)
            || reader is IndexedResourceNode indexed && ReferenceEquals(indexed.Index, node)
            || reader is LoadStructuredNode load && ReferenceEquals(load.Address, node)
            || depth > 0 && reader is ShiftLeftOperation or MultiplyOperation or AddOperation
                && reader.Inputs.Count(input => input is ConstantNode) == 1
                && IsOnlyAnIndex(reader, depth - 1));
    }

    /// <summary>
    /// Names expressions the statement's text repeats, one at a time, recompiling
    /// after each. Measured on text because grouping changes what is written.
    /// A measurement of these groups already made stands for the first compile.
    /// </summary>
    private List<HlslTreeNode[]> NameRepeatedText(
        IList<HlslTreeNode[]> registerGroups, List<HlslTreeNode[]> named, HashSet<HlslTreeNode> roots,
        CompileMeasurement measured)
    {
        var assignments = new List<HlslTreeNode[]>();
        // A projection's divide by w, named right after the projection.
        HlslTreeNode[] pendingDivide = null;
        while (true)
        {
            IEnumerable<HlslTreeNode[]> groups = registerGroups.Concat(named).Concat(assignments);
            CompileMeasurement measurement = measured ?? MeasureAndNumber(groups);
            measured = null;
            List<(HlslTreeNode[] Nodes, string Text)> recording = measurement.Recording;
            HashSet<HlslTreeNode> grouped = measurement.Grouped;
            List<HlslTreeNode[]> groupMatches = measurement.GroupMatches;

            // A repeat is the same nodes, up to equal constants (templates build one per match).
            HlslTreeNode[] candidate = recording
                .GroupBy(r => new NodeList(Broadcast(r.Nodes)))
                // A load fxc made twice, whose twin writes the same text, is left
                // for TextRepeats to name with it: named alone first, it became
                // `uint t7 = t5;` once its twin took the name.
                .Where(g => !(g.Key.Nodes.All(node => node is LoadStructuredNode)
                    && recording.Any(r => r.Text == g.First().Text
                        && !new NodeList(Broadcast(r.Nodes)).Equals(g.Key))))
                .Select(g => (g.Key.Nodes, Repeated: (g.Count() - 1) * g.First().Text.Length))
                .Where(r => r.Repeated >= RepeatedTextBudget
                    || r.Repeated > 0 && (IsDividedByOwnLength(r.Nodes) || IsSquared(r.Nodes) || IsComputedIndex(r.Nodes)))
                .Where(r => r.Nodes.All(n => IsNameable(n) && !roots.Contains(n) && !grouped.Contains(n)))
                .Where(r => r.Nodes.Any(n => n is not ConstantNode))
                .Where(r => r.Nodes.Distinct(ReferenceEqualityComparer.Instance).Count() == r.Nodes.Length)
                .OrderByDescending(r => r.Repeated)
                .Select(r => r.Nodes)
                .FirstOrDefault();
            // Only this statement's readers get the variable; the graph is shared.
            HashSet<HlslTreeNode> readers = HlslTreeNode.NewNodeSet();
            foreach (HlslTreeNode node in Reachable(groups.SelectMany(g => g)))
            {
                readers.Add(node);
            }

            // The fallbacks run only when no node-identical repeat is left, so naming
            // an inner node never preempts naming the nest around it.
            // A fetch losing its half cast is named whole before SplitRead names
            // the one lane read here.
            List<HlslTreeNode[]> occurrences = pendingDivide != null
                ? [pendingDivide]
                : RootWrittenAgain(registerGroups, recording) is HlslTreeNode[] root
                ? [root]
                : candidate != null
                ? [candidate]
                : TextRepeats(recording, grouped, roots)
                    ?? RootOfSeveralRegisters(registerGroups, recording)
                    ?? RootReadAgain(registerGroups, recording, named.Concat(assignments).ToList())
                    ?? LaneWrittenInsideOthers(registerGroups, recording)
                    ?? LanesWrittenInsideOthers(registerGroups, recording)
                    ?? DroppedHalfCast(readers, roots, named.Concat(assignments), recording)
                    ?? SplitRead(readers, grouped, roots, measurement)
                    ?? SharedRoots(registerGroups, readers, recording, groupMatches)
                    ?? SharedInstruction(readers, recording, roots)
                    ?? ScatteredInstruction(readers, recording, roots)
                    ?? LoadWrittenApart(readers, recording, grouped, roots)
                    ?? ProductWrittenApart(readers, recording, grouped, roots)
                    ?? LaneBesideItsVector(recording, grouped, roots)
                    ?? SharedWithLaterStatements(recording, grouped, roots)
                    ?? PackedDerivatives(readers, roots, named.Concat(assignments))
                    ?? DroppedHalfCast(readers, roots, named.Concat(assignments));
            if (occurrences == null)
            {
                _lastRecording = recording;
                return assignments;
            }
            // A literal lane stays where it is read: `int2 t1 = 2 * id.xy` read as
            // `int3(t1, 0)`, not `int3 t1 = int3(2 * id.xy, 0)` read as `t1.xy`.
            if (occurrences.Any(o => o.Length > 1 && o.Any(n => n is ConstantNode) && !o.All(n => n is ConstantNode)))
            {
                occurrences = [.. occurrences.Select(o => o.All(n => n is ConstantNode) ? o : o.Where(n => n is not ConstantNode).ToArray())];
            }
            candidate = occurrences[0];

            // A load fxc made twice, once as a lane of a wider read whose other lanes
            // are read too, is named as that read, and the other loads read its lane:
            // named alone first, the wider read took the lane and left `double t1 =
            // t0.y;`.
            List<(HlslTreeNode Node, HlslTreeNode Lane)> aliases = [];
            if (occurrences.Count > 1 && occurrences.All(o => o.Length == 1 && o[0] is LoadStructuredNode))
            {
                foreach (HlslTreeNode[] occurrence in occurrences)
                {
                    HlslTreeNode[] widened = WithSiblingComponents(occurrence, readers, roots);
                    if (widened.Length > 1)
                    {
                        aliases = [.. occurrences.Where(o => !ReferenceEquals(o, occurrence))
                            .Select(o => (o[0], occurrence[0]))];
                        occurrences = [widened];
                        break;
                    }
                }
            }

            // Widen to sibling components only for a single occurrence.
            if (occurrences.Count == 1)
            {
                candidate = WithSiblingComponents(candidate, readers, roots);
                occurrences = [candidate];
            }
            occurrences = InWrittenOrder(occurrences);
            candidate = occurrences[0];
            pendingDivide = occurrences.Count == 1 && pendingDivide == null
                ? DivideToNameAfter(candidate, readers, roots, HlslTreeNode.NewNodeSet())
                : null;
            // Rewiring a shared reader would leak the name into a later statement
            // outside its scope (e.g. the other branch of an if); stop instead.
            if (ReadersOutOfScope([.. occurrences, .. aliases.Select(alias => new[] { alias.Node })])
                || ReadsOwnAssignment(candidate, registerGroups))
            {
                _lastRecording = recording;
                return assignments;
            }
            TempVariableNode[] variables = CreateTempVariables(candidate);
            foreach (HlslTreeNode[] occurrence in occurrences)
            {
                for (int i = 0; i < candidate.Length; i++)
                {
                    if (occurrence[i] is not ConstantNode)
                    {
                        Rewire(occurrence[i], variables[i], ReadersHereAndAfter(occurrence[i], readers));
                    }
                }
            }
            // A root among the lanes (a sample's or a load's lane written as it is)
            // is the variable's lane in its statement.
            for (int i = 0; i < candidate.Length; i++)
            {
                if (candidate[i] is TextureLoadOutputNode or LoadStructuredNode or DotProductOperation
                    && roots.Contains(candidate[i]))
                {
                    HlslTreeNode lane = candidate[i];
                    ReplaceRoot(registerGroups, lane, variables[i]);
                    roots.Remove(lane);
                }
            }
            foreach ((HlslTreeNode node, HlslTreeNode lane) in aliases)
            {
                TempVariableNode variable = variables[Array.IndexOf(candidate, lane)];
                Rewire(node, variable, readers);
                for (int g = 0; g < registerGroups.Count; g++)
                {
                    registerGroups[g] = [.. registerGroups[g].Select(root => ReferenceEquals(root, node) ? variable : root)];
                }
            }
            // Equal constants read alongside the variable's other components are
            // rewired too, including ones never compiled (other dots of a mul).
            int[] valuePositions = [.. Enumerable.Range(0, candidate.Length).Where(i => candidate[i] is not ConstantNode)];
            // With no other component, nothing is read alongside: every equal constant
            // would be taken, a float 2 of `x + x` among a register's integer indices.
            for (int i = 0; i < candidate.Length && valuePositions.Length != 0; i++)
            {
                if (candidate[i] is not ConstantNode constant)
                {
                    continue;
                }
                foreach (ConstantNode twin in readers.OfType<ConstantNode>().Where(c => SameValue(c, constant)).ToList())
                {
                    HashSet<HlslTreeNode> alongside = HlslTreeNode.NewNodeSet();
                    foreach (HlslTreeNode reader in twin.Outputs)
                    {
                        if (readers.Contains(reader)
                            && valuePositions.All(j => reader.Inputs.Any(input => ReferenceEquals(input, variables[j]))))
                        {
                            alongside.Add(reader);
                        }
                    }
                    Rewire(twin, variables[i], alongside);
                }
            }
            // A named register value is repointed in its group; Rewire only moves
            // graph readers, and a register root has none. A lane named with
            // others (DroppedHalfCast's) is repointed on its own.
            for (int i = 0; i < registerGroups.Count; i++)
            {
                if (registerGroups[i].Length == candidate.Length
                    && registerGroups[i].Zip(candidate).All(pair =>
                        ReferenceEquals(pair.First, pair.Second)))
                {
                    registerGroups[i] = [.. variables];
                    continue;
                }
                registerGroups[i] = [.. registerGroups[i].Select(root =>
                    Array.FindIndex(candidate, node => ReferenceEquals(node, root) && node is not ConstantNode) is int lane and >= 0
                        ? variables[lane]
                        : root)];
            }
            assignments.Add([.. candidate.Select((node, i) => (HlslTreeNode)new TempAssignmentNode(variables[i], node))]);
        }
    }

    /// <summary>
    /// One structured read whose lanes fxc loaded swapped (`ld_structured r2, ...,
    /// t0.xzyw`) is named in the element's order, so the variable is the member
    /// itself and its reads lose the swizzle: `t1 = world[1]`, not `world[1].xzyw`
    /// read as `t1.xzyw`.
    /// </summary>
    private static HlslTreeNode[] InLoadOrder(HlslTreeNode[] candidate)
    {
        if (candidate.Length < 2
            || !candidate.All(node => node is LoadStructuredNode { IsRaw: false, Value: IHasComponentIndex }))
        {
            return candidate;
        }
        LoadStructuredNode[] loads = [.. candidate.Cast<LoadStructuredNode>()];
        int[] lanes = [.. loads.Select(load => ((IHasComponentIndex)load.Value).ComponentIndex)];
        if (lanes.Distinct().Count() != lanes.Length
            || lanes.Zip(lanes.Skip(1)).All(pair => pair.First < pair.Second)
            || loads.Any(load => !ReferenceEquals(load.Address, loads[0].Address)
                || load.ElementByteOffset != loads[0].ElementByteOffset))
        {
            return candidate;
        }
        return [.. candidate.OrderBy(node => ((IHasComponentIndex)((LoadStructuredNode)node).Value).ComponentIndex)];
    }

    /// <summary>
    /// The readers of a value named here that get the variable: this statement's,
    /// and those of the statements after it, which ReadersOutOfScope has seen
    /// are all in the name's scope. A later store would otherwise write the value
    /// out again beside its name (`t2 = sel; ... -min(x, sel)`). Not a loop
    /// header's join, which reads it from before.
    /// </summary>
    private HashSet<HlslTreeNode> ReadersHereAndAfter(HlslTreeNode node, HashSet<HlslTreeNode> readers)
    {
        if (_currentStatement == null)
        {
            return readers;
        }
        HashSet<HlslTreeNode> among = HlslTreeNode.NewNodeSet();
        among.UnionWith(readers);
        foreach (HlslTreeNode reader in node.Outputs)
        {
            if (reader is not PhiNode { IsLoopHeader: true })
            {
                among.Add(reader);
            }
        }
        return among;
    }

    /// <summary>
    /// Whether a later-written statement outside the name's scope (e.g. a sibling
    /// branch) holds one of the nodes about to be named, or a reader of one.
    /// </summary>
    private bool ReadersOutOfScope(List<HlslTreeNode[]> occurrences)
    {
        if (_currentStatement == null)
        {
            return false;
        }
        var watched = HlslTreeNode.NewNodeSet();
        var stack = new Stack<HlslTreeNode>();
        foreach (HlslTreeNode[] occurrence in occurrences)
        {
            foreach (HlslTreeNode node in occurrence)
            {
                stack.Push(node);
            }
        }
        while (stack.Count != 0)
        {
            HlslTreeNode node = stack.Pop();
            if (!watched.Add(node))
            {
                continue;
            }
            foreach (HlslTreeNode reader in node.Outputs)
            {
                stack.Push(reader);
            }
        }
        // Statements in writing order, each before what it nests.
        var order = new List<IStatement>();
        void Walk(IList<IStatement> body)
        {
            foreach (IStatement statement in body)
            {
                order.Add(statement);
                if (statement is IfStatement i)
                {
                    Walk(i.TrueBody);
                    if (i.FalseBody != null)
                    {
                        Walk(i.FalseBody);
                    }
                }
                else if (statement is LoopStatement l)
                {
                    Walk(l.Body);
                }
                else if (statement is SwitchStatement s)
                {
                    foreach (SwitchCase c in s.Cases)
                    {
                        Walk(c.Body);
                    }
                }
            }
        }
        Walk(_functionStatements);
        int here = order.FindIndex(s => ReferenceEquals(s, _currentStatement));
        HashSet<IStatement> inside = new(ReferenceEqualityComparer.Instance);
        new StatementVisitor([_currentStatement]).Visit(statement => inside.Add(statement));
        bool outOfScope = false;
        for (int k = here + 1; k < order.Count && !outOfScope; k++)
        {
            IStatement later = order[k];
            if (inside.Contains(later) || IsInScopeAfter(_currentStatement, later))
            {
                continue;
            }
            foreach (HlslTreeNode held in later.Inputs.Values.Concat(later.Outputs.Values))
            {
                if (watched.Contains(held))
                {
                    outOfScope = true;
                    break;
                }
            }
        }
        return outOfScope;
    }

    /// <summary>
    /// Widens a candidate with the other components of its instruction that this
    /// statement reads and that group with it, so e.g. a sample is named once.
    /// </summary>
    private HlslTreeNode[] WithSiblingComponents(
        HlslTreeNode[] candidate, HashSet<HlslTreeNode> readers, HashSet<HlslTreeNode> roots)
    {
        if (candidate.Length == 0 || candidate[0] is ConstantNode)
        {
            return candidate;
        }
        if (WithSiblingRows(candidate, readers, roots) is HlslTreeNode[] rows)
        {
            return rows;
        }
        // A projection's z nothing reads (IdiomRecovery's projection without z)
        // goes in too: `float4 t0 = mul(v, M);` read as `t0.xy / t0.w`.
        if (candidate[0] is MatrixMultiplyOutputNode lane && lane.Lanes() is MatrixMultiplyOutputNode[] lanes
            && candidate.All(node => lanes.Contains(node, ReferenceEqualityComparer.Instance))
            && lanes.Any(other => other.Outputs.Count == 0)
            && lanes.All(other => candidate.Contains(other, ReferenceEqualityComparer.Instance) || other.Outputs.Count == 0
                || readers.Contains(other) && !roots.Contains(other)))
        {
            return [.. lanes];
        }
        if (candidate[0] is Operation)
        {
            return WithSiblingOperations(candidate, readers, roots);
        }
        if (candidate[0] is not IHasComponentIndex
            || candidate[0].Inputs.Count == 0)
        {
            return candidate;
        }

        var components = new List<HlslTreeNode>(candidate);
        var indices = new HashSet<int>(candidate.OfType<IHasComponentIndex>().Select(c => c.ComponentIndex));
        if (indices.Count != candidate.Length)
        {
            return candidate;
        }
        // No component may be built on, or underneath, the candidate.
        HashSet<HlslTreeNode> within = HlslTreeNode.NewNodeSet();
        foreach (HlslTreeNode root in candidate)
        {
            foreach (HlslTreeNode node in Reachable([root]))
            {
                within.Add(node);
            }
        }
        // A typed load's lanes each read their own copy of the resource operand:
        // their one instruction is what makes them siblings.
        IEnumerable<HlslTreeNode> siblings = candidate[0] is ResourceLoadNode
            ? candidate[0].Inputs[0].Outputs.Concat(readers.Where(node => node is ResourceLoadNode
                && HlslTreeNode.IsSameInstruction(node, candidate[0])))
                .Distinct(ReferenceEqualityComparer.Instance).Cast<HlslTreeNode>()
            : candidate[0].Inputs[0].Outputs;
        foreach (HlslTreeNode sibling in siblings.ToList())
        {
            if (sibling is not IHasComponentIndex component
                || sibling.GetType() != candidate[0].GetType()
                || indices.Contains(component.ComponentIndex)
                || !readers.Contains(sibling)
                    && !(sibling is TextureLoadOutputNode && WrittenToAnOutputHere(sibling))
                // A sample's lane a statement writes as it is goes in too: the
                // statement reads the name (`float4(lerp(t4, l, s), t4.w)`, not a
                // second `tex2D(scene, uv).w`).
                || roots.Contains(sibling) && sibling is not TextureLoadOutputNode
                || within.Contains(sibling)
                || candidate.Any(c => Reachable([sibling]).Contains(c))
                || !_templateMatcher.CanGroupComponents(sibling, candidate[0], false))
            {
                continue;
            }
            indices.Add(component.ComponentIndex);
            components.Add(sibling);
        }
        return components.Count == candidate.Length
            ? candidate
            : [.. components.OrderBy(c => ((IHasComponentIndex)c).ComponentIndex)];
    }

    /// <summary>
    /// Whether this statement writes the node to an output register as it is: a
    /// sample's alpha named for a clip takes the lanes the statement returns, so
    /// `o.sv_target = t0;`, not `float4(color.Sample(s, uv).xyz, t0)`. Not
    /// reduced here: reducing the mov drops it as a reader, and the name with it.
    /// </summary>
    private bool WrittenToAnOutputHere(HlslTreeNode node)
    {
        return _currentStatement is AssignmentStatement statement
            && statement.Outputs.Any(output => output.Key.RegisterKey.IsOutput
                && ReferenceEquals(output.Value is MoveOperation move ? move.Value : output.Value, node)
                && !(statement.Inputs.TryGetValue(output.Key, out HlslTreeNode input)
                    && ReferenceEquals(input, output.Value)));
    }

    /// <summary>
    /// Moves the rows of a matrix multiply that fxc kept in other registers into
    /// the group holding most of them, in row order: `dp4 r1.x .. r1.z` beside
    /// `dp4 r0.x` for w, kept for a later emit, is one `float4 t1 = mul(p, m);`,
    /// not four scalars put back together as `float4(t3, t4, t5, t1)`.
    /// </summary>
    private void GatherSiblingRows(List<HlslTreeNode[]> registerGroups)
    {
        MatrixMultiplicationGrouper matrices = _grouper.MatrixMultiplicationGrouper;
        static bool IsRow(HlslTreeNode root) => root is TempAssignmentNode { IsReassignment: false, Value: DotProductOperation };
        foreach (HlslTreeNode[] group in registerGroups.ToList())
        {
            int g = registerGroups.IndexOf(group);
            if (g < 0 || group.Length == 0 || !group.All(IsRow))
            {
                continue;
            }
            var first = (DotProductOperation)((TempAssignmentNode)group[0]).Value;
            if (!group.All(root => matrices.AreRowsOfOneMatrix(first, (DotProductOperation)((TempAssignmentNode)root).Value)))
            {
                continue;
            }
            var gathered = group.ToList();
            for (int o = 0; o < registerGroups.Count && gathered.Count < 4; o++)
            {
                if (o == g)
                {
                    continue;
                }
                List<HlslTreeNode> siblings = [.. registerGroups[o].Where(root => IsRow(root)
                    && matrices.AreRowsOfOneMatrix(first, (DotProductOperation)((TempAssignmentNode)root).Value))];
                if (siblings.Count == 0 || gathered.Count + siblings.Count > 4)
                {
                    continue;
                }
                gathered.AddRange(siblings);
                registerGroups[o] = [.. registerGroups[o].Where(root => !siblings.Contains(root))];
            }
            if (gathered.Count == group.Length)
            {
                continue;
            }
            registerGroups[g] = [.. gathered.OrderBy(root => matrices.MatrixRowRegister(
                (DotProductOperation)((TempAssignmentNode)root).Value) ?? int.MaxValue)];
        }
        registerGroups.RemoveAll(group => group.Length == 0);
    }

    /// <summary>
    /// Adds the other rows of a matrix multiply as lanes of a register assigned some
    /// of them, so a test over all rows reads one vector. Only where every reader of
    /// the added row is in this block from here on and the variable is assigned
    /// nowhere else.
    /// </summary>
    private void WidenWithSiblingRows(List<HlslTreeNode[]> registerGroups)
    {
        if (_currentStatement == null
            || FindPlace(_functionStatements, _currentStatement) is not (IList<IStatement> body, int index))
        {
            return;
        }
        // Collected only for a group of dot products: most statements have none.
        HashSet<HlslTreeNode> inScope = null;
        for (int g = 0; g < registerGroups.Count; g++)
        {
            HlslTreeNode[] group = registerGroups[g];
            if (group.Length < 2
                || !group.All(root => root is TempAssignmentNode { IsReassignment: false, Value: DotProductOperation }))
            {
                continue;
            }
            TempAssignmentNode[] assignments = [.. group.Cast<TempAssignmentNode>()];
            HlslTreeNode[] rows = [.. assignments.Select(assignment => assignment.Value)];
            inScope ??= ValuesOf(body.Skip(index));
            HashSet<HlslTreeNode> candidates = HlslTreeNode.NewNodeSet();
            foreach (HlslTreeNode node in inScope)
            {
                if (node is DotProductOperation && !rows.Contains(node, ReferenceEqualityComparer.Instance)
                    && !node.Outputs.Any(reader => reader is TempAssignmentNode)
                    && node.Outputs.All(inScope.Contains))
                {
                    candidates.Add(node);
                }
            }
            if (candidates.Count == 0
                || WithSiblingRows(rows, candidates, HlslTreeNode.NewNodeSet()) is not HlslTreeNode[] run
                || IsAssignedElsewhere(assignments))
            {
                continue;
            }
            TempVariableNode first = assignments[0].TempVariable;
            var widened = new List<HlslTreeNode>();
            foreach (HlslTreeNode row in run)
            {
                int existing = Array.FindIndex(rows, r => ReferenceEquals(r, row));
                if (existing >= 0)
                {
                    widened.Add(assignments[existing]);
                    continue;
                }
                var lane = new TempVariableNode
                {
                    IsInteger = first.IsInteger,
                    IsUnsigned = first.IsUnsigned,
                    IsBits = first.IsBits,
                    IsDouble = first.IsDouble,
                    IsHalf = first.IsHalf,
                };
                Rewire(row, lane);
                widened.Add(new TempAssignmentNode(lane, row));
            }
            registerGroups[g] = [.. widened];
        }
    }

    /// <summary>
    /// Adds the other lanes of an instruction to a register assigned some of them,
    /// where fxc overwrote the rest in the same block: `mad r1.xy, p2, vp, -p0`,
    /// then `dp2 r1.x, r1.xy, r1.xy`, leaves r1.y the register's, and the edge came
    /// back as `float t4 = p2.y * vp.y - p0.y` beside x written out at each read.
    /// It is `float2 t4 = p2 * vp - p0;`. Only where every reader of the added lane
    /// is in this block from here on and the variable is assigned nowhere else.
    /// </summary>
    private void WidenWithSiblingLanes(List<HlslTreeNode[]> registerGroups)
    {
        if (_currentStatement == null
            || FindPlace(_functionStatements, _currentStatement) is not (IList<IStatement> body, int index))
        {
            return;
        }
        HashSet<HlslTreeNode> inScope = null;
        var nodeGrouper = new NodeGrouper(_registers);
        HashSet<HlslTreeNode> live = null;
        HashSet<HlslTreeNode> emitted = null;
        for (int g = 0; g < registerGroups.Count; g++)
        {
            HlslTreeNode[] group = registerGroups[g];
            if (group.Length == 0 || group.Length > 3
                || !group.All(root => root is TempAssignmentNode { IsReassignment: false, Value: HlslTreeNode value }
                    && value is Operation or TextureLoadOutputNode or ResourceLoadNode
                    && value is not DotProductOperation && value.SourceInstruction != 0)
                || !group.All(root => HlslTreeNode.IsSameInstruction(
                    ((TempAssignmentNode)root).Value, ((TempAssignmentNode)group[0]).Value)))
            {
                continue;
            }
            TempAssignmentNode[] assignments = [.. group.Cast<TempAssignmentNode>()];
            HlslTreeNode first = assignments[0].Value;
            inScope ??= ValuesOf(body.Skip(index));
            live ??= LiveNodes();
            List<HlslTreeNode> siblings = [.. inScope
                .Where(node => (node is Operation || node.GetType() == first.GetType())
                    && HlslTreeNode.IsSameInstruction(node, first)
                    && (live.Contains(node) && nodeGrouper.CanGroupComponents(first, node)
                        || group.Length >= 2 && IsDividedByLength(first) && IsDividedByLength(node)
                            && nodeGrouper.CanGroupComponents(first.Inputs[0], node.Inputs[0])
                            && (emitted ??= LiveNodes(emitted: true)).Contains(node))
                    && !assignments.Any(a => a.Value.SourceComponent == node.SourceComponent)
                    && node.Outputs.Count != 0
                    && node.Outputs.All(inScope.Contains)
                    && !node.Outputs.Any(reader => reader is TempAssignmentNode)
                    && !IsAddressOnly(node, 0))];
            if (siblings.Count == 0
                || siblings.Select(node => node.SourceComponent).Distinct().Count() != siblings.Count
                || IsAssignedElsewhere(assignments))
            {
                continue;
            }
            TempVariableNode variable = assignments[0].TempVariable;
            var widened = new List<HlslTreeNode>(assignments);
            foreach (HlslTreeNode sibling in siblings)
            {
                var lane = new TempVariableNode
                {
                    IsInteger = variable.IsInteger,
                    IsUnsigned = variable.IsUnsigned,
                    IsBits = variable.IsBits,
                    IsDouble = variable.IsDouble,
                    IsHalf = variable.IsHalf,
                };
                Rewire(sibling, lane);
                // Its own statement would have reduced it (a root over a dot to a
                // length), which it is no longer written in.
                widened.Add(new TempAssignmentNode(lane, Reduce(sibling)));
            }
            // A texel's lanes with a gap, `.xyw`, are the whole texel: `float4 t0 =
            // color.Load(...)` tested as `t0.w`, not `float3 ... .xyw` tested as `t0.z`.
            if (widened.All(root => ((TempAssignmentNode)root).Value is ResourceLoadNode { Status: null })
                && WholeTexel([.. widened.Select(root => (ResourceLoadNode)((TempAssignmentNode)root).Value)])
                    is ResourceLoadNode[] texel)
            {
                foreach (ResourceLoadNode lane in texel)
                {
                    if (!widened.Any(root => ReferenceEquals(((TempAssignmentNode)root).Value, lane)))
                    {
                        widened.Add(new TempAssignmentNode(new TempVariableNode
                        {
                            IsInteger = variable.IsInteger,
                            IsUnsigned = variable.IsUnsigned,
                            IsBits = variable.IsBits,
                            IsHalf = variable.IsHalf,
                        }, lane));
                    }
                }
                registerGroups[g] = [.. widened.OrderBy(root => ((ResourceLoadNode)((TempAssignmentNode)root).Value).ComponentIndex)];
                continue;
            }
            registerGroups[g] = [.. widened.OrderBy(root => ((TempAssignmentNode)root).Value.SourceComponent)];
        }
    }

    // A lane of one instruction dividing by lengths, `abs(a) / float3(length(e0),
    // ...)` as a wireframe's edge distances: a lane read by a vertex appended
    // before the others are, which the rest are held past, is still a lane of
    // it. A length whose radicand fxc folded is a root, a length once reduced.
    // Only beside a vector of them already held: one held lane alone fxc
    // schedules better apart (edge_lanes_overwritten_in_place).
    private static bool IsDividedByLength(HlslTreeNode node) =>
        node is DivisionOperation { Divisor: LengthOperation or SquareRootOperation };

    /// <summary>
    /// The lanes of one load, the components missing below the last made too
    /// (each a load of its own component, read by nothing but the variable), or
    /// null where none is missing or the lanes are not one load's.
    /// </summary>
    private static ResourceLoadNode[] WholeTexel(ResourceLoadNode[] lanes)
    {
        ResourceLoadNode first = lanes[0];
        int count = lanes.Max(lane => lane.ComponentIndex) + 1;
        if (count > 4 || lanes.Length >= count
            || lanes.Select(lane => lane.ComponentIndex).Distinct().Count() != lanes.Length
            || !lanes.All(lane => lane.Inputs.Count == first.Inputs.Count
                && lane.Resource.RegisterComponentKey.RegisterKey.Equals(first.Resource.RegisterComponentKey.RegisterKey)
                && lane.Inputs.Skip(1).Zip(first.Inputs.Skip(1)).All(pair => NodeGrouper.AreNodesEquivalent(pair.First, pair.Second))
                && (lane.SampleOffsets ?? []).SequenceEqual(first.SampleOffsets ?? [])))
        {
            return null;
        }
        var texel = new ResourceLoadNode[count];
        foreach (ResourceLoadNode lane in lanes)
        {
            texel[lane.ComponentIndex] = lane;
        }
        for (int i = 0; i < count; i++)
        {
            texel[i] ??= new ResourceLoadNode(
                new RegisterInputNode(new RegisterComponentKey(first.Resource.RegisterComponentKey.RegisterKey, i)),
                [.. first.Address], i, first.SampleIndex)
            {
                IsIntegerTexel = first.IsIntegerTexel,
                IsUnsignedTexel = first.IsUnsignedTexel,
                SampleOffsets = first.SampleOffsets,
                SourceInstruction = first.SourceInstruction,
                SourceComponent = first.SourceComponent,
                MinPrecision = first.MinPrecision,
            };
        }
        return texel;
    }

    // Read only to find an element, directly or through the arithmetic of its
    // address: `g0[i.sv_groupindex - 1]` reads better than `g0[t5.x]`, and a
    // byte offset named hides the index it was made from (`m[t0.y / 4]` for
    // `m[sv_dispatchthreadid.y & 1]`).
    private static bool IsAddressOnly(HlslTreeNode node, int depth)
    {
        return node.Outputs.Count != 0 && node.Outputs.All(reader =>
            reader is LoadStructuredNode or IndexableTempLoadNode or ResourceLoadNode
            || (depth < 3 && reader is AddOperation or MultiplyOperation or ShiftLeftOperation
                    or ShiftRightOperation or BitwiseAndOperation or BitwiseOrOperation
                && IsAddressOnly(reader, depth + 1)));
    }

    /// <summary>
    /// Names the other lanes of an instruction a register is assigned one lane of,
    /// where only later statements of this block read them, beside it in lane
    /// order: `iadd r1.xy, id.xx, l(-4, 64)` with r1.y the register's and r1.x the
    /// next store's coordinate is `int t1 = id.x - 4; int t2 = id.x + 64;`. Named
    /// by the store, after, fxc pairs the iadd the other way round and moves a
    /// lane into place.
    /// </summary>
    private void NameSiblingLanes(List<HlslTreeNode[]> registerGroups)
    {
        if (_currentStatement == null
            || FindPlace(_functionStatements, _currentStatement) is not (IList<IStatement> body, int index)
            || index + 1 >= body.Count)
        {
            return;
        }
        HashSet<HlslTreeNode> inScope = null;
        HashSet<HlslTreeNode> here = null;
        NodeGrouper nodeGrouper = null;
        for (int g = registerGroups.Count - 1; g >= 0; g--)
        {
            if (registerGroups[g] is not [TempAssignmentNode { IsReassignment: false, Value: AddOperation or SubtractOperation } assignment]
                || assignment.Value is not HlslTreeNode value || value.SourceInstruction == 0)
            {
                continue;
            }
            inScope ??= ValuesOf(body.Skip(index + 1));
            here ??= ValuesOf([_currentStatement]);
            List<HlslTreeNode> siblings = [.. inScope
                .Where(node => node is AddOperation or SubtractOperation
                    && !ReferenceEquals(node, value)
                    && HlslTreeNode.IsSameInstruction(node, value)
                    && node.SourceComponent != value.SourceComponent
                    && !here.Contains(node)
                    && node.Outputs.Count != 0
                    && node.Outputs.All(inScope.Contains)
                    && !node.Outputs.Any(reader => reader is TempAssignmentNode))
                .OrderBy(node => node.SourceComponent)];
            if (siblings.Count != 1 || IsAssignedElsewhere([assignment]))
            {
                continue;
            }
            HlslTreeNode sibling = siblings[0];
            // Read as lanes of one vector by the same statements, a texcoord's
            // `.zw` one vertex on, it is the variable's other lane: `float2 t9 =
            // t4 + t8.zw;`, not a scalar each.
            nodeGrouper ??= new NodeGrouper(_registers);
            if (nodeGrouper.CanGroupComponents(value, sibling)
                && ReadingStatements(body, index, assignment.TempVariable) is { Count: > 0 } readers
                && readers.SetEquals(ReadingStatements(body, index, sibling)))
            {
                TempVariableNode variable = assignment.TempVariable;
                var widenedLane = new TempVariableNode
                {
                    IsInteger = variable.IsInteger,
                    IsUnsigned = variable.IsUnsigned,
                    IsBits = variable.IsBits,
                    IsDouble = variable.IsDouble,
                    IsHalf = variable.IsHalf,
                };
                Rewire(sibling, widenedLane);
                HlslTreeNode[] pair = [assignment, new TempAssignmentNode(widenedLane, sibling)];
                registerGroups[g] = [.. pair.OrderBy(root => ((TempAssignmentNode)root).Value.SourceComponent)];
                continue;
            }
            TempVariableNode lane = CreateTempVariables([sibling])[0];
            Rewire(sibling, lane);
            HlslTreeNode[] named = [new TempAssignmentNode(lane, sibling)];
            registerGroups.Insert(sibling.SourceComponent < value.SourceComponent ? g : g + 1, named);
        }
    }

    // The later statements of a block whose outputs or held values read the node.
    private static HashSet<int> ReadingStatements(IList<IStatement> body, int index, HlslTreeNode node)
    {
        HashSet<int> reading = [];
        for (int k = index + 1; k < body.Count; k++)
        {
            List<HlslTreeNode> roots = [];
            new StatementVisitor([body[k]]).Visit(statement =>
            {
                roots.AddRange(statement.Outputs.Where(output => !output.Key.RegisterKey.IsTempRegister)
                    .Select(output => output.Value));
                roots.AddRange(statement.HeldNodes);
            });
            if (Reachable(roots.Where(root => root != null)).Any(reached => ReferenceEquals(reached, node)))
            {
                reading.Add(k);
            }
        }
        return reading;
    }

    // Output write order: struct order, else register number. Number alone is
    // ambiguous in D3D9, where several outputs are register 0. Of outputs packed
    // into one register (a patch constant's `float3 center` beside `edges[0]`), the
    // one holding the component.
    private int OutputOrder(RegisterComponentKey key)
    {
        List<RegisterDeclaration> inOrder = [.. OutputsInStructOrder()];
        int place = inOrder.FindIndex(d => d.RegisterKey.Equals(key.RegisterKey)
            && (d.WriteMask & (1 << key.ComponentIndex)) != 0);
        if (place < 0)
        {
            place = inOrder.FindIndex(d => d.RegisterKey.Equals(key.RegisterKey));
        }
        return place >= 0 ? place : 1000 + key.RegisterKey.Number;
    }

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

    private static HashSet<HlslTreeNode> ValuesOf(IEnumerable<IStatement> statements)
    {
        var roots = new List<HlslTreeNode>();
        new StatementVisitor([.. statements]).Visit(statement =>
        {
            roots.AddRange(statement.Outputs.Values);
            roots.AddRange(statement.Inputs.Values);
            roots.AddRange(statement.HeldNodes);
        });
        HashSet<HlslTreeNode> values = HlslTreeNode.NewNodeSet();
        foreach (HlslTreeNode node in Reachable(roots.Where(root => root != null)))
        {
            values.Add(node);
        }
        return values;
    }

    // What the shader's outputs read: everything reaching an output or a held
    // node, then the assignments of each variable read, until none is added. Not
    // a lane a dead register lane alone reads (`mul r3, r0, v1` with only r3.x
    // read on).
    private HashSet<HlslTreeNode> LiveNodes(bool emitted = false)
    {
        var roots = new List<HlslTreeNode>();
        var assignments = new Dictionary<HlslTreeNode, List<HlslTreeNode>>(ReferenceEqualityComparer.Instance);
        void AddAssignment(HlslTreeNode node)
        {
            if (node is TempAssignmentNode assignment)
            {
                if (!assignments.TryGetValue(assignment.TempVariable, out List<HlslTreeNode> list))
                {
                    assignments[assignment.TempVariable] = list = [];
                }
                list.Add(assignment);
            }
        }
        // An output written again later is not read here: SM3's `oC0.w` before
        // the if, overwritten after it. Written again only on one branch, it is
        // dropped too, so less is live, never more.
        var lastOutputs = new Dictionary<RegisterComponentKey, HlslTreeNode>();
        new StatementVisitor([.. _functionStatements]).Visit(statement =>
        {
            // A geometry shader's vertex is read where it is appended: what is
            // written before is live, whatever the next vertex writes.
            if (emitted && statement is AppendStatement)
            {
                roots.AddRange(lastOutputs.Values);
                lastOutputs.Clear();
            }
            foreach (var output in statement.Outputs)
            {
                if (output.Value == null)
                {
                    continue;
                }
                if (output.Key.RegisterKey.IsTempRegister)
                {
                    AddAssignment(output.Value);
                }
                else
                {
                    lastOutputs[output.Key] = output.Value;
                }
            }
            foreach (HlslTreeNode held in statement.HeldNodes)
            {
                if (held != null)
                {
                    roots.Add(held);
                    AddAssignment(held);
                }
            }
        });
        roots.AddRange(lastOutputs.Values);
        HashSet<HlslTreeNode> live = HlslTreeNode.NewNodeSet();
        var pending = new Stack<HlslTreeNode>(roots);
        while (pending.Count != 0)
        {
            HlslTreeNode node = pending.Pop();
            if (!live.Add(node))
            {
                continue;
            }
            foreach (HlslTreeNode input in node.Inputs)
            {
                pending.Push(input);
            }
            if (node is TempVariableNode && assignments.TryGetValue(node, out List<HlslTreeNode> writes))
            {
                foreach (HlslTreeNode write in writes)
                {
                    pending.Push(write);
                }
            }
        }
        return live;
    }

    private bool IsAssignedElsewhere(TempAssignmentNode[] assignments)
    {
        HashSet<HlslTreeNode> variables = HlslTreeNode.NewNodeSet();
        HashSet<HlslTreeNode> own = HlslTreeNode.NewNodeSet();
        foreach (TempAssignmentNode assignment in assignments)
        {
            variables.Add(assignment.TempVariable);
            own.Add(assignment);
        }
        bool elsewhere = false;
        new StatementVisitor(_functionStatements).Visit(statement =>
        {
            foreach (HlslTreeNode value in statement.Outputs.Values.Concat(statement.HeldNodes))
            {
                if (value is TempAssignmentNode other && !own.Contains(other)
                    && variables.Contains(other.TempVariable))
                {
                    elsewhere = true;
                }
            }
        });
        return elsewhere;
    }

    /// <summary>
    /// Widens matrix rows to the gap-free run of rows of that matrix the statement
    /// reads, so the multiply is named whole rather than taken apart.
    /// </summary>
    private HlslTreeNode[] WithSiblingRows(
        HlslTreeNode[] candidate, HashSet<HlslTreeNode> readers, HashSet<HlslTreeNode> roots)
    {
        MatrixMultiplicationGrouper matrices = _grouper.MatrixMultiplicationGrouper;
        // Not a single row: widening a projection's w splits its divides apart
        // (IdiomRecovery makes a divided projection one multiply instead).
        if (candidate.Length < 2
            || !candidate.All(node => node is DotProductOperation dot && matrices.MatrixRowRegister(dot) != null)
            || !candidate.Skip(1).All(node =>
                matrices.AreRowsOfOneMatrix((DotProductOperation)candidate[0], (DotProductOperation)node)))
        {
            return null;
        }
        var byRow = new SortedDictionary<int, HlslTreeNode>();
        foreach (DotProductOperation dot in candidate.Cast<DotProductOperation>())
        {
            if (!byRow.TryAdd(matrices.MatrixRowRegister(dot).Value, dot))
            {
                return null;
            }
        }
        int first = byRow.Keys.First();
        int last = byRow.Keys.Last();
        if (last - first + 1 != byRow.Count)
        {
            return null;
        }
        foreach (HlslTreeNode node in readers)
        {
            if (node is not DotProductOperation sibling
                || roots.Contains(sibling)
                || candidate.Contains(sibling, ReferenceEqualityComparer.Instance)
                || matrices.MatrixRowRegister(sibling) is not int row
                || byRow.ContainsKey(row)
                || !matrices.AreRowsOfOneMatrix((DotProductOperation)candidate[0], sibling))
            {
                continue;
            }
            byRow[row] = sibling;
        }
        var run = new List<HlslTreeNode>();
        for (int row = first; byRow.ContainsKey(row - 1); row--)
        {
            first = row - 1;
        }
        for (int row = first; byRow.TryGetValue(row, out HlslTreeNode dot); row++)
        {
            run.Add(dot);
        }
        return run.Count > candidate.Length ? [.. run] : null;
    }

    /// <summary>
    /// Widens an operation candidate with operations that group with it (e.g.
    /// `ddx(uv.x)` and `ddx(uv.y)`), ordered by the component each reads.
    /// </summary>
    private HlslTreeNode[] WithSiblingOperations(
        HlslTreeNode[] candidate, HashSet<HlslTreeNode> readers, HashSet<HlslTreeNode> roots)
    {
        if (candidate.Length != 1 || SiblingOrder(candidate[0], candidate[0]) is not int order)
        {
            return candidate;
        }
        var byOrder = new SortedDictionary<int, HlslTreeNode> { [order] = candidate[0] };
        // A sibling never feeds or reads the candidate: one lane's initializer would
        // read the other lane of the same variable.
        HashSet<HlslTreeNode> withinCandidate = HlslTreeNode.NewNodeSet();
        foreach (HlslTreeNode node in Reachable([candidate[0]]))
        {
            withinCandidate.Add(node);
        }
        foreach (HlslTreeNode sibling in readers)
        {
            if (ReferenceEquals(sibling, candidate[0])
                || roots.Contains(sibling)
                // An input read as it is computes nothing to name: beside `tid.y + 1`
                // it made `uint2 t3 = tid.xy + uint2(0, 1)`, an add fxc then kept.
                || sibling is RegisterInputNode
                || !_templateMatcher.CanGroupComponents(sibling, candidate[0], false)
                // Same type only: a uint lane in a float vector loses its bits.
                || ValueTypes.IsIntegerValue(sibling) != ValueTypes.IsIntegerValue(candidate[0])
                // A load's siblings are only lanes of the same load (`x * 1` would
                // otherwise group with it).
                || ((sibling is LoadStructuredNode || candidate[0] is LoadStructuredNode)
                    && !(sibling is LoadStructuredNode && candidate[0] is LoadStructuredNode
                        && HlslTreeNode.IsSameInstruction(sibling, candidate[0])))
                || withinCandidate.Contains(sibling)
                || Reachable([sibling]).Contains(candidate[0])
                || SiblingOrder(sibling, candidate[0]) is not int siblingOrder)
            {
                continue;
            }
            // A lane of the candidate's own instruction takes its slot over a value
            // built on one: `ddy(uv).xy`, not `2 * ddy(uv).x` beside `ddy(uv).y`.
            if (byOrder.TryGetValue(siblingOrder, out HlslTreeNode taken)
                && (ReferenceEquals(taken, candidate[0])
                    || !HlslTreeNode.IsSameInstruction(sibling, candidate[0])
                    || HlslTreeNode.IsSameInstruction(taken, candidate[0])))
            {
                continue;
            }
            byOrder[siblingOrder] = sibling;
        }
        return byOrder.Count == 1 ? candidate : [.. byOrder.Values];
    }

    // The single lane each component reads through elementwise operations, ignoring
    // leaves every component reads (broadcasts); null where it reads several.
    private int?[] LanesRead(IList<HlslTreeNode> components)
    {
        List<HashSet<HlslTreeNode>> leaves = [];
        foreach (HlslTreeNode component in components)
        {
            HashSet<HlslTreeNode> found = HlslTreeNode.NewNodeSet();
            HashSet<HlslTreeNode> seen = HlslTreeNode.NewNodeSet();
            var pending = new Stack<HlslTreeNode>([component]);
            while (pending.Count != 0)
            {
                HlslTreeNode node = pending.Pop();
                if (!seen.Add(node))
                {
                    continue;
                }
                if (node is IHasComponentIndex
                    || (node is Operation operation && !NodeCompiler.IsElementwise(operation))
                    || node is not Operation and not ConstantNode)
                {
                    found.Add(node);
                    continue;
                }
                foreach (HlslTreeNode input in node.Inputs)
                {
                    pending.Push(input);
                }
            }
            leaves.Add(found);
        }
        return [.. leaves.Select(found =>
        {
            // A matrix row's lane is its row (see SourceLane).
            int?[] lanes = [.. found
                .Where(leaf => !leaves.All(other => other.Contains(leaf)))
                .Select(leaf => leaf is IHasComponentIndex indexed
                    ? indexed.ComponentIndex
                    : leaf is DotProductOperation dot
                        ? _grouper.MatrixMultiplicationGrouper.MatrixRowRegister(dot)
                        : null)
                .Distinct()];
            return lanes.Length == 1 ? lanes[0] : null;
        })];
    }

    // Lanes of a named vector, as InWrittenOrder lays them out: by lanes read where
    // all distinct, else by lanes written.
    private int?[] LanesOf(IList<HlslTreeNode> components)
    {
        if (components.All(n => n.SourceInstruction != 0 && HlslTreeNode.IsSameInstruction(n, components[0])))
        {
            int?[] read = LanesRead(components);
            if (read.All(c => c != null) && read.Distinct().Count() == components.Count)
            {
                return read;
            }
        }
        return [.. components.Select(SourceLane)];
    }

    // A value's lane: a matrix row's row number, else the component its
    // instruction wrote, else the one it reads.
    private int? SourceLane(HlslTreeNode node)
    {
        if (node is DotProductOperation dot
            && _grouper.MatrixMultiplicationGrouper.MatrixRowRegister(dot) is int row)
        {
            return row;
        }
        return node.SourceInstruction != 0 ? node.SourceComponent : ComponentOrder(node);
    }

    // A sibling's slot: the written lane for lanes of one structured load (they all
    // read the same index), else the component read.
    private static int? SiblingOrder(HlslTreeNode node, HlslTreeNode candidate)
    {
        return HlslTreeNode.IsSameInstruction(node, candidate) && node is LoadStructuredNode
            ? node.SourceComponent
            : ComponentOrder(node);
    }

    // The first register component an expression reads, for ordering lanes.
    private static int? ComponentOrder(HlslTreeNode node)
    {
        return ComponentOrder(node, HlslTreeNode.NewNodeSet());
    }

    private static int? ComponentOrder(HlslTreeNode node, HashSet<HlslTreeNode> visited)
    {
        if (!visited.Add(node))
        {
            return null;
        }
        if (node is IHasComponentIndex indexed)
        {
            return indexed.ComponentIndex;
        }
        foreach (HlslTreeNode input in node.Inputs)
        {
            if (ComponentOrder(input, visited) is int order)
            {
                return order;
            }
        }
        return null;
    }

    // Smaller than RepeatedTextBudget: a name here saves a whole write.
    private const int SharedRootBudget = 12;

    /// <summary>
    /// Names one value several registers are written from. Nothing else names it:
    /// SharedRoots needs multi-component groups and SplitRead skips roots.
    /// </summary>
    private List<HlslTreeNode[]> RootOfSeveralRegisters(
        IList<HlslTreeNode[]> registerGroups,
        List<(HlslTreeNode[] Nodes, string Text)> recording)
    {
        foreach (IGrouping<NodeList, HlslTreeNode[]> written in registerGroups
            .GroupBy(group => new NodeList(group))
            .Where(g => g.Count() > 1)
            .OrderByDescending(g => g.Count()))
        {
            HlslTreeNode[] group = written.Key.Nodes;
            if (!group.All(IsNameable)
                || group.Any(node => node.Outputs.Any(reader => reader is TempAssignmentNode)))
            {
                continue;
            }
            // Cost: its text, once per register past the first.
            int text = recording
                .Where(r => IsWrittenAs(r.Nodes, group))
                .Select(r => r.Text.Length)
                .DefaultIfEmpty(0)
                .Max();
            if ((written.Count() - 1) * text >= SharedRootBudget)
            {
                return [group];
            }
        }
        return null;
    }

    // The same nodes in the same order: a plain loop, as it runs over the whole
    // recording for every register group on every naming round.
    private static bool IsWrittenAs(HlslTreeNode[] nodes, HlslTreeNode[] group)
    {
        if (nodes.Length != group.Length)
        {
            return false;
        }
        for (int i = 0; i < nodes.Length; i++)
        {
            if (!ReferenceEquals(nodes[i], group[i]))
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// A root whose whole text is written again elsewhere in the statement, long
    /// enough to name: a domain shader's interpolated uv, returned and sampled at.
    /// Its own nodes are never a repeat candidate, being roots, so the repeat of
    /// a part of it was named instead, and the uv read `t1 + t2` twice. Not a
    /// product summed elsewhere: fxc fuses that into a mad, and named, the mad
    /// split (particle_draw never settled).
    /// </summary>
    private static HlslTreeNode[] RootWrittenAgain(
        IList<HlslTreeNode[]> registerGroups,
        List<(HlslTreeNode[] Nodes, string Text)> recording)
    {
        foreach (HlslTreeNode[] group in registerGroups)
        {
            if (!group.All(node => node is Operation && IsNameable(node))
                || group.Any(node => node is MultiplyOperation
                    && node.Outputs.Any(reader => reader is AddOperation or SubtractOperation))
                || group.Distinct(ReferenceEqualityComparer.Instance).Count() != group.Length
                || group.Any(node => node.Outputs.Any(reader => reader is TempAssignmentNode)))
            {
                continue;
            }
            var written = recording.Where(r => IsWrittenAs(r.Nodes, group)).ToList();
            if (written.Count > 1 && (written.Count - 1) * written[0].Text.Length >= RepeatedTextBudget)
            {
                return group;
            }
        }
        return null;
    }

    /// <summary>
    /// Names a register's computed value that the statement writes again inside
    /// another expression. In hull shaders any repeat counts, whatever its length:
    /// fxc recomputes it in each fork/join phase. Elsewhere fxc reuses it, so only
    /// a vector read a lane at a time is named.
    /// </summary>
    private List<HlslTreeNode[]> RootReadAgain(
        IList<HlslTreeNode[]> registerGroups,
        List<(HlslTreeNode[] Nodes, string Text)> recording,
        List<HlslTreeNode[]> named)
    {
        bool isHull = _shader.Type == ShaderType.Hull;
        foreach (HlslTreeNode[] group in registerGroups)
        {
            if (!group.All(node => node is Operation && IsNameable(node))
                || group.Distinct(ReferenceEqualityComparer.Instance).Count() != group.Length
                || group.Any(node => node.Outputs.Any(reader => reader is TempAssignmentNode)))
            {
                continue;
            }
            int written = recording.Count(r => IsWrittenAs(r.Nodes, group));
            if (isHull && written > 1)
            {
                return [group];
            }
            if (!isHull && group.Length > 1 && IsReadALaneAtATime(group, recording, named))
            {
                return [group];
            }
        }
        return null;
    }

    /// <summary>
    /// A lane of a register, an instruction's value, that the statement writes
    /// out again inside its other lanes: `float t0 = i.idx == 3 ? 7 :
    /// i.texcoord.y;` once, then `asuint(t0) >> 30` and `asint(t0) ^ ...`, not
    /// the select three times. Lanes are named only for length, as text repeats.
    /// </summary>
    private static List<HlslTreeNode[]> LaneWrittenInsideOthers(
        IList<HlslTreeNode[]> registerGroups,
        List<(HlslTreeNode[] Nodes, string Text)> recording)
    {
        foreach (HlslTreeNode lane in registerGroups.SelectMany(group => group)
            .Distinct(ReferenceEqualityComparer.Instance).Cast<HlslTreeNode>())
        {
            if (lane is not Operation || !IsNameable(lane)
                || lane.Outputs.Any(reader => reader is TempAssignmentNode))
            {
                continue;
            }
            List<string> writes = [.. recording
                .Where(r => r.Nodes.Length == 1 && ReferenceEquals(r.Nodes[0], lane))
                .Select(r => r.Text)];
            if (writes.Count > 1 && (writes.Count - 1) * writes.Min(text => text.Length) >= RepeatedTextBudget)
            {
                return [[lane]];
            }
        }
        return null;
    }

    /// <summary>
    /// Several lanes of a register written out again inside its other lanes, as
    /// LaneWrittenInsideOthers one: an sRGB select's three lanes, returned
    /// beside their luma, `float4(c ? a : b, dot(c ? a : b, w))`, named once.
    /// </summary>
    private static List<HlslTreeNode[]> LanesWrittenInsideOthers(
        IList<HlslTreeNode[]> registerGroups,
        List<(HlslTreeNode[] Nodes, string Text)> recording)
    {
        foreach (HlslTreeNode[] group in registerGroups)
        {
            HashSet<HlslTreeNode> lanes = HlslTreeNode.NewNodeSet();
            lanes.UnionWith(group);
            foreach ((HlslTreeNode[] nodes, string text) in recording)
            {
                if (nodes.Length < 2 || nodes.Length >= group.Length
                    || !nodes.All(node => lanes.Contains(node) && node is Operation && IsNameable(node)
                        && !node.Outputs.Any(reader => reader is TempAssignmentNode)
                        && !(node is MultiplyOperation
                            && node.Outputs.Any(reader => reader is AddOperation or SubtractOperation)))
                    || nodes.Distinct(ReferenceEqualityComparer.Instance).Count() != nodes.Length)
                {
                    continue;
                }
                List<string> writes = [.. recording.Where(r => IsWrittenAs(r.Nodes, nodes)).Select(r => r.Text)];
                if (writes.Count > 1 && ((writes.Count - 1) * writes.Min(written => written.Length) >= RepeatedTextBudget
                    || writes.All(IsIntrinsicCall)))
                {
                    return [nodes];
                }
            }
        }
        return null;
    }

    /// <summary>
    /// The whole text one intrinsic's call, `pow(t3, 1 / gamma)`: short, but
    /// the value the source named, and returned beside a dot of it, it reads
    /// as one name. Not a constructor, `float3(t2.xy + 0.5, 0)`.
    /// </summary>
    private static bool IsIntrinsicCall(string text)
    {
        if (!System.Text.RegularExpressions.Regex.IsMatch(text, @"^[a-z][a-z0-9]*\(")
            || System.Text.RegularExpressions.Regex.IsMatch(text, @"^(float|half|int|uint|bool|double|min\w*)\d*(x\d)?\("))
        {
            return false;
        }
        int depth = 0;
        for (int i = text.IndexOf('('); i < text.Length; i++)
        {
            depth += text[i] == '(' ? 1 : text[i] == ')' ? -1 : 0;
            if (depth == 0)
            {
                // `f(a) * g(b)` begins with a call, but is none.
                return i == text.Length - 1;
            }
        }
        return false;
    }

    /// <summary>
    /// Whether every lane of a root vector is written again on its own elsewhere;
    /// named, the grouper can take the lanes back together.
    /// </summary>
    private bool IsReadALaneAtATime(
        HlslTreeNode[] group,
        List<(HlslTreeNode[] Nodes, string Text)> recording,
        List<HlslTreeNode[]> named)
    {
        if (recording.Count(r => IsWrittenAs(r.Nodes, group)) != 1)
        {
            return false;
        }
        // Not where a reader of one lane feeds another lane, even through an
        // already named variable: that is a cycle no statement order writes.
        var writtenValues = new Dictionary<int, HlslTreeNode>();
        foreach (HlslTreeNode[] assignmentGroup in named)
        {
            foreach (TempAssignmentNode assignment
                in assignmentGroup.OfType<TempAssignmentNode>()
                    .Where(a => a.TempVariable.DeclarationIndex != null))
            {
                writtenValues[assignment.TempVariable.DeclarationIndex.Value] = assignment.Value;
            }
        }
        bool Reaches(HlslTreeNode target, HlslTreeNode node)
        {
            HashSet<HlslTreeNode> visited = HlslTreeNode.NewNodeSet();
            return Inside(target, node);

            bool Inside(HlslTreeNode at, HlslTreeNode here)
            {
                if (ReferenceEquals(at, here))
                {
                    return true;
                }
                if (!visited.Add(here))
                {
                    return false;
                }
                if (here is TempVariableNode read
                    && read.DeclarationIndex is int index
                    && writtenValues.TryGetValue(index, out HlslTreeNode value))
                {
                    return Inside(at, value);
                }
                return HlslTreeNode.TraversableInputs(here).Any(input => Inside(at, input));
            }
        }
        foreach (HlslTreeNode lane in group)
        {
            foreach (HlslTreeNode reader in lane.Outputs)
            {
                if (!group.Contains(reader, ReferenceEqualityComparer.Instance)
                    && group.Any(other => Reaches(reader, other)))
                {
                    return false;
                }
            }
        }
        // A constructor writes each lane alone once already.
        int own = IsConstructorOnly(group) ? 1 : 0;
        return group.All(node => recording.Count(r => r.Nodes.Length == 1
            && ReferenceEquals(r.Nodes[0], node)) > own);
    }

    /// <summary>
    /// Names a register's whole value where something else reads it, whole so a
    /// `mul(v, m)` is not split into loose dots. Judged by text cost.
    /// </summary>
    private List<HlslTreeNode[]> SharedRoots(
        IList<HlslTreeNode[]> registerGroups,
        HashSet<HlslTreeNode> readers,
        List<(HlslTreeNode[] Nodes, string Text)> recording,
        List<HlslTreeNode[]> groupMatches)
    {
        foreach (HlslTreeNode[] group in registerGroups)
        {
            // Multi-component groups a grouper matched (SplitRead does single ones);
            // unrelated lanes are a constructor, which cannot hold an assignment.
            if (group.Length < 2
                || !group.All(IsNameable)
                || group.Any(node => node.Outputs.Any(reader => reader is TempAssignmentNode))
                || !groupMatches.Any(match => match.Length == group.Length
                    && match.Zip(group).All(pair => ReferenceEquals(pair.First, pair.Second))))
            {
                continue;
            }
            HashSet<HlslTreeNode> inside = HlslTreeNode.NewNodeSet();
            foreach (HlslTreeNode node in Reachable(group))
            {
                inside.Add(node);
            }
            int repeated = 0;
            foreach (HlslTreeNode node in group)
            {
                if (!node.Outputs.Any(reader =>
                    readers.Contains(reader) && !inside.Contains(reader)))
                {
                    continue;
                }
                repeated += recording
                    .Where(r => r.Nodes.Length == 1 && ReferenceEquals(r.Nodes[0], node))
                    .Sum(r => r.Text.Length);
            }
            if (repeated >= RepeatedTextBudget)
            {
                return [group];
            }
        }
        return null;
    }

    /// <summary>
    /// Names one instruction's components that are written out in several places,
    /// so readers become swizzles of one variable. Judged by text cost.
    /// </summary>
    private List<HlslTreeNode[]> SharedInstruction(
        HashSet<HlslTreeNode> readers,
        List<(HlslTreeNode[] Nodes, string Text)> recording,
        HashSet<HlslTreeNode> roots)
    {
        foreach (IGrouping<int, HlslTreeNode> instruction in readers
            .Where(node => node.SourceInstruction != 0 && IsNameable(node) && !roots.Contains(node))
            .GroupBy(node => node.SourceInstruction)
            .Where(group => group.Count() > 1)
            .OrderByDescending(group => group.Count()))
        {
            HlslTreeNode[] group = [.. instruction.OrderBy(node => node.SourceComponent)];
            // A mov's literals (`mov r0.xzw, c2` read by three mads) are written in
            // place whatever holds them: named, they are a variable nothing reads.
            if (group.Any(node => node.Outputs.Any(reader => reader is TempAssignmentNode))
                || group.All(node => node is ConstantNode))
            {
                continue;
            }
            List<(HlslTreeNode[] Nodes, string Text)> written = [.. recording
                .Where(r => r.Nodes.All(group.Contains))];
            // Only where something reads them as a vector; otherwise fxc would have
            // to build a vector the shader never had.
            if (written.Count < 2 || !written.Any(r => r.Nodes.Length > 1))
            {
                continue;
            }
            int saved = written.Sum(r => r.Text.Length) - written.Max(r => r.Text.Length);
            // Or whole and part both written: fxc recomputes `f16tof32(v.x)` beside
            // `f16tof32(v)`, and `a.w` broadcast beside `a`. Counted by distinct
            // lanes, as a broadcast repeats one.
            bool wholeAndPart = written.Any(r => DistinctCount(r.Nodes) == group.Length)
                && written.Any(r => DistinctCount(r.Nodes) < group.Length)
                && group.All(node => node is Operation);
            // Packed arithmetic lanes must form one vector expression, not a
            // constructor; other ops (a sincos pair) may be a constructor.
            bool packedArithmetic = group.All(node => node is AddOperation or SubtractOperation
                or MultiplyOperation or MultiplyAddOperation or NegateOperation);
            // A lit's lanes written apart are the call twice over, however short.
            bool litLanes = group.All(node => node is LitOutputNode);
            if ((saved >= RepeatedTextBudget || wholeAndPart || litLanes) && !(packedArithmetic && IsConstructorOnly(group)))
            {
                return [group];
            }
        }
        return null;
    }

    /// <summary>
    /// Names a vector that one instruction combines with one of its own lanes,
    /// broadcast: `t0 * t0.w` for fxc's `mul o1, r0.w, r0`, not the lane's
    /// expression written again beside the vector holding it (packed_colour).
    /// </summary>
    private static List<HlslTreeNode[]> LaneBesideItsVector(
        List<(HlslTreeNode[] Nodes, string Text)> recording,
        HashSet<HlslTreeNode> grouped,
        HashSet<HlslTreeNode> roots)
    {
        foreach ((HlslTreeNode[] nodes, _) in recording)
        {
            HlslTreeNode[] lanes = Broadcast(nodes);
            if (lanes.Length < 2 || DistinctCount(lanes) != lanes.Length
                || !lanes.All(node => node is Operation && IsNameable(node)
                    && !roots.Contains(node) && !grouped.Contains(node)
                    && !node.Outputs.Any(reader => reader is TempAssignmentNode)))
            {
                continue;
            }
            foreach (HlslTreeNode alone in lanes)
            {
                // Each lane read by one instruction's op beside the broadcast lane.
                HlslTreeNode[] combined = [.. lanes.Select(lane => lane.Outputs.FirstOrDefault(reader =>
                    reader is Operation { Inputs.Count: 2 } op
                    && op.SourceInstruction != 0
                    && (ReferenceEquals(op.Inputs[0], lane) && ReferenceEquals(op.Inputs[1], alone)
                        || ReferenceEquals(op.Inputs[1], lane) && ReferenceEquals(op.Inputs[0], alone))))];
                if (combined.All(op => op != null)
                    && combined.Select(op => op.SourceInstruction).Distinct().Count() == 1
                    && combined.Select(op => op.GetType()).Distinct().Count() == 1
                    && recording.Any(r => Broadcast(r.Nodes) is [HlslTreeNode written]
                        && ReferenceEquals(written, alone) && r.Text.Length >= RepeatedTextBudget))
                {
                    return [lanes];
                }
            }
        }
        return null;
    }

    private static int DistinctCount(HlslTreeNode[] nodes)
    {
        return nodes.Distinct(ReferenceEqualityComparer.Instance).Count();
    }

    /// <summary>
    /// Names one instruction's components that are only ever written apart, as the
    /// vector it made: `step(abs(t3), 0.5)` rather than three scalar steps. Only
    /// where together they compile to one vector expression, not a constructor.
    /// </summary>
    private List<HlslTreeNode[]> ScatteredInstruction(
        HashSet<HlslTreeNode> readers,
        List<(HlslTreeNode[] Nodes, string Text)> recording,
        HashSet<HlslTreeNode> roots)
    {
        foreach (IGrouping<int, HlslTreeNode> instruction in readers
            .Where(node => node.SourceInstruction != 0 && node is Operation && IsNameable(node))
            .GroupBy(node => node.SourceInstruction)
            .OrderByDescending(group => group.Count()))
        {
            HlslTreeNode[] lanes = [.. instruction.OrderBy(node => node.SourceComponent)];
            HlslTreeNode[] inner = [.. lanes.Where(node => !roots.Contains(node))];
            // The lanes read inside expressions; failing that, with a lane written
            // straight out among them (`tex * color` whose alpha is returned).
            foreach (HlslTreeNode[] group in inner.Length == lanes.Length ? [inner] : new[] { inner, lanes })
            {
                if (group.Length > 1 && inner.Length > 1 && IsScatteredInstruction(group, recording, roots))
                {
                    return [group];
                }
            }
        }
        return null;
    }

    private bool IsScatteredInstruction(
        HlslTreeNode[] group,
        List<(HlslTreeNode[] Nodes, string Text)> recording,
        HashSet<HlslTreeNode> roots)
    {
        if (group.Any(node => node.Outputs.Any(reader => reader is TempAssignmentNode))
            || group.Select(node => node.SourceComponent).Distinct().Count() != group.Length
            || group.All(IsElementScaling))
        {
            return false;
        }
        bool withRoots = group.Any(roots.Contains);
        if (withRoots && group.Any(node => node is NegateOperation || IsPrecise(node)))
        {
            return false;
        }
        // Not the roots' own write, which holds the returned lane among others.
        List<(HlslTreeNode[] Nodes, string Text)> written = [.. recording
            .Where(r => r.Nodes.Any(group.Contains)
                && !(withRoots && r.Nodes.All(roots.Contains) && !r.Nodes.All(group.Contains)))];
        // Written apart: one lane at a time, or in pieces that only ever hold
        // this instruction's lanes (`.xyz` in one place, `.w` in another).
        List<HlslTreeNode[]> pieces = [.. written.Select(r => Broadcast(r.Nodes))
            .Select(nodes => new NodeList(nodes)).Distinct().Select(list => list.Nodes)];
        if (written.Count < group.Length && !withRoots
            || pieces.Any(piece => !piece.All(group.Contains))
            || pieces.Count < 2
            || pieces.SelectMany(piece => piece).Distinct(ReferenceEqualityComparer.Instance).Count() != group.Length
            || pieces.Sum(piece => piece.Length) != group.Length)
        {
            return false;
        }
        if (!withRoots && pieces.Any(piece => piece.Length > 1))
        {
            return false;
        }
        string together = _compiler.Measure([group]).Recording[^1].Text;
        return !System.Text.RegularExpressions.Regex.IsMatch(together, @"\b(float|int|uint|half|double|bool)[234]\(")
            && !(withRoots && System.Text.RegularExpressions.Regex.IsMatch(together, @"^[A-Za-z_]\w*(\.[xyzw]+)?$"))
            && (ReadsWholeVectors(together) || PairsLanesOfOneName(together));
    }

    /// <summary>
    /// Whether every shuffled swizzle in the text is of one temp variable, each
    /// lane of it read once: a reduction pairing a vector's lanes, `min(t6.xz,
    /// t6.yw)` for fxc's `min r2.xy, r1.yw, r1.xz`, not scalars of their own fxc
    /// packed into one register.
    /// </summary>
    private bool PairsLanesOfOneName(string text)
    {
        var matches = System.Text.RegularExpressions.Regex.Matches(text, @"(?<![\w.])(\w+)\.([xyzw]{2,4})\b");
        // Two halves at least: one shuffled read is a packing, not a pairing.
        if (matches.Count < 2)
        {
            return false;
        }
        string prefix = _registers.TemporaryPrefix;
        string name = matches[0].Groups[1].Value;
        if (!System.Text.RegularExpressions.Regex.IsMatch(name, $"^{prefix}\\d+$")
            || matches.Any(m => m.Groups[1].Value != name))
        {
            return false;
        }
        string lanes = string.Concat(matches.Select(m => m.Groups[2].Value));
        return lanes.Distinct().Count() == lanes.Length;
    }

    /// <summary>
    /// A shift or a multiply by a constant read only as a register index: an array
    /// subscript drops it (`sk.joints[i.x]` for `ishl r1, v1, 2`), and fxc scales
    /// again for free. Named, every subscript divides the name back.
    /// </summary>
    private static bool IsElementScaling(HlslTreeNode node)
    {
        return node is ShiftLeftOperation { Inputs: [_, ConstantNode] } or MultiplyOperation
            && node.Inputs.Any(input => input is ConstantNode)
            && node.Outputs.Count > 0
            && node.Outputs.All(reader => reader is RelativeAddressNode address && address.Index == node);
    }

    /// <summary>
    /// Names a partial precision instruction's lanes where fxc would drop their
    /// `(half)` cast: read by full-precision arithmetic, or written to a float
    /// output, the cast folds away, and a vector instruction is _pp only if every
    /// lane is. A half variable keeps it: `half4 t = x * k` rather than
    /// `(half4)(x * k) * c`. Given the recording, only fetches are named, and also
    /// one written in pieces (`half4(tex2D(s, uv).xy, 0, tex2D(s, uv).w)`): fxc
    /// merges the two fetches and drops their _pp.
    /// </summary>
    private List<HlslTreeNode[]> DroppedHalfCast(
        HashSet<HlslTreeNode> readers,
        HashSet<HlslTreeNode> roots,
        IEnumerable<HlslTreeNode[]> named,
        List<(HlslTreeNode[] Nodes, string Text)> recording = null)
    {
        bool fetchesOnly = recording != null;
        // Variables named so far are marked half only when written; their value says.
        HashSet<HlslTreeNode> halfVariables = HlslTreeNode.NewNodeSet();
        foreach (TempAssignmentNode assignment in named.SelectMany(group => group).OfType<TempAssignmentNode>())
        {
            if (assignment.Value is ConvertOperation { TargetType: "half" })
            {
                halfVariables.Add(assignment.TempVariable);
            }
        }
        foreach (IGrouping<int, ConvertOperation> instruction in readers.Concat(roots).Distinct(ReferenceEqualityComparer.Instance)
            .OfType<ConvertOperation>()
            .Where(cast => cast.TargetType == "half"
                && Computed(cast).SourceInstruction != 0
                && (!fetchesOnly || Computed(cast) is TextureLoadOutputNode)
                && !cast.Outputs.Any(reader => reader is TempAssignmentNode))
            .GroupBy(cast => Computed(cast).SourceInstruction))
        {
            ConvertOperation[] lanes = [.. instruction.OrderBy(cast => Computed(cast).SourceComponent)];
            if (lanes.Select(cast => Computed(cast).SourceComponent).Distinct().Count() != lanes.Length
                || !lanes.Any(cast => IsHalfCastDropped(cast, readers, roots, halfVariables))
                    && !(fetchesOnly && recording.Count(r => r.Nodes.All(node =>
                        node is TextureLoadOutputNode && node.SourceInstruction == instruction.Key)) > 1))
            {
                continue;
            }
            // A fetch later statements read too is named whole, and they read the
            // name: fxc merges the fetches, and one read without its cast costs
            // them all the _pp.
            if (Computed(lanes[0]) is TextureLoadOutputNode && _currentStatement != null)
            {
                lanes = [.. ValuesOf(_functionStatements)
                    .OfType<ConvertOperation>()
                    .Where(cast => cast.TargetType == "half"
                        && Computed(cast).SourceInstruction == instruction.Key)
                    .Concat(lanes)
                    .GroupBy(cast => Computed(cast).SourceComponent)
                    .Select(lane => lane.FirstOrDefault(lanes.Contains) ?? lane.First())
                    .OrderBy(cast => Computed(cast).SourceComponent)];
            }
            return [[.. lanes]];
        }
        return null;
    }

    /// <summary>
    /// Names a value's ddx and ddy where one multiply scales both by one factor, as
    /// gradients for a gradient fetch (`mul r1, r1, c0.y` over dsx in .xy and dsy in
    /// .zw). Written inline, fxc scales each with its own mul; named, it packs them
    /// again. Scaled by different factors fxc packs them anyway, and other readers
    /// (a cross of derivatives) are left alone. One at a time, a named one read
    /// through its variable.
    /// </summary>
    private static List<HlslTreeNode[]> PackedDerivatives(
        HashSet<HlslTreeNode> readers,
        HashSet<HlslTreeNode> roots,
        IEnumerable<HlslTreeNode[]> named)
    {
        var valueOf = new Dictionary<HlslTreeNode, HlslTreeNode>(ReferenceEqualityComparer.Instance);
        foreach (TempAssignmentNode assignment in named.SelectMany(group => group).OfType<TempAssignmentNode>())
        {
            valueOf[assignment.TempVariable] = assignment.Value;
        }
        static bool IsDerivative(HlslTreeNode node) =>
            node is PartialDerivativeXOperation or PartialDerivativeYOperation;
        foreach (IGrouping<int, HlslTreeNode> instruction in readers
            .Where(node => node.SourceInstruction != 0 && node is MultiplyOperation)
            .GroupBy(node => node.SourceInstruction))
        {
            // Each lane a derivative times the factor.
            List<(HlslTreeNode Derivative, HlslTreeNode Factor)> lanes = [];
            foreach (HlslTreeNode lane in instruction)
            {
                HlslTreeNode[] inputs = [.. lane.Inputs.Select(input => valueOf.GetValueOrDefault(input, input))];
                int d = Array.FindIndex(inputs, IsDerivative);
                if (inputs.Length != 2 || d < 0 || IsDerivative(inputs[1 - d]))
                {
                    break;
                }
                lanes.Add((inputs[d], inputs[1 - d]));
            }
            HlslTreeNode factor = lanes.FirstOrDefault().Factor;
            if (lanes.Count != instruction.Count()
                || !lanes.All(lane => ReferenceEquals(lane.Factor, factor)
                    || lane.Factor is ConstantNode constant && factor is ConstantNode first
                        && constant.Value == first.Value))
            {
                continue;
            }
            HlslTreeNode[] derivatives = [.. lanes
                .Select(lane => lane.Derivative)
                .Distinct(ReferenceEqualityComparer.Instance)
                .Cast<HlslTreeNode>()];
            HlslTreeNode[] across = [.. derivatives.OfType<PartialDerivativeXOperation>()];
            HlslTreeNode[] down = [.. derivatives.OfType<PartialDerivativeYOperation>()];
            if (across.Length == 0 || down.Length == 0
                || !across.Select(node => node.Inputs[0]).ToHashSet(ReferenceEqualityComparer.Instance)
                    .SetEquals(down.Select(node => node.Inputs[0])))
            {
                continue;
            }
            foreach (HlslTreeNode[] derivative in new[] { across, down })
            {
                if (derivative.All(node => !roots.Contains(node)
                    && !node.Outputs.Any(reader => reader is TempAssignmentNode)))
                {
                    return [[.. derivative.OrderBy(node => node.SourceComponent)]];
                }
            }
        }
        return null;
    }

    // The instruction's own value under its cast: a _sat_pp result is cast after
    // the saturate, and only the instruction's node carries its position.
    private static HlslTreeNode Computed(ConvertOperation cast)
    {
        return cast.Value is SaturateOperation { SourceInstruction: 0 } saturate
            ? saturate.Inputs[0]
            : cast.Value;
    }

    // Whether fxc folds the cast away: arithmetic reads it beside a float operand,
    // or it is written to a float output, or a gradient fetch reads it. A
    // comparison of halves keeps it, a vector operand (a dot's) is judged by what
    // reads the vector, and other readers are left alone.
    private bool IsHalfCastDropped(
        HlslTreeNode cast,
        HashSet<HlslTreeNode> readers,
        HashSet<HlslTreeNode> roots,
        HashSet<HlslTreeNode> halfVariables)
    {
        if (roots.Contains(cast))
        {
            // CompileOutput strips the cast into a half output. Into a float one
            // fxc keeps it only on a half name, input or _pp result: a mov_pp.
            return !_registers.MethodOutputRegisters.Any(output =>
                    output.ResultModifier.HasFlag(ResultModifier.PartialPrecision))
                && !(cast.Inputs[0] is ConvertOperation { TargetType: "half" }
                    || cast.Inputs[0] is not Operation && _compiler.IsHalfValued(cast.Inputs[0], halfVariables));
        }
        return cast.Outputs.Any(reader => readers.Contains(reader)
            && (reader is ConvertOperation { TargetType: "half" } or GroupNode
                ? IsHalfCastDropped(reader, readers, roots, halfVariables)
                : reader is Operation or ComparisonNode
                    ? !reader.Inputs.All(input => _compiler.IsHalfValued(input, halfVariables))
                    // A gradient fetch's arguments, unlike other fetches'.
                    : reader is TextureLoadOutputNode fetch && fetch.Controls.HasFlag(TextureLoadControls.Grad)
                        // A matrix's constant registers, never half.
                        || reader is MatrixMultiplyOutputNode));
    }

    // Whether the components, compiled together, are a constructor of them.
    private bool IsConstructorOnly(IEnumerable<HlslTreeNode> components)
    {
        string together = _compiler.Measure([components]).Recording[^1].Text;
        return System.Text.RegularExpressions.Regex.IsMatch(together, @"^(float|int|uint|half|double|bool)[234]\(");
    }

    /// <summary>
    /// Whether every swizzle in the text is a prefix (.xy, .xyz, .xyzw). Shuffled
    /// swizzles mean fxc packed unrelated scalars into one instruction.
    /// </summary>
    private static bool ReadsWholeVectors(string text)
    {
        foreach (System.Text.RegularExpressions.Match swizzle in
            System.Text.RegularExpressions.Regex.Matches(text, @"\.([xyzw]{2,4})\b"))
        {
            if (swizzle.Groups[1].Value is not ("xy" or "xyz" or "xyzw"))
            {
                return false;
            }
        }
        return true;
    }

    // Length at which a single write is worth naming anyway.
    private const int SingleWriteBudget = 28;

    // Length of a D3D9 statement below which nothing in it is named for length.
    // Not later models': a store's target is not in the measured text, and a
    // load named is ordered among the stores.
    private const int StatementBudget = 64;

    // Writing a rerolled loop's body: its terms store nothing, so a later
    // model's statement is measured whole as a D3D9 one is, against a longer
    // budget: the body is one `+=` per variable, where a sample named for
    // length is only one line more (`t0 += scene.Sample(s, float2(i, 0) *
    // texel + uv) * w[i + 3].x;`).
    private bool _inRerolledBody;

    private const int RerolledBodyBudget = 80;

    // Write count, bumped to 2 for a single write of long text.
    private int WorthNaming(
        HlslTreeNode node,
        Dictionary<HlslTreeNode, int> writes,
        Dictionary<HlslTreeNode, int> text,
        int statementLength)
    {
        int written = writes.GetValueOrDefault(node);
        // A local array's element read by one reader, written twice only as a
        // cast's text and its operand's (`(float2)int2(x0[3].x, ...)`), is one mov.
        if (node is IndexableTempLoadNode && node.Outputs.Distinct(ReferenceEqualityComparer.Instance).Count() < 2)
        {
            return Math.Min(written, 1);
        }
        // Not the value of a cast already named: `double t1 = (double)(src[i + 1]);`
        // is no long text, split into `float t0 = src[i + 1]; double t1 = (double)t0;`.
        bool castNamed = node.Outputs.Count != 0 && node.Outputs.All(reader => reader is ConvertOperation cast
            && cast.Outputs.Count != 0 && cast.Outputs.All(output => output is TempAssignmentNode));
        // Nor a local array's element read once: it is a mov whether named or not.
        return written == 1 && !castNamed && node is not IndexableTempLoadNode
            && text.GetValueOrDefault(node) >= SingleWriteBudget
            && (_inRerolledBody ? statementLength >= RerolledBodyBudget
                : statementLength >= StatementBudget || !_registers.IsShaderModel3OrEarlier)
            ? 2
            : written;
    }

    /// <summary>
    /// Names an instruction written out more than once (fxc computes it each time).
    /// Only nodes that cost an instruction; cheap arithmetic is free to repeat.
    /// </summary>
    private List<HlslTreeNode[]> SplitRead(
        HashSet<HlslTreeNode> readers,
        HashSet<HlslTreeNode> grouped,
        HashSet<HlslTreeNode> roots,
        CompileMeasurement measurement)
    {
        // Writes, not readers: `sample.y + sample.x` writes the sample twice. Once
        // per text: a broadcast (`v / g0[i].m4`) lists its one lane for every
        // component it fills, but writes it once.
        var writes = new Dictionary<HlslTreeNode, int>(ReferenceEqualityComparer.Instance);
        foreach ((HlslTreeNode[] nodes, _) in measurement.Recording)
        {
            foreach (HlslTreeNode node in nodes.Distinct(ReferenceEqualityComparer.Instance))
            {
                writes[node] = writes.GetValueOrDefault(node) + 1;
            }
        }

        var text = new Dictionary<HlslTreeNode, int>(ReferenceEqualityComparer.Instance);
        foreach ((HlslTreeNode[] nodes, string written) in measurement.Recording)
        {
            foreach (HlslTreeNode node in nodes)
            {
                text[node] = Math.Max(text.GetValueOrDefault(node), written.Length);
            }
        }
        int statementLength = measurement.Recording.Count == 0 ? 0 : measurement.Recording.Max(r => r.Text.Length);
        // In an unrolled fork phase, equal reads in instance order, each as its text
        // first writes them: the walk reaches the last instance's first, and its
        // names came out ahead of the first instance's.
        Dictionary<HlslTreeNode, (int Instance, int Written)> instanceOrder = null;
        if (HasForkInstances())
        {
            instanceOrder = new Dictionary<HlslTreeNode, (int, int)>(ReferenceEqualityComparer.Instance);
            for (int r = 0; r < measurement.Recording.Count; r++)
            {
                foreach (HlslTreeNode node in measurement.Recording[r].Nodes)
                {
                    if (!instanceOrder.ContainsKey(node))
                    {
                        instanceOrder[node] = (ComputedInForkInstance([node]) ?? int.MaxValue, r);
                    }
                }
            }
        }
        HlslTreeNode chosen = readers
            .Where(node => CostsAnInstruction(node)
                && !roots.Contains(node)
                && !grouped.Contains(node))
            // Not already named, or it would be named every round; a name of its
            // half cast names it too.
            .Where(node => !node.Outputs.Any(reader => reader is TempAssignmentNode
                || reader is ConvertOperation { TargetType: "half" } cast
                    && cast.Outputs.Any(output => output is TempAssignmentNode)))
            .Select(node => (Node: node, Read: WorthNaming(node, writes, text, statementLength)))
            .Where(node => node.Read > 1)
            .OrderByDescending(node => node.Read)
            .ThenBy(node => instanceOrder?.GetValueOrDefault(node.Node, (int.MaxValue, int.MaxValue)) ?? default)
            .Select(node => node.Node)
            .FirstOrDefault();
        if (chosen == null)
        {
            return null;
        }
        // Written once as lanes of one read (`g0[y][x].xyz`, three loads fxc made
        // apart), the lanes are named together: named one by one, each became a
        // scalar of its own and the read three of them.
        if (writes[chosen] == 1
            && measurement.Recording.Select(r => Broadcast(r.Nodes)).FirstOrDefault(nodes => nodes.Length > 1
                && nodes.Contains(chosen, ReferenceEqualityComparer.Instance)
                && nodes.All(node => node.GetType() == chosen.GetType() && CostsAnInstruction(node)
                    && !roots.Contains(node) && !grouped.Contains(node)
                    && writes.GetValueOrDefault(node) == 1)
                && nodes.Distinct(ReferenceEqualityComparer.Instance).Count() == nodes.Length
                // Lanes of one load widen to its siblings by themselves.
                && nodes.Select(node => node.SourceInstruction).Distinct().Count() == nodes.Length) is HlslTreeNode[] lanes)
        {
            return [lanes];
        }
        return [[chosen]];
    }

    /// <summary>
    /// Names a resource load, sample or attribute evaluation whose lanes are
    /// written in more than one place, as the one read it was: `float4 t1 = gAlbedo.Load(t0);` for an
    /// albedo whose alpha scales the specular and whose rgb is returned, not
    /// `gAlbedo.Load(t0).w` and `gAlbedo.Load(t0).xyz`. fxc loads once either
    /// way; this is for the reader.
    /// </summary>
    private static List<HlslTreeNode[]> LoadWrittenApart(
        HashSet<HlslTreeNode> readers,
        List<(HlslTreeNode[] Nodes, string Text)> recording,
        HashSet<HlslTreeNode> grouped,
        HashSet<HlslTreeNode> roots)
    {
        foreach (IGrouping<int, HlslTreeNode> instruction in readers
            .Where(node => (node is ResourceLoadNode or TextureLoadOutputNode
                    || node is EvaluateAttributeOperation { Value: RegisterInputNode })
                && node.SourceInstruction != 0 && !roots.Contains(node) && !grouped.Contains(node)
                && !node.Outputs.Any(reader => reader is TempAssignmentNode))
            .GroupBy(node => node.SourceInstruction))
        {
            // An attribute evaluation's lane is the input's component it reads.
            static int Lane(HlslTreeNode node) => node is EvaluateAttributeOperation evaluate
                ? ((RegisterInputNode)evaluate.Value).RegisterComponentKey.ComponentIndex
                : ((IHasComponentIndex)node).ComponentIndex;
            HlslTreeNode[] lanes = [.. instruction.OrderBy(Lane)];
            if (lanes.Select(Lane).Distinct().Count() != lanes.Length
                || lanes.Select(node => node.GetType()).Distinct().Count() != 1)
            {
                continue;
            }
            // Each write of the load's own lanes; the expressions around them are
            // recorded too, and hold other nodes.
            List<HlslTreeNode[]> written = [.. recording
                .Select(r => Broadcast(r.Nodes))
                .Where(nodes => nodes.All(lanes.Contains))];
            if (written.Count < 2)
            {
                continue;
            }
            return [lanes];
        }
        return null;
    }

    /// <summary>
    /// Names a vector-matrix product whose rows are written in more than one
    /// place as one read: `float2 t11 = mul(p, M).zw;` read as `t11.x / t11.y`,
    /// not `mul(p, M).z / mul(p, M).w`. fxc computes each row once either way;
    /// this is for the reader.
    /// </summary>
    private List<HlslTreeNode[]> ProductWrittenApart(
        HashSet<HlslTreeNode> readers,
        List<(HlslTreeNode[] Nodes, string Text)> recording,
        HashSet<HlslTreeNode> grouped,
        HashSet<HlslTreeNode> roots)
    {
        MatrixMultiplicationGrouper matrices = _grouper.MatrixMultiplicationGrouper;
        DotProductOperation[] dots = [.. readers.OfType<DotProductOperation>()
            // Grouped too: rows written as `mul(p, (float4x2)M)` beside the third's
            // `dot(p, transpose(M)[2])` are one product. A row written as it is
            // too, which then reads the name's lane.
            .Where(dot => !dot.Outputs.Any(reader => reader is TempAssignmentNode)
                && matrices.MatrixRowRegister(dot) is int)];
        var taken = HlslTreeNode.NewNodeSet();
        foreach (DotProductOperation dot in dots)
        {
            if (taken.Contains(dot))
            {
                continue;
            }
            DotProductOperation[] rows = [.. dots
                .Where(other => ReferenceEquals(other, dot) || matrices.AreRowsOfOneMatrix(dot, other))
                .OrderBy(other => matrices.MatrixRowRegister(other))];
            foreach (DotProductOperation row in rows)
            {
                taken.Add(row);
            }
            // Rows all written as they are need no name: it would only be copied.
            if (rows.Length < 2
                || rows.All(roots.Contains)
                || rows.Select(row => matrices.MatrixRowRegister(row)).Distinct().Count() != rows.Length)
            {
                continue;
            }
            int written = recording.Count(r => Broadcast(r.Nodes) is HlslTreeNode[] nodes
                && nodes.All(node => rows.Contains(node)));
            if (written < 2)
            {
                continue;
            }
            return [[.. rows]];
        }
        return null;
    }

    // Whether recomputing the node costs fxc an instruction (it does not CSE these).
    private static bool CostsAnInstruction(HlslTreeNode node)
    {
        return node is LoadStructuredNode
            or TextureLoadOutputNode
            // A mov from x0 at each read.
            or IndexableTempLoadNode
            or SamplePositionNode
            or NormalizeOutputNode
            or ReflectOutputNode
            or MatrixMultiplyOutputNode
            or PartialDerivativeXOperation
            or PartialDerivativeYOperation
            or FilterWidthOperation;
    }

    // Operations and call-like multi-output nodes; register reads and variables
    // already have names, as has an element's component picked by a counter
    // (`k[j][i]`), which is no longer than a name and its own declaration.
    private static bool IsNameable(HlslTreeNode node)
    {
        if (node is VectorComponentNode { Vector.Inputs: var lanes }
            && lanes.All(lane => lane is RelativeAddressNode))
        {
            return false;
        }
        // A test only selects of two instructions or more read: `bool t1 = dot(a, b)
        // < 0;`, then `t1 ? -b : b` for each. Not a mask another reader takes as bits.
        if (node is ComparisonNode)
        {
            return node.Outputs.Select(reader => reader.SourceInstruction).Distinct().Count() >= 2
                && node.Outputs.All(reader => reader is MoveConditionalOperation select
                && ReferenceEquals(select.Inputs[0], node)
                && !ReferenceEquals(select.Inputs[1], node) && !ReferenceEquals(select.Inputs[2], node));
        }
        return node is Operation
            or TextureLoadOutputNode
            or ResourceLoadNode
            or NormalizeOutputNode
            or ReflectOutputNode
            or MatrixMultiplyOutputNode
            or LitOutputNode
            or MatrixBlendNode
            // A local array's element is a mov from x0 each time it is read.
            or IndexableTempLoadNode
            or ConstantNode
            && !NodeCompiler.IsColorIndex(node);
    }

    // All occurrences of text that repeats past the budget from different nodes.
    private List<HlslTreeNode[]> TextRepeats(
        List<(HlslTreeNode[] Nodes, string Text)> recording,
        HashSet<HlslTreeNode> grouped,
        HashSet<HlslTreeNode> roots)
    {
        // Each instance of an instanced fork phase computes its own copy: one name
        // over the copies makes the recompile one phase, unrolled (hull factors
        // from `16 * tessFactor` went 17 instructions to 27).
        return recording
            .GroupBy(r => (r.Text, Instance: ComputedInForkInstance(r.Nodes)))
            // Text written once or short repeats nothing worth naming.
            .Where(g => (g.Count() - 1) * g.Key.Text.Length >= RepeatedTextBudget)
            .Select(g => (Occurrences: g.Select(r => new NodeList(Broadcast(r.Nodes)))
                    .Distinct().Select(n => n.Nodes).ToList(),
                Repeated: (g.Count() - 1) * g.Key.Text.Length, g.Key.Text))
            .Where(r => r.Occurrences.Count > 1)
            // All one width: Broadcast can shrink one occurrence to a single node.
            .Where(r => r.Occurrences.All(nodes => nodes.Length == r.Occurrences[0].Length))
            .Where(r => r.Occurrences.All(nodes =>
                nodes.All(n => IsNameable(n) && !roots.Contains(n) && !grouped.Contains(n))))
            .Where(r => r.Occurrences[0].Any(n => n is not ConstantNode))
            .Where(r => r.Occurrences.All(nodes =>
                nodes.Distinct(ReferenceEqualityComparer.Instance).Count() == nodes.Length))
            .OrderByDescending(r => r.Repeated)
            // Equal repeats by their text, not the order compiling met them: an
            // operand compiled before min's operands are put in order.
            .ThenBy(r => r.Text, StringComparer.Ordinal)
            .Select(r => r.Occurrences)
            .FirstOrDefault();
    }

    /// <summary>
    /// Reorders occurrence components into the value's own order, not the swizzle
    /// the first reader used, so the name is not a permutation of the value.
    /// </summary>
    private List<HlslTreeNode[]> InWrittenOrder(List<HlslTreeNode[]> occurrences)
    {
        HlslTreeNode[] first = occurrences[0];
        if (first.Length < 2)
        {
            return occurrences;
        }
        int[] order = null;
        // Matrix rows in matrix order, so the dots regroup into one mul.
        int?[] rows = [.. first.Select(n => n is DotProductOperation dot
            && first.All(other => ReferenceEquals(other, n)
                || (other is DotProductOperation otherDot && _grouper.MatrixMultiplicationGrouper.AreRowsOfOneMatrix(dot, otherDot)))
            ? _grouper.MatrixMultiplicationGrouper.MatrixRowRegister(dot)
            : null)];
        // A normalize by the input lane each component divides; fxc may store it rotated.
        int?[] lanes = first[0] is NormalizeOutputNode firstNormalize
            ? LanesOf(firstNormalize.Inputs)
            : null;
        int?[] normalized = [.. first.Select(n => lanes != null
            && n is NormalizeOutputNode normalize
            && normalize.ComponentIndex < lanes.Length
            && first.All(other => other is NormalizeOutputNode o && o.Inputs.SequenceEqual(normalize.Inputs))
            ? lanes[normalize.ComponentIndex]
            : null)];
        if (rows.All(r => r != null) && rows.Distinct().Count() == first.Length)
        {
            order = [.. Enumerable.Range(0, first.Length).OrderBy(i => rows[i])];
        }
        // A derivative by the lane of the variable it derives: fxc takes it rotated
        // for a cross, `ddx_fine(t2.yzx)` read back as `.zxy`.
        else if (first.All(n => n is PartialDerivativeXOperation or PartialDerivativeYOperation
                && n.GetType() == first[0].GetType())
            && _derivedVectors.FirstOrDefault(vector => first.All(n => vector.Contains(n.Inputs[0])))
                is TempVariableNode[] derived
            && first.Select(n => n.Inputs[0]).Distinct(ReferenceEqualityComparer.Instance).Count() == first.Length)
        {
            order = [.. Enumerable.Range(0, first.Length).OrderBy(i => Array.IndexOf(derived, first[i].Inputs[0]))];
        }
        else if (normalized.All(c => c != null) && normalized.Distinct().Count() == first.Length)
        {
            order = [.. Enumerable.Range(0, first.Length).OrderBy(i => normalized[i])];
        }
        else if (first.All(n => n is IHasComponentIndex)
            && first.Select(n => ((IHasComponentIndex)n).ComponentIndex).Distinct().Count() == first.Length
            && first.Select(n => n.GetType()).Distinct().Count() == 1)
        {
            order = [.. Enumerable.Range(0, first.Length)
                .OrderBy(i => ((IHasComponentIndex)first[i]).ComponentIndex)];
        }
        else if (InLoadOrder(first) is HlslTreeNode[] loadOrder && !ReferenceEquals(loadOrder, first))
        {
            order = [.. loadOrder.Select(lane => Array.IndexOf(first, lane))];
        }
        else if (first[0].SourceInstruction != 0
            && first.All(n => HlslTreeNode.IsSameInstruction(n, first[0]))
            && first.Select(n => n.SourceComponent).Distinct().Count() == first.Length)
        {
            // By lanes read where all distinct (fxc may write rotated), else lanes written.
            int?[] read = LanesRead(first);
            order = read.All(c => c != null) && read.Distinct().Count() == first.Length
                ? [.. Enumerable.Range(0, first.Length).OrderBy(i => read[i])]
                : [.. Enumerable.Range(0, first.Length).OrderBy(i => first[i].SourceComponent)];
        }
        if (order == null || order.SequenceEqual(Enumerable.Range(0, first.Length)))
        {
            return occurrences;
        }
        return [.. occurrences.Select(occurrence => order.Select(i => occurrence[i]).ToArray())];
    }

    /// <summary>
    /// Renumbers hoisted variables in writing order; outer repeats are named first,
    /// so creation order is roughly the reverse.
    /// </summary>
    private List<HlslTreeNode[]> Renumber(List<HlslTreeNode[]> assignments, IList<HlslTreeNode[]> registerGroups = null)
    {
        List<HlslTreeNode[]> sorted = TempAssignmentOrder.Sort(InReadOrder(assignments, registerGroups));
        // A group's variables in order: one, but a rerolled loop's accumulators.
        List<List<int>> variables = [.. sorted.Select(group => group
            .Select(a => ((TempAssignmentNode)a).TempVariable.DeclarationIndex.Value)
            .Distinct()
            .ToList())];
        Queue<int> indices = new(variables.SelectMany(v => v).OrderBy(index => index));
        for (int i = 0; i < sorted.Count; i++)
        {
            Dictionary<int, int> renumbered = variables[i].ToDictionary(index => index, _ => indices.Dequeue());
            foreach (TempAssignmentNode assignment in sorted[i].Cast<TempAssignmentNode>())
            {
                assignment.TempVariable.DeclarationIndex = renumbered[assignment.TempVariable.DeclarationIndex.Value];
            }
        }
        return sorted;
    }

    /// <summary>
    /// Sorts resource reads among themselves by text, in their existing slots, so
    /// fxc's scheduling of independent samples does not flip between round trips.
    /// </summary>
    private List<HlslTreeNode[]> InReadOrder(List<HlslTreeNode[]> assignments, IList<HlslTreeNode[]> registerGroups)
    {
        List<int> places = [.. Enumerable.Range(0, assignments.Count).Where(i => IsResourceRead(assignments[i]))];
        if (places.Count < 2)
        {
            return assignments;
        }
        // Where each is first read: what the statement writes, then the other
        // names, as the source wrote them (`lerp(a, b)` samples a first).
        string readers = string.Join("\n", (registerGroups ?? [])
            .Concat(Enumerable.Range(0, assignments.Count).Where(i => !places.Contains(i)).Select(i => assignments[i]))
            .Select(group => _compiler.Measure([group.Select(a => a is TempAssignmentNode assignment ? assignment.Value : a)]).Recording[^1].Text));
        int FirstRead(HlslTreeNode[] group)
        {
            Match read = Regex.Match(readers,
                $@"(?<![\w.]){Regex.Escape(_registers.TemporaryPrefix)}{((TempAssignmentNode)group[0]).TempVariable.DeclarationIndex}\b");
            return read.Success ? read.Index : int.MaxValue;
        }
        string Text(HlslTreeNode[] group) =>
            _compiler.Measure([group.Select(a => ((TempAssignmentNode)a).Value)]).Recording[^1].Text;
        // Reads alike but for the names they read sort by text only by their
        // numbers; those go where they are first read.
        var names = new Regex($@"(?<![\w.]){Regex.Escape(_registers.TemporaryPrefix)}\d+\b");
        List<HlslTreeNode[]> reads = [.. places
            .Select(i => assignments[i])
            .OrderBy(group => names.Replace(Text(group), _registers.TemporaryPrefix), StringComparer.Ordinal)
            .ThenBy(FirstRead)
            .ThenBy(Text, StringComparer.Ordinal)];
        List<HlslTreeNode[]> ordered = [.. assignments];
        for (int k = 0; k < places.Count; k++)
        {
            ordered[places[k]] = reads[k];
        }
        return ordered;
    }

    private static bool IsResourceRead(HlslTreeNode[] group)
    {
        return group.All(a => a is TempAssignmentNode { Value: TextureLoadOutputNode or ResourceLoadNode or LoadStructuredNode });
    }

    // A node broadcast to every component counts as one node.
    private static HlslTreeNode[] Broadcast(HlslTreeNode[] nodes)
    {
        return nodes.All(n => SameValue(n, nodes[0])) ? [nodes[0]] : nodes;
    }

    private static bool SameValue(HlslTreeNode a, HlslTreeNode b)
    {
        return ReferenceEquals(a, b)
            || (a is ConstantNode ca && b is ConstantNode cb && ca.Value == cb.Value);
    }

    // Grouping key; equal constants compare equal.
    private readonly struct NodeList(HlslTreeNode[] nodes) : IEquatable<NodeList>
    {
        public HlslTreeNode[] Nodes { get; } = nodes;

        public bool Equals(NodeList other)
        {
            return Nodes.Length == other.Nodes.Length
                && Nodes.Zip(other.Nodes).All(pair => SameValue(pair.First, pair.Second));
        }

        public override bool Equals(object obj)
        {
            return obj is NodeList other && Equals(other);
        }

        public override int GetHashCode()
        {
            var hash = new HashCode();
            foreach (HlslTreeNode node in Nodes)
            {
                hash.Add(node is ConstantNode constant
                    ? constant.Value.GetHashCode()
                    : ReferenceEqualityComparer.Instance.GetHashCode(node));
            }
            return hash.ToHashCode();
        }
    }

    private TempVariableNode[] CreateTempVariables(IList<HlslTreeNode> nodes)
    {
        TempVariableNode[] variables = _compiler.CreateTempVariables(nodes.Count);
        ApplyValueTypes(variables, nodes);
        if (_compiler.WholeStructuredElement(nodes) is RegisterKey buffer)
        {
            foreach (TempVariableNode variable in variables)
            {
                variable.StructuredElementOf = buffer;
            }
        }
        return variables;
    }

    /// <summary>
    /// Types variables from the values they will hold; a type holds only if every
    /// component has it.
    /// </summary>
    private void ApplyValueTypes(TempVariableNode[] variables, IList<HlslTreeNode> nodes)
    {
        // A select the type pass recorded nothing for is what its arms are.
        bool isInteger = nodes.All(node => ValueTypes.IsIntegerValue(node)
            ?? (node is MoveConditionalOperation && SelectsIntegerArms(node)));
        bool isBits = nodes.All(node => ValueTypes.IsBitsVariable(node, isInteger));
        // The node cannot tell a double; the parser's record of double writes does.
        bool isDouble = !isInteger && nodes.All(_doubleValues.Contains);
        // Bits are a float's, never uint.
        // Or a bitwise operation whose text is uint already, of a declared uint input
        // (`uint t0 = id.x & 255;`), that no reader takes signed.
        // A raw buffer's Load returns uint, its bits or not, unless read signed.
        bool isRawLoad = nodes.All(node => node is LoadStructuredNode { IsRaw: true, IsGroupShared: false });
        bool isUnsigned = isInteger && (!isBits || isRawLoad)
            && nodes.All(node => ValueTypes.IsUnsignedValue(node) ?? (isRawLoad || IsUnsignedBitwiseText(node)));
        // A condition only conditions read (as HoldsOnlyACondition in the finalizer).
        bool isBool = nodes.All(node => node is ComparisonNode or LogicalAndOperation or LogicalOrOperation
                or GreaterEqualOperation
            && node.Outputs.Count != 0
            && node.Outputs.All(reader => (reader is MoveConditionalOperation select
                    && ReferenceEquals(select.Condition, node))
                || reader is LogicalAndOperation or LogicalOrOperation));
        foreach (TempVariableNode variable in variables)
        {
            variable.IsInteger = isInteger;
            variable.IsBits = isBits;
            variable.IsUnsigned = isUnsigned;
            variable.IsDouble = isDouble;
            variable.IsBool = isBool;
            variable.MatrixTypeName = nodes is [MatrixBlendNode blend] ? blend.TypeName : null;
        }
    }

    /// <summary>
    /// Names each reachable resinfo call as one variable for its GetDimensions out
    /// parameters.
    /// </summary>
    private List<HlslTreeNode[]> NameResourceInfo(IList<HlslTreeNode> order)
    {
        var assignments = new List<HlslTreeNode[]>();
        var named = HlslTreeNode.NewNodeSet();
        foreach (ResourceInfoNode info in order.OfType<ResourceInfoNode>())
        {
            if (named.Contains(info) || info.NamedAs != null)
            {
                continue;
            }
            List<ResourceInfoNode> call = [.. order.OfType<ResourceInfoNode>()
                .Where(other => other.NamedAs == null && IsSameResourceInfoCall(info, other))
                .OrderBy(other => other.InfoComponent)];
            foreach (ResourceInfoNode component in call)
            {
                named.Add(component);
            }

            // The overload sets the variable's width. The no-mip form has 1 (1D),
            // 2 (2D, cube) or 3 (arrays, 3D) components; reading past that (e.g. the
            // mip count) needs the 4-wide mip form.
            ResourceDimension? dimension = _registers
                .GetTextureDefinition(info.Resource.RegisterComponentKey.RegisterKey)?.Dimension;
            bool hasDepth = dimension is ResourceDimension.Texture2DArray
                or ResourceDimension.TextureCubeArray or ResourceDimension.Texture3D;
            bool is1D = dimension == ResourceDimension.Texture1D;
            int noMipComponents = is1D ? 1 : hasDepth ? 3 : 2;
            bool mipForm = !IsConstantZero(info.MipLevel)
                || call.Any(c => c.InfoComponent >= noMipComponents);
            // Multisampled: width, height[, elements], sample count; no mip level.
            ResourceInfoNode sampleCount = call.FirstOrDefault(c => c.IsSampleCount);
            bool multisampled = sampleCount != null
                || dimension is ResourceDimension.Texture2DmsArray or ResourceDimension.Texture2Dms;
            // The mip count, resinfo's w, follows the sizes: `uint3 t0;` for a 2D
            // texture's width, height and levels, not a uint4 with z unused.
            bool levelsFollow = !info.IsBuffer && !multisampled && mipForm && !hasDepth
                && !call.Any(c => c.InfoComponent >= noMipComponents && c.InfoComponent < 3);
            int Slot(ResourceInfoNode component) =>
                levelsFollow && component.InfoComponent == 3 ? noMipComponents : component.InfoComponent;
            TempVariableNode[] variables = _compiler.CreateTempVariables(
                info.IsBuffer ? (info.ReportsStride ? 2 : 1)
                : sampleCount != null ? sampleCount.SampleCountComponent + 1
                // The sample count is in the overload even when not read.
                : dimension == ResourceDimension.Texture2DmsArray ? 4
                : dimension == ResourceDimension.Texture2Dms ? 3
                : levelsFollow ? noMipComponents + 1
                : mipForm ? 4
                : noMipComponents);
            foreach (TempVariableNode variable in variables)
            {
                // GetDimensions' integer out parameters are uint.
                variable.IsInteger = info.ReturnType == D3D10ResInfoReturnType.Uint;
                variable.IsUnsigned = variable.IsInteger;
            }
            assignments.Add([.. call.Select(component =>
            {
                TempVariableNode variable = variables[Slot(component)];
                component.NamedAs = variable;
                // A float sampleinfo beside a uint resinfo (fxc folds the count's utof
                // into it) shares the uint call: its readers convert the count.
                if (variable.IsInteger && component.ReturnType != D3D10ResInfoReturnType.Uint)
                {
                    var converted = new ConvertOperation(variable, "float") { SourceUnsigned = true };
                    foreach (HlslTreeNode reader in component.Outputs.ToArray())
                    {
                        for (int i = 0; i < reader.Inputs.Count; i++)
                        {
                            if (ReferenceEquals(reader.Inputs[i], component))
                            {
                                reader.Inputs[i] = converted;
                                converted.Outputs.Add(reader);
                            }
                        }
                        component.Outputs.Remove(reader);
                    }
                    return (HlslTreeNode)new TempAssignmentNode(variable, component);
                }
                return (HlslTreeNode)NameSubexpression(component, variable);
            })]);
        }
        return assignments;
    }

    /// <summary>
    /// Names each reachable tiled-resource access that writes a status: the status
    /// is an out argument, so the call is written once, into a variable, and the
    /// status read from its own. The access reads no state, so naming it where a
    /// statement first reaches it is as good as at the instruction.
    /// </summary>
    private List<HlslTreeNode[]> NameTiledAccesses(IList<HlslTreeNode> order)
    {
        var assignments = new List<HlslTreeNode[]>();
        var named = HlslTreeNode.NewNodeSet();
        foreach (HlslTreeNode node in order)
        {
            TiledStatusNode status = node as TiledStatusNode ?? TiledStatusNode.Of(node);
            if (status == null || status.NamedAs != null || !named.Add(status))
            {
                continue;
            }
            List<HlslTreeNode> access = [.. status.Inputs.Where(input => ReferenceEquals(TiledStatusNode.Of(input), status))];
            status.NamedAs = new TempVariableNode { IsInteger = true, IsUnsigned = true, VariableSize = 1 };
            TempVariableNode[] texel = _compiler.CreateTempVariables(access.Count);
            ApplyValueTypes(texel, [.. access]);
            // One structured load can span float and integer members: an integer
            // variable holding the floats' bits keeps both.
            if (access.Any(c => ValueTypes.IsIntegerValue(c) == true)
                && access.Any(c => ValueTypes.IsIntegerValue(c) != true))
            {
                foreach (TempVariableNode variable in texel)
                {
                    variable.IsInteger = true;
                    variable.IsBits = true;
                    variable.IsUnsigned = false;
                }
            }
            assignments.Add([.. access.Select((component, i) => (HlslTreeNode)NameSubexpression(component, texel[i]))]);
        }
        return assignments;
    }

    /// <summary>
    /// Names each reachable Consume call as one variable for the whole element.
    /// </summary>
    private List<HlslTreeNode[]> NameConsumes(IList<HlslTreeNode> order)
    {
        var assignments = new List<HlslTreeNode[]>();
        var named = HlslTreeNode.NewNodeSet();
        // In instruction order: each call takes the next element, and the graph
        // does not order independent calls.
        foreach (ConsumeNode consume in order.OfType<ConsumeNode>()
            .OrderBy(candidate => candidate.Slot.SourceInstruction))
        {
            if (named.Contains(consume) || consume.NamedAs != null)
            {
                continue;
            }
            // One call is one slot (one imm_atomic_consume).
            List<ConsumeNode> call = [.. order.OfType<ConsumeNode>()
                .Where(other => other.NamedAs == null
                    && ReferenceEquals(other.Slot, consume.Slot))
                .OrderBy(other => other.ComponentIndex)];
            foreach (ConsumeNode component in call)
            {
                named.Add(component);
            }
            // The whole element, remembered by slot, so a second statement reading
            // the call does not consume again.
            if (!_consumeVariables.TryGetValue(consume.Slot, out TempVariableNode[] variables))
            {
                // A struct may be wider than a register: one per dword of the element.
                RegisterKey consumeBuffer = consume.Buffer.RegisterComponentKey.RegisterKey;
                variables = _compiler.CreateTempVariables(Math.Max(
                    _registers.GetStructuredBufferComponents(consumeBuffer),
                    _registers.GetStructuredElementWords(consumeBuffer)));
                // Each member typed from the component read, so float readers
                // reinterpret bits; together, a float member made a uint one `asint`.
                foreach (ConsumeNode component in call)
                {
                    ApplyValueTypes([variables[component.ComponentIndex]], [component]);
                }
                RegisterKey consumedKey = consume.Buffer.RegisterComponentKey.RegisterKey;
                if (_registers.FindStructuredMemberRuns(consumedKey, "t", 0, [0]) != null)
                {
                    foreach (TempVariableNode variable in variables)
                    {
                        variable.StructuredElementOf = consumedKey;
                    }
                }
                _consumeVariables[consume.Slot] = variables;
                // Only the statement that names it first writes the call.
                assignments.Add([.. call.Select(component =>
                {
                    TempVariableNode variable = variables[component.ComponentIndex];
                    component.NamedAs = variable;
                    return (HlslTreeNode)NameSubexpression(component, variable);
                })]);
                continue;
            }
            foreach (ConsumeNode component in call)
            {
                component.NamedAs = variables[component.ComponentIndex];
            }
        }
        return assignments;
    }

    /// <summary>
    /// Names each double split into words as one variable: `asuint(double, ...)`
    /// only has an out-parameter form.
    /// </summary>
    private List<HlslTreeNode[]> NameDoubleBits(IList<HlslTreeNode> order)
    {
        var assignments = new List<HlslTreeNode[]>();
        var named = HlslTreeNode.NewNodeSet();
        foreach (DoubleBitsNode bits in order.OfType<DoubleBitsNode>())
        {
            if (named.Contains(bits) || bits.NamedAs != null)
            {
                continue;
            }
            List<DoubleBitsNode> call = [.. order.OfType<DoubleBitsNode>()
                .Where(other => other.NamedAs == null
                    && ReferenceEquals(other.Value, bits.Value))
                .OrderBy(other => other.ComponentIndex)];
            foreach (DoubleBitsNode component in call)
            {
                named.Add(component);
            }
            // Always both words, remembered by the double so the call is made once.
            if (!_doubleBitsVariables.TryGetValue(bits.Value, out TempVariableNode[] variables))
            {
                variables = _compiler.CreateTempVariables(2);
                foreach (TempVariableNode variable in variables)
                {
                    // Bits, so a float reader reinterprets.
                    variable.IsInteger = true;
                    variable.IsUnsigned = true;
                    variable.IsBits = true;
                }
                _doubleBitsVariables[bits.Value] = variables;
                assignments.Add([.. call.Select(component =>
                {
                    TempVariableNode variable = variables[component.ComponentIndex];
                    component.NamedAs = variable;
                    return (HlslTreeNode)NameSubexpression(component, variable);
                })]);
                continue;
            }
            foreach (DoubleBitsNode component in call)
            {
                component.NamedAs = variables[component.ComponentIndex];
            }
        }
        return assignments;
    }

    private static bool IsSameResourceInfoCall(ResourceInfoNode a, ResourceInfoNode b)
    {
        // resinfo and sampleinfo of one call may differ in return type.
        return (a.ReturnType == b.ReturnType || a.IsSampleCount != b.IsSampleCount)
            && a.Resource.RegisterComponentKey.RegisterKey.Equals(b.Resource.RegisterComponentKey.RegisterKey)
            && (ReferenceEquals(a.MipLevel, b.MipLevel)
                || (a.MipLevel is ConstantNode ca && b.MipLevel is ConstantNode cb && ca.Value == cb.Value));
    }

    private static bool IsConstantZero(HlslTreeNode node)
    {
        return node is ConstantNode constant && constant.Value == 0;
    }

    /// <summary>
    /// Names the candidates, the components of one operation together; named one
    /// by one, a vector instruction could never be regrouped.
    /// </summary>
    // Every reader of each sits beside a reader of the other: another lane of the
    // same instruction, at the same operand.
    private static bool IsReadAsSiblingLane(HlslTreeNode a, HlslTreeNode b)
    {
        static bool Beside(HlslTreeNode value, HlslTreeNode other) =>
            value.Outputs.Count != 0 && value.Outputs.All(reader =>
                reader is Operation && reader.SourceInstruction != 0
                && other.Outputs.Any(otherReader =>
                    !ReferenceEquals(otherReader, reader)
                    && HlslTreeNode.IsSameInstruction(otherReader, reader)
                    && otherReader.SourceComponent != reader.SourceComponent
                    && otherReader.Inputs.IndexOf(other) == reader.Inputs.IndexOf(value)));
        return Beside(a, b) && Beside(b, a);
    }

    // Alike sums of unrelated work in different instructions (an unrolled kernel's
    // samples, which fxc packs into lanes of one register), each read only apart
    // from the other: nothing reads both. Named together they are a constructor
    // whose lanes sit where neither reader wants them, and fxc moves them back
    // lane by lane. One instruction's lanes stay together: a blend fxc folded a
    // term into one lane of is still the blend.
    private static bool IsPackedApart(HlslTreeNode a, HlslTreeNode b)
    {
        return a is AddOperation or MultiplyAddOperation && b is AddOperation or MultiplyAddOperation
            && !HlslTreeNode.IsSameInstruction(a, b)
            && a.Outputs.Count != 0 && b.Outputs.Count != 0
            && !a.Outputs.Any(reader => b.Outputs.Contains(reader))
            // Of other work: each reads an instruction the other does not. A
            // vector's own lanes, a cross product's read apart, read the same ones.
            && !OperandInstructions(a).SetEquals(OperandInstructions(b));
    }

    // The other instructions a lane reads, through the parts of its own (a mad
    // read back as a sum of a product) and of templates.
    private static HashSet<int> OperandInstructions(HlslTreeNode lane)
    {
        var instructions = new HashSet<int>();
        var pending = new Stack<HlslTreeNode>(lane.Inputs);
        var seen = HlslTreeNode.NewNodeSet();
        while (pending.Count != 0)
        {
            HlslTreeNode node = pending.Pop();
            if (!seen.Add(node))
            {
                continue;
            }
            // A template's node has no instruction: through it too.
            if (node.SourceInstruction == 0 || node.SourceInstruction == lane.SourceInstruction)
            {
                foreach (HlslTreeNode input in node.Inputs)
                {
                    pending.Push(input);
                }
                continue;
            }
            instructions.Add(node.SourceInstruction);
        }
        return instructions;
    }

    /// <summary>
    /// A lane written as it is, named with its instruction's other lanes (a load's,
    /// or a select's whose lane is read again), is the variable's lane in its
    /// statement.
    /// </summary>
    private static void ReadNamedRootLoads(List<HlslTreeNode[]> named, IList<HlslTreeNode[]> registerGroups,
        HashSet<HlslTreeNode> roots)
    {
        foreach (TempAssignmentNode assignment in named.SelectMany(group => group).OfType<TempAssignmentNode>())
        {
            if (assignment.Value is not (LoadStructuredNode or Operation) || !roots.Remove(assignment.Value))
            {
                continue;
            }
            ReplaceRoot(registerGroups, assignment.Value, assignment.TempVariable);
        }
    }

    // A statement writer reads its groups back after naming.
    private static void ReplaceRoot(IList<HlslTreeNode[]> registerGroups, HlslTreeNode root, HlslTreeNode variable)
    {
        for (int g = 0; g < registerGroups.Count; g++)
        {
            registerGroups[g] = [.. registerGroups[g].Select(node => ReferenceEquals(node, root) ? variable : node)];
        }
    }

    /// <summary>
    /// Whether a lane of another instruction would join the group where both
    /// instructions have other lanes still to name: alike in shape, the two halves
    /// of a bloom's diagonal taps (`mad r3.xyzw, texel.xyxy, (1, -1, -1, 1), uv`)
    /// took in the first tap's two lanes instead of their own, and fxc made the
    /// one mad two.
    /// </summary>
    private static bool JoinsAnotherInstructionsLanes(HlslTreeNode candidate, HlslTreeNode other,
        List<HlslTreeNode> candidates, HashSet<HlslTreeNode> named)
    {
        if (candidate.SourceInstruction == 0 || other.SourceInstruction == 0
            || HlslTreeNode.IsSameInstruction(candidate, other))
        {
            return false;
        }
        bool HasSiblings(HlslTreeNode lane) => candidates.Any(sibling => !ReferenceEquals(sibling, lane)
            && !ReferenceEquals(sibling, candidate) && !named.Contains(sibling)
            && HlslTreeNode.IsSameInstruction(sibling, lane));
        return HasSiblings(candidate) && HasSiblings(other);
    }

    private List<HlslTreeNode[]> NameCandidates(List<HlslTreeNode> candidates,
        HashSet<HlslTreeNode> reachable, HashSet<HlslTreeNode> roots)
    {
        var nodeGrouper = new NodeGrouper(_registers);
        var assignments = new List<HlslTreeNode[]>();
        var named = HlslTreeNode.NewNodeSet();
        foreach (HlslTreeNode candidate in candidates)
        {
            if (!named.Add(candidate))
            {
                continue;
            }

            // A value added to one lane of an input read, the vector derived as a
            // whole: named as that vector, not the one lane.
            if (DerivedVector(candidate, reachable) is (HlslTreeNode[] lanes, List<HlslTreeNode> derivatives))
            {
                ((AddOperation)candidate).IsLaneOfARead = true;
                TempVariableNode[] laneVariables = CreateTempVariables(lanes);
                _derivedVectors.Add(laneVariables);
                foreach (HlslTreeNode derivative in derivatives)
                {
                    HlslTreeNode operand = derivative.Inputs[0];
                    int at = Array.FindIndex(lanes, node => ReferenceEquals(node, operand)
                        || node is RegisterInputNode read && operand is RegisterInputNode other
                            && read.RegisterComponentKey.Equals(other.RegisterComponentKey));
                    operand.Outputs.Remove(derivative);
                    derivative.Inputs[0] = laneVariables[at];
                    laneVariables[at].Outputs.Add(derivative);
                }
                assignments.Add([.. lanes.Select((node, i) => (HlslTreeNode)new TempAssignmentNode(laneVariables[i], node))]);
                continue;
            }

            List<HlslTreeNode> group = [candidate];
            foreach (HlslTreeNode other in candidates)
            {
                if (group.Count == 4 || named.Contains(other))
                {
                    continue;
                }
                // Groupable with the first, made by the same instruction, or read as
                // lanes of one (three dp3s into r3.xyz, then `min r0.xyz, r3.xyz`);
                // never one computed from another lane of the group (e.g. `mul r1.x,
                // 2, r1.x`), or its initializer reads the variable it declares. The
                // graph walks last: most pairs fail the cheaper tests. Not lanes of
                // two fork instances: each edge naming its own copy is what fxc folds
                // back into one instanced phase (a quad's edge factors, 37
                // instructions, were 63 as `float2 t0` across two edges).
                if ((nodeGrouper.CanGroupComponents(candidate, other)
                        || HlslTreeNode.IsSameInstruction(candidate, other)
                        || IsReadAsSiblingLane(candidate, other)
                        // A product's lane whose add of zero fxc folded, beside the
                        // lanes it was added with.
                        || nodeGrouper.ZeroAddedLanes([.. group.Append(other).OrderBy(node => node.SourceComponent)])
                            is { } zeroAdded && zeroAdded.Count == group.Count + 1)
                    && !IsPackedApart(candidate, other)
                    && !JoinsAnotherInstructionsLanes(candidate, other, candidates, named)
                    && ForkInstanceOf([candidate]) == ForkInstanceOf([other])
                    && !other.IsInputOf(group) && !group.Any(member => member.IsInputOf(other)))
                {
                    group.Add(other);
                    named.Add(other);
                }
            }

            // Add the instruction's other lanes, or a lane read once is recomputed
            // inline; only where they form one vector expression, not packed scalars.
            // A _pp lane is read through its half cast, which no instruction made.
            static bool IsHalfCast(HlslTreeNode node) => node is ConvertOperation { TargetType: "half" };
            static HlslTreeNode Lane(HlslTreeNode node) => node is ConvertOperation { TargetType: "half" } cast ? Computed(cast) : node;
            if (group.All(node => Lane(node) is Operation && HlslTreeNode.IsSameInstruction(Lane(node), Lane(candidate)))
                && group.Select(node => Lane(node).SourceComponent).Distinct().Count() == group.Count)
            {
                List<HlslTreeNode> widened = [.. group];
                foreach (HlslTreeNode other in reachable)
                {
                    if (widened.Count < 4
                        && other is Operation
                        && IsHalfCast(other) == IsHalfCast(candidate)
                        && HlslTreeNode.IsSameInstruction(Lane(other), Lane(candidate))
                        && !named.Contains(other)
                        // A load's lane the statement writes as it is goes in too, and
                        // the statement reads the name (`float4(lerp(t1.xyz, ...),
                        // t1.w)`), not a second load of the element for `.w`.
                        && (!roots.Contains(other) || other is LoadStructuredNode
                            // Written as it is and read again (`o.w = t0.w` beside
                            // `t0.w >= limit`): the name is read both times.
                            || other.Outputs.Any(reachable.Contains))
                        && !widened.Any(node => Lane(node).SourceComponent == Lane(other).SourceComponent))
                    {
                        widened.Add(other);
                    }
                }
                if (widened.Count > group.Count)
                {
                    HlslTreeNode[] ordered = [.. widened.OrderBy(node => Lane(node).SourceComponent)];
                    string together = _compiler.Measure([ordered]).Recording[^1].Text;
                    // A literal vector (`+ float3(0, 0, 1)`) constructs no lanes.
                    if (!System.Text.RegularExpressions.Regex.IsMatch(together, @"\b(float|int|uint|half|double|bool)[234]\((?![-0-9., ]*\))")
                        && ReadsWholeVectors(together))
                    {
                        foreach (HlslTreeNode other in widened.Skip(group.Count))
                        {
                            named.Add(other);
                        }
                        group = [.. ordered];
                    }
                }
            }

            // The value's order, not discovery order (the walk runs backwards).
            group = [.. InWrittenOrder([[.. group]])[0]];
            HlslTreeNode[] divides = null;
            // A projection's w, shared by the divides of the other lanes, is named
            // with them: `float4 t0 = mul(v, M);`, then `t0.xyz / t0.w` once.
            if (group.Count == 1 && group[0] is MatrixMultiplyOutputNode { RowCount: 4, ComponentIndex: 3 } lane
                && lane.Lanes() is MatrixMultiplyOutputNode[] all
                // A z nothing reads (IdiomRecovery's projection without z) is named too.
                && all.All(row => row.Outputs.Count == 0 && !roots.Contains(row)
                    || reachable.Contains(row) && !roots.Contains(row)
                        && (!named.Contains(row) || ReferenceEquals(row, lane))))
            {
                divides = DivideToNameAfter(all, reachable, roots, named);
                group = [.. all];
                foreach (HlslTreeNode row in all)
                {
                    named.Add(row);
                }
            }
            else if (group.Count == 1 && !_registers.IsShaderModel3OrEarlier
                && DotsReadTogether(group[0], reachable, roots, named) is HlslTreeNode[] dots)
            {
                group = [.. dots];
                foreach (HlslTreeNode other in dots)
                {
                    named.Add(other);
                }
            }
            else if (WithSiblingRows([.. group], reachable, roots) is HlslTreeNode[] rows
                && rows.All(row => !named.Contains(row) || group.Contains(row, ReferenceEqualityComparer.Instance)))
            {
                group = [.. rows];
                foreach (HlslTreeNode row in rows)
                {
                    named.Add(row);
                }
            }
            TempVariableNode[] variables = CreateTempVariables(group);
            assignments.Add([.. group.Select((node, i) => (HlslTreeNode)NameSubexpression(node, variables[i]))]);
            if (divides != null)
            {
                TempVariableNode[] quotients = CreateTempVariables(divides);
                assignments.Add([.. divides.Select((node, i) => (HlslTreeNode)NameSubexpression(node, quotients[i]))]);
                foreach (HlslTreeNode divide in divides)
                {
                    named.Add(divide);
                }
            }
        }
        return assignments;
    }

    // The vectors named for their derivatives, each its lane variables in order.
    private readonly List<TempVariableNode[]> _derivedVectors = [];

    /// <summary>
    /// The vector a sum is one lane of, where only derivatives read it and their
    /// instructions' other lanes derive reads of the input register its other
    /// addend is a lane of: fxc's `add r0.yzw, r0.xxyz, v1.yyzx` over zeros in r0.yz
    /// before `deriv_rtx_fine r1.xyz, r0.yzwy` is `ddx_fine(p)` of `p = v1 +
    /// float3(0, h, 0)`, its lanes in the register's order. With the derivative
    /// lanes reading them.
    /// </summary>
    private static (HlslTreeNode[] Lanes, List<HlslTreeNode> Derivatives)? DerivedVector(
        HlslTreeNode candidate, HashSet<HlslTreeNode> reachable)
    {
        static bool IsDerivative(HlslTreeNode node) => node is PartialDerivativeXOperation or PartialDerivativeYOperation;
        if (candidate is not AddOperation sum || sum.Outputs.Count == 0 || !sum.Outputs.All(IsDerivative))
        {
            return null;
        }
        List<HlslTreeNode> derivatives = [];
        var reads = new Dictionary<RegisterComponentKey, HlslTreeNode>();
        HashSet<RegisterComponentKey> firstKeys = null;
        foreach (HlslTreeNode reader in sum.Outputs.Distinct(ReferenceEqualityComparer.Instance).Cast<HlslTreeNode>())
        {
            List<HlslTreeNode> mates = [.. reachable.Where(node => node.GetType() == reader.GetType()
                && (ReferenceEquals(node, reader) || HlslTreeNode.IsSameInstruction(node, reader)))];
            HashSet<RegisterComponentKey> keys = [];
            foreach (HlslTreeNode mate in mates)
            {
                if (ReferenceEquals(mate.Inputs[0], sum))
                {
                    continue;
                }
                if (mate.Inputs[0] is not RegisterInputNode read || read is IndexedResourceNode)
                {
                    return null;
                }
                keys.Add(read.RegisterComponentKey);
                reads.TryAdd(read.RegisterComponentKey, read);
            }
            firstKeys ??= keys;
            if (keys.Count == 0 || !keys.SetEquals(firstKeys))
            {
                return null;
            }
            derivatives.AddRange(mates);
        }
        RegisterKey register = firstKeys.First().RegisterKey;
        if (firstKeys.Any(key => !key.RegisterKey.Equals(register))
            || new[] { sum.Addend1, sum.Addend2 }.Where(addend => addend is RegisterInputNode read
                && read.RegisterComponentKey.RegisterKey.Equals(register)
                && !firstKeys.Contains(read.RegisterComponentKey)).ToList() is not [RegisterInputNode based]
            || firstKeys.Count + 1 > 4)
        {
            return null;
        }
        HlslTreeNode[] lanes = [.. reads.Values.Append(sum).OrderBy(lane => lane is RegisterInputNode read
            ? read.RegisterComponentKey.ComponentIndex : based.RegisterComponentKey.ComponentIndex)];
        return (lanes, derivatives);
    }

    private int? ForkInstanceOf(HlslTreeNode[] nodes)
    {
        foreach (HlslTreeNode node in nodes)
        {
            if (node.SourceInstruction > 0
                && node.SourceInstruction <= _phaseShader.Instructions.Count
                && _phaseShader.Instructions[node.SourceInstruction - 1] is D3D10Instruction { ForkInstance: int instance })
            {
                return instance;
            }
        }
        return null;
    }

    /// <summary>
    /// The fork instance a value was computed in, found under it where the value
    /// itself is no instruction's (a divide of a recovered projection's lanes).
    /// </summary>
    private int? ComputedInForkInstance(HlslTreeNode[] nodes)
    {
        int? own = ForkInstanceOf(nodes);
        if (own != null || !HasForkInstances())
        {
            return own;
        }
        HashSet<HlslTreeNode> seen = HlslTreeNode.NewNodeSet();
        var queue = new Queue<HlslTreeNode>(nodes);
        while (queue.Count != 0)
        {
            HlslTreeNode node = queue.Dequeue();
            if (!seen.Add(node))
            {
                continue;
            }
            if (ForkInstanceOf([node]) is int found)
            {
                return found;
            }
            foreach (HlslTreeNode input in node.Inputs)
            {
                queue.Enqueue(input);
            }
        }
        return null;
    }

    private ShaderModel _forkScanned;
    private bool _hasForkInstances;

    private bool HasForkInstances()
    {
        if (!ReferenceEquals(_forkScanned, _phaseShader))
        {
            _forkScanned = _phaseShader;
            _hasForkInstances = _phaseShader.Instructions.OfType<D3D10Instruction>()
                .Any(i => i.ForkInstance != null);
        }
        return _hasForkInstances;
    }

    private bool IsPrecise(HlslTreeNode node)
    {
        return node.SourceInstruction > 0
            && node.SourceInstruction <= _phaseShader.Instructions.Count
            && _phaseShader.Instructions[node.SourceInstruction - 1] is D3D10Instruction { PreciseMask: int mask }
            && (mask & (1 << node.SourceComponent)) != 0;
    }

    /// <summary>
    /// `precise` qualifies a variable, so each precise value read by something not
    /// precise (or written to a register) is named, and its variable is precise.
    /// </summary>
    private List<HlslTreeNode[]> NamePreciseValues(IList<HlslTreeNode[]> registerGroups,
        List<HlslTreeNode> order, HashSet<HlslTreeNode> roots)
    {
        if (!HasPreciseInstructions())
        {
            return [];
        }
        var assignments = new List<HlslTreeNode[]>();
        foreach (HlslTreeNode[] group in registerGroups)
        {
            List<int> lanes = [];
            for (int i = 0; i < group.Length; i++)
            {
                if (group[i] is TempAssignmentNode assignment)
                {
                    if (IsPrecise(assignment.Value))
                    {
                        assignment.TempVariable.IsPrecise = true;
                    }
                }
                else if (IsPrecise(group[i]) && group[i] is Operation)
                {
                    lanes.Add(i);
                }
            }
            if (lanes.Count == 0)
            {
                continue;
            }
            // A value in several lanes (`r0.xxxx`) is named once.
            HlslTreeNode[] values = [.. lanes.Select(i => group[i]).Distinct<HlslTreeNode>(ReferenceEqualityComparer.Instance)];
            TempVariableNode[] variables = CreateTempVariables(values);
            assignments.Add([.. values.Select((node, i) => (HlslTreeNode)NameSubexpression(node, variables[i]))]);
            foreach (TempVariableNode variable in variables)
            {
                variable.IsPrecise = true;
            }
            foreach (int lane in lanes)
            {
                group[lane] = variables[Array.FindIndex(values, value => ReferenceEquals(value, group[lane]))];
            }
        }
        HashSet<HlslTreeNode> reachable = HlslTreeNode.NewNodeSet();
        foreach (HlslTreeNode node in order)
        {
            reachable.Add(node);
        }
        List<HlslTreeNode> tops = [.. order.Where(node => node is Operation
            && !roots.Contains(node) && IsPrecise(node)
            && node.Outputs.Any(reader => reachable.Contains(reader) && !IsPrecise(reader)))];
        foreach (HlslTreeNode[] named in NameCandidates(tops, reachable, roots))
        {
            foreach (TempAssignmentNode assignment in named.OfType<TempAssignmentNode>())
            {
                assignment.TempVariable.IsPrecise = true;
            }
            assignments.Add(named);
        }
        return assignments;
    }

    // Asked for every statement written; the instructions are scanned once per phase.
    private ShaderModel _preciseScanned;
    private bool _hasPreciseInstructions;

    private bool HasPreciseInstructions()
    {
        if (!ReferenceEquals(_preciseScanned, _phaseShader))
        {
            _preciseScanned = _phaseShader;
            _hasPreciseInstructions = _phaseShader.Instructions.OfType<D3D10Instruction>()
                .Any(i => i.PreciseMask != 0);
        }
        return _hasPreciseInstructions;
    }

    // Number of distinct nodes in the expression.
    private static int CountReachable(HlslTreeNode node)
    {
        var seen = HlslTreeNode.NewNodeSet();
        var stack = new Stack<HlslTreeNode>();
        stack.Push(node);
        int count = 0;
        while (stack.Count != 0)
        {
            HlslTreeNode current = stack.Pop();
            if (!seen.Add(current))
            {
                continue;
            }
            count++;
            foreach (HlslTreeNode input in HlslTreeNode.TraversableInputs(current))
            {
                stack.Push(input);
            }
        }
        return count;
    }

    private static TempAssignmentNode NameSubexpression(HlslTreeNode node, TempVariableNode variable)
    {
        Rewire(node, variable);
        return new TempAssignmentNode(variable, node);
    }

    // Points the node's readers (all, or those in `among`) at the variable.
    private static void Rewire(HlslTreeNode node, TempVariableNode variable, HashSet<HlslTreeNode> among = null)
    {
        HlslTreeNode[] readers = node.Outputs.ToArray();
        foreach (HlslTreeNode reader in readers)
        {
            if (among != null && !among.Contains(reader))
            {
                continue;
            }
            for (int i = 0; i < reader.Inputs.Count; i++)
            {
                if (ReferenceEquals(reader.Inputs[i], node))
                {
                    reader.Inputs[i] = variable;
                    variable.Outputs.Add(reader);
                }
            }
            node.Outputs.Remove(reader);
        }
    }

    /// <summary>
    /// Output components grouped by declaration, not register: fxc packs several
    /// outputs into one register.
    /// </summary>
    private Dictionary<RegisterComponentKey, HlslTreeNode[]> GroupComponents(
        IEnumerable<KeyValuePair<RegisterComponentKey, HlslTreeNode>> outputsByComponent)
    {
        return GroupComponentsWithComponents(outputsByComponent)
            .ToDictionary(o => o.Key, o => o.Value.Nodes);
    }

    private Dictionary<RegisterComponentKey, int[]> GroupComponentMasks(
        IEnumerable<KeyValuePair<RegisterComponentKey, HlslTreeNode>> outputsByComponent)
    {
        return GroupComponentsWithComponents(outputsByComponent)
            .ToDictionary(o => o.Key, o => o.Value.Components);
    }

    private Dictionary<RegisterComponentKey, (int[] Components, HlslTreeNode[] Nodes)>
        GroupComponentsWithComponents(
            IEnumerable<KeyValuePair<RegisterComponentKey, HlslTreeNode>> outputsByComponent)
    {
        return outputsByComponent
            .GroupBy(o => (o.Key.RegisterKey, _registers.GetOutputDeclaration(o.Key).Semantic))
            .ToDictionary(
                o => o.OrderBy(c => c.Key.ComponentIndex).First().Key,
                o => (
                    o.OrderBy(c => c.Key.ComponentIndex).Select(c => c.Key.ComponentIndex).ToArray(),
                    o.OrderBy(c => c.Key.ComponentIndex).Select(c => c.Value).ToArray()));
    }
}