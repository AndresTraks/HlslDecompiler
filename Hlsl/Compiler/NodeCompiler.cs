using HlslDecompiler.DirectXShaderModel;
using HlslDecompiler.Hlsl.FlowControl;
using HlslDecompiler.Hlsl.TemplateMatch;
using HlslDecompiler.Util;
using System;
using System.Collections.Generic;
using System.Linq;

namespace HlslDecompiler.Hlsl;

public sealed class NodeCompiler
{
    private readonly RegisterState _registers;
    private readonly NodeGrouper _nodeGrouper;
    private readonly ConstantCompiler _constantCompiler;
    private readonly MatrixMultiplicationCompiler _matrixMultiplicationCompiler;
    private readonly DeterminantCompiler _determinantCompiler;
    private int _tempAssignmentindexCounter = 0;

    // Variables numbered during a rolled-back measurement, with their prior state.
    private List<(TempVariableNode Variable, int ComponentIndex, int? VariableSize)>
        _measuredNumbering;

    public int NextTempVariableIndex
    {
        get => _tempAssignmentindexCounter;
        set => _tempAssignmentindexCounter = value;
    }

    /// <summary>
    /// Variables for a shared subexpression, one per component, sized up front (the
    /// lazy path would size them as a whole register). The shared declaration index
    /// makes the writer name them as one vector.
    /// </summary>
    public TempVariableNode[] CreateTempVariables(int size)
    {
        int index = _tempAssignmentindexCounter++;
        return [.. Enumerable.Range(0, size).Select(component => new TempVariableNode
        {
            DeclarationIndex = index,
            ComponentIndex = component,
            VariableSize = size,
        })];
    }

    public const int PromoteToAnyVectorSize = -1;

    public System.Func<ResourceDefinition, string> StructuredElementTypeName { get; set; }

    // See HlslAst.DoubleValues.
    private readonly ISet<HlslTreeNode> _doubleValues;

    // A variable is not a parsed value, so it answers from its declared type.
    private bool IsDoubleValued(HlslTreeNode node)
    {
        return node switch
        {
            TempVariableNode variable => variable.IsDouble,
            TempAssignmentNode assignment => assignment.TempVariable.IsDouble,
            _ => _doubleValues.Contains(node),
        };
    }

    /// <summary>
    /// Whether HLSL types the value half: built only from half casts, half
    /// variables, partial precision inputs and literals, which take the other
    /// operand's type. A variable named but not yet written counts if
    /// <paramref name="halfVariables"/> holds it.
    /// </summary>
    public bool IsHalfValued(HlslTreeNode node, ISet<HlslTreeNode> halfVariables = null)
    {
        return IsHalfValued(node, halfVariables, new Dictionary<HlslTreeNode, bool>(ReferenceEqualityComparer.Instance));
    }

    private bool IsHalfValued(HlslTreeNode node, ISet<HlslTreeNode> halfVariables, Dictionary<HlslTreeNode, bool> known)
    {
        if (known.TryGetValue(node, out bool half))
        {
            return half;
        }
        half = node switch
        {
            ConvertOperation cast => cast.TargetType == "half",
            TempVariableNode variable => variable.IsHalf || halfVariables?.Contains(variable) == true,
            RegisterInputNode input => IsPartialPrecisionInput(input),
            ConstantNode => true,
            Operation or GroupNode => node.Inputs.All(input => IsHalfValued(input, halfVariables, known)),
            _ => false,
        };
        known[node] = half;
        return half;
    }

    // Whether a half cast of the value can be written as the value alone.
    private bool IsHalfAlready(HlslTreeNode value) => IsHalfValued(value) && HasHalfOperand(value);

    // Whether a half typed value reads something half, rather than only literals.
    private bool HasHalfOperand(HlslTreeNode node)
    {
        return node switch
        {
            ConvertOperation cast => cast.TargetType == "half",
            TempVariableNode variable => variable.IsHalf,
            RegisterInputNode input => IsPartialPrecisionInput(input),
            Operation or GroupNode => node.Inputs.Any(HasHalfOperand),
            _ => false,
        };
    }

    // An input its signature declares half.
    public bool IsPartialPrecisionInput(RegisterInputNode input)
    {
        return _registers.MethodInputRegisters.FirstOrDefault(d =>
                d.RegisterKey.Equals(input.RegisterComponentKey.RegisterKey))
            ?.ResultModifier.HasFlag(ResultModifier.PartialPrecision) == true;
    }

    // The innermost counted loop's variable, which aL refers to; set by the writer.
    public string LoopVariableName { get; set; }

    // Variables written as their values: a loop condition reading loads declared
    // beside it, set by the writer.
    public Dictionary<TempVariableNode, HlslTreeNode> InlinedVariables { get; set; }

    public NodeCompiler(RegisterState registers, ISet<HlslTreeNode> doubleValues = null)
    {
        _registers = registers;
        _doubleValues = doubleValues ?? new HashSet<HlslTreeNode>();
        _nodeGrouper = new NodeGrouper(registers);
        _constantCompiler = new ConstantCompiler();
        _matrixMultiplicationCompiler = new MatrixMultiplicationCompiler(this);
        _determinantCompiler = new DeterminantCompiler(registers, _nodeGrouper.CrossProductGrouper);
    }

    public string Compile(HlslTreeNode node)
    {
        return Compile([node]);
    }

    public string Compile(IEnumerable<HlslTreeNode> group, int promoteToVectorSize = PromoteToAnyVectorSize)
    {
        return Compile(group.ToList(), promoteToVectorSize);
    }

    /// <summary>
    /// Set while measuring: every expression compiled, with its nodes. What the text
    /// repeats depends on grouping, not the graph, so the writer compiles then counts.
    /// </summary>
    public List<(HlslTreeNode[] Nodes, string Text)> Recording { get; set; }

    /// <summary>
    /// Set alongside Recording: nodes inside a grouper match (not its operands).
    /// Naming one would break the pattern on the next compile.
    /// </summary>
    public HashSet<HlslTreeNode> Grouped { get; set; }

    /// <summary>
    /// The component sets the groupers matched whole, recorded beside
    /// <see cref="Grouped"/> while a statement is being measured.
    /// </summary>
    public List<HlslTreeNode[]> GroupMatches { get; set; }

    /// <summary>
    /// Records a recovered idiom node as one expression. Nothing is marked grouped,
    /// but the match must be recorded so shared-value naming sees it.
    /// </summary>
    private void MarkMatched(IEnumerable<HlslTreeNode> matched)
    {
        if (Grouped == null)
        {
            return;
        }
        GroupMatches?.Add([.. matched]);
    }

    /// <summary>
    /// A vector times the product of two matrices, `mul(p, mul(world, viewProjection))`,
    /// where an fx_2_0 preshader computed the matrix product.
    /// </summary>
    /// <summary>
    /// `float4(1, lit(l, h, m).yz, 1)` is lit(l, h, m): outside vertex shaders
    /// fxc writes lit's outer lanes as the constant one they always are, and
    /// only its middle two lanes come back as lit.
    /// </summary>
    private string TryCompileWholeLit(List<HlslTreeNode> components)
    {
        if (components.Count != 4
            || components[0] is not ConstantNode { Value: 1 }
            || components[3] is not ConstantNode { Value: 1 }
            || components[1] is not LitOutputNode { ComponentIndex: 1 } diffuse
            || components[2] is not LitOutputNode { ComponentIndex: 2 } specular
            || !NodeGrouper.AreNodesEquivalent(diffuse.NDotL, specular.NDotL)
            || !NodeGrouper.AreNodesEquivalent(diffuse.NDotH, specular.NDotH)
            || !NodeGrouper.AreNodesEquivalent(diffuse.SpecularPower, specular.SpecularPower))
        {
            return null;
        }
        return Compile([new LitOutputNode(diffuse.NDotL, diffuse.NDotH, diffuse.SpecularPower, 0), diffuse, specular,
            new LitOutputNode(diffuse.NDotL, diffuse.NDotH, diffuse.SpecularPower, 3)]);
    }

    private string TryCompileVectorByMatrixProduct(List<HlslTreeNode> components)
    {
        List<(HlslTreeNode, HlslTreeNode)>[] terms = [.. components.Select(Terms)];
        int rowCount = terms[0]?.Count ?? 0;
        if (rowCount < 2 || terms.Any(t => t == null || t.Count != rowCount))
        {
            return null;
        }

        // Each term is a vector component (shared by all results) times a row element.
        var pairs = new List<(HlslTreeNode Factor, List<HlslTreeNode> Row)>();
        for (int i = 0; i < rowCount; i++)
        {
            (HlslTreeNode factor1, HlslTreeNode factor2) = terms[0][i];
            HlslTreeNode shared = new[] { factor1, factor2 }.FirstOrDefault(candidate => terms.All(t =>
                NodeGrouper.AreNodesEquivalent(t[i].Item1, candidate)
                || NodeGrouper.AreNodesEquivalent(t[i].Item2, candidate)));
            if (shared == null)
            {
                return null;
            }
            pairs.Add((shared, [.. terms.Select(t =>
                NodeGrouper.AreNodesEquivalent(t[i].Item1, shared) ? t[i].Item2 : t[i].Item1)]));
        }
        if (pairs.All(p => p.Factor is IHasComponentIndex))
        {
            pairs = [.. pairs.OrderBy(p => ((IHasComponentIndex)p.Factor).ComponentIndex)];
        }
        List<HlslTreeNode> vector = [.. pairs.Select(p => p.Factor)];
        if (_nodeGrouper.GroupComponents(vector).Count != 1)
        {
            return null;
        }

        // Each row a row of one matrix, in order, times the same second matrix.
        string product = TryCompileRowProduct([.. pairs.Select(p => p.Row.ToArray())]);
        if (product == null)
        {
            return null;
        }
        MarkGrouped(components, vector);
        return $"mul({Compile(vector)}, {product})";
    }

    /// <summary>
    /// The matrix whose row i is rows[i]: a declared matrix's rows in order
    /// (`world`), or each row a row of such a matrix times one second matrix,
    /// `mul(world, view)`, and so on for a longer chain, `mul(mul(world, view),
    /// proj)`, as a preshader multiplies them. Null for anything else.
    /// </summary>
    private string TryCompileRowProduct(List<HlslTreeNode[]> rows, int depth = 0)
    {
        int rowCount = rows.Count;
        // A declared matrix only inside a product: by itself it is a plain mul,
        // the multiplication grouper's.
        if (depth > 0 && rows.Select((row, i) => _registers.TryGetMatrixRow(row) is (string matrix, int index) && index == i
                ? matrix : null).Distinct().ToList() is [string declared]
            && _registers.ConstantDeclarations.FirstOrDefault(d => d.Name == declared)?.TypeInfo.Rows == rowCount)
        {
            return declared;
        }
        if (depth > 3)
        {
            return null;
        }
        var multiplications = new List<MatrixMultiplicationContext>();
        foreach (HlslTreeNode[] row in rows)
        {
            MatrixMultiplicationContext multiplication =
                _nodeGrouper.MatrixMultiplicationGrouper.TryGetMultiplicationGroup([.. row]);
            if (multiplication?.MatrixDeclaration == null
                || multiplications.Count > 0
                    && (!multiplication.MatrixDeclaration.Equals(multiplications[0].MatrixDeclaration)
                        || multiplication.IsMatrixByVector != multiplications[0].IsMatrixByVector))
            {
                return null;
            }
            multiplications.Add(multiplication);
        }
        return TryCompileRowProduct([.. multiplications.Select(m => m.Vector)], depth + 1) is string left
            ? _matrixMultiplicationCompiler.CompileMatrixProduct(multiplications[0], left)
            : null;
    }

    private string TryCompileMatrixRowDot(HlslTreeNode dot)
    {
        for (int side = 0; side < 2; side++)
        {
            if (dot.Inputs[side] is not GroupNode row
                || dot.Inputs[1 - side] is not GroupNode vector
                || row.Inputs.Count != vector.Inputs.Count
                || _registers.TryGetMatrixRow(row.Inputs) is not (string matrix, int index)
                || index > 3
                || row.Inputs.Cast<RegisterInputNode>().Select(lane => lane.RegisterComponentKey.RegisterKey)
                    .Distinct().Count() != row.Inputs.Count)
            {
                continue;
            }
            return $"mul({matrix}, {Compile(vector.Inputs, vector.Inputs.Count)}).{"xyzw"[index]}";
        }
        // A column of a column major matrix is one register: `dot(transpose(m)[2], v)`
        // is `mul(v, m).z`, the dp4 fxc makes of either.
        for (int side = 0; side < 2; side++)
        {
            if (dot.Inputs[side] is GroupNode column
                && dot.Inputs[1 - side] is GroupNode vector
                && column.Inputs.Count == vector.Inputs.Count
                && _registers.TryGetMatrixColumn(column.Inputs) is (string matrix, int index)
                && index <= 3)
            {
                return $"mul({Compile(vector.Inputs, vector.Inputs.Count)}, {matrix}).{"xyzw"[index]}";
            }
        }
        return null;
    }

    // The products a sum adds up, or null if it adds anything else.
    private static List<(HlslTreeNode, HlslTreeNode)> Terms(HlslTreeNode node)
    {
        switch (node)
        {
            case AddOperation add:
                List<(HlslTreeNode, HlslTreeNode)> left = Terms(add.Addend1);
                List<(HlslTreeNode, HlslTreeNode)> right = Terms(add.Addend2);
                return left == null || right == null ? null : [.. left, .. right];
            case MultiplyAddOperation multiplyAdd:
                List<(HlslTreeNode, HlslTreeNode)> rest = Terms(multiplyAdd.Addend);
                return rest == null ? null : [(multiplyAdd.Factor1, multiplyAdd.Factor2), .. rest];
            case MultiplyOperation multiply:
                return [(multiply.Factor1, multiply.Factor2)];
            // A dp4 of the vector with a register the preshader filled: lane by lane.
            case DotProductOperation { X: GroupNode x, Y: GroupNode y } when x.Inputs.Count == y.Inputs.Count:
                return [.. x.Inputs.Zip(y.Inputs)];
            default:
                return null;
        }
    }

    private void MarkGrouped(IEnumerable<HlslTreeNode> matched, params IEnumerable<HlslTreeNode>[] operands)
    {
        if (Grouped == null)
        {
            return;
        }
        // A whole match is one expression and may be named as one; a constructor
        // of unrelated values may not.
        GroupMatches?.Add([.. matched]);
        HashSet<HlslTreeNode> boundary = HlslTreeNode.NewNodeSet();
        foreach (IEnumerable<HlslTreeNode> operand in operands)
        {
            foreach (HlslTreeNode node in Reachable(operand))
            {
                boundary.Add(node);
            }
        }
        foreach (HlslTreeNode node in Reachable(matched))
        {
            if (!boundary.Contains(node))
            {
                Grouped.Add(node);
            }
        }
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

    /// <summary>
    /// Compiles a value where a float is wanted (an output or return, or an operand
    /// of a float-only intrinsic: normalize, reflect, cross), so bits are
    /// reinterpreted. An output carries no type of its own; fxc would have converted
    /// a number with itof before such an intrinsic.
    /// </summary>
    /// <summary>
    /// A value a float operand reads directly, as a sample's comparison reference:
    /// an integer variable there holds a float's bits (a stencil load's lane
    /// passed as the depth to compare), read back with asfloat.
    /// </summary>
    private string CompileFloatOperand(HlslTreeNode value)
    {
        int wasFloatArithmeticOperandDepth = _floatArithmeticOperandDepth;
        _floatArithmeticOperandDepth = _compileDepth + 1;
        try
        {
            return CompileAsFloat([value]);
        }
        finally
        {
            _floatArithmeticOperandDepth = wasFloatArithmeticOperandDepth;
        }
    }

    public string CompileAsFloat(IEnumerable<HlslTreeNode> group)
    {
        bool wasReadingAsFloat = _readingAsFloat;
        _readingAsFloat = true;
        try
        {
            return Compile(group);
        }
        finally
        {
            _readingAsFloat = wasReadingAsFloat;
        }
    }

    /// <summary>
    /// Compiles these groups for what they reveal, then discards the text and rolls
    /// back any variable numbering, so measuring has no side effects. Nests.
    /// </summary>
    public CompileMeasurement Measure(IEnumerable<IEnumerable<HlslTreeNode>> groups)
    {
        return Measure(groups, keepNumbering: false);
    }

    /// <summary>
    /// The same compile, keeping the numbers it invents. This is how the writer
    /// numbers variables: numbering depends on grouping, settled only while writing.
    /// Assignment order is later sorted by these numbers, so they must persist.
    /// </summary>
    public CompileMeasurement MeasureAndNumber(IEnumerable<IEnumerable<HlslTreeNode>> groups)
    {
        return Measure(groups, keepNumbering: true);
    }

    private CompileMeasurement Measure(
        IEnumerable<IEnumerable<HlslTreeNode>> groups, bool keepNumbering)
    {
        var measurement = new CompileMeasurement();
        var outerRecording = Recording;
        var outerGrouped = Grouped;
        var outerGroupMatches = GroupMatches;
        var outerNumbering = _measuredNumbering;
        int outerCounter = _tempAssignmentindexCounter;
        // A measurement compiles statements of its own, from the top.
        int outerDepth = _compileDepth;
        _compileDepth = 0;
        var numbering = new List<(TempVariableNode, int, int?)>();
        Recording = measurement.Recording;
        // Null when keeping numbers, so an enclosing measurement does not roll them back.
        Grouped = measurement.Grouped;
        GroupMatches = measurement.GroupMatches;
        _measuredNumbering = keepNumbering ? null : numbering;
        try
        {
            foreach (IEnumerable<HlslTreeNode> group in groups)
            {
                Compile(group);
            }
        }
        finally
        {
            Recording = outerRecording;
            Grouped = outerGrouped;
            GroupMatches = outerGroupMatches;
            _measuredNumbering = outerNumbering;
            _compileDepth = outerDepth;
            // Backwards: a variable may be recorded twice; the first entry is original.
            for (int i = numbering.Count - 1; i >= 0; i--)
            {
                (TempVariableNode variable, int component, int? size) = numbering[i];
                variable.DeclarationIndex = null;
                variable.ComponentIndex = component;
                variable.VariableSize = size;
            }
            if (!keepNumbering)
            {
                _tempAssignmentindexCounter = outerCounter;
            }
        }
        return measurement;
    }

    /// <summary>
    /// Compile nesting depth; 1 at a statement's top. A rewrite that emits an
    /// operator where the node is a call must parenthesize unless at the top.
    /// </summary>
    private int _compileDepth;

    // The top depth: 1 for a statement, 2 for an assignment's value.
    private int _topDepth = 1;

    // The variables the current assignment writes, for an accumulation to name first.
    private HashSet<HlslTreeNode> _assignedVariables;

    public string Compile(List<HlslTreeNode> components, int promoteToVectorSize = PromoteToAnyVectorSize)
    {
        _compileDepth++;
        try
        {
            // Measured without its assignment, a rerolled sum is the value it starts
            // from: nothing outside the loop may name a node of the term, which
            // reads the counter.
            if (components.All(c => c is RerolledSumNode))
            {
                return Compile(components.Select(c => ((RerolledSumNode)c).InitialValue));
            }
            // A consumed element's lanes beside its variable's own read as the
            // variable, so they group: `t0.p`, not `float3(t0.p.x, t0.p.y, t0.p.z)`.
            List<HlslTreeNode> read = components.Any(c => c is ConsumeNode { NamedAs: not null })
                && !components.All(c => c is ConsumeNode)
                    ? [.. components.Select(c => c is ConsumeNode { NamedAs: HlslTreeNode named } ? named : c)]
                    : components;
            string compiled = CompileUnrecorded(read, promoteToVectorSize);
            Recording?.Add(([.. components], compiled));
            return compiled;
        }
        finally
        {
            _compileDepth--;
        }
    }

    /// <summary>
    /// A load of groupshared memory declared int or uint: a float stored there
    /// is its bits, read back as asfloat (the declaration takes integers whenever
    /// any are stored, as a float move could flush one that reads as a denormal).
    /// </summary>
    private bool IsIntegerGroupSharedLoad(HlslTreeNode node)
    {
        return node is LoadStructuredNode { Inputs: [_, _, RegisterInputNode resource, ..] }
            && resource.RegisterComponentKey.RegisterKey is D3D10RegisterKey { OperandType: OperandType.ThreadGroupSharedMemory } key
            && _registers.ThreadGroupSharedTypes.TryGetValue(key.Number, out string type)
            && type != "float";
    }

    /// <summary>
    /// fma has only double overloads, which plain literals do not pick (X3013):
    /// when every operand is one, the first is marked double, `fma(0.5L, ...)`.
    /// </summary>
    public static string FusedMultiplyAdd(string a, string b, string c)
    {
        static bool IsLiteral(string text) =>
            System.Text.RegularExpressions.Regex.IsMatch(text, @"^-?(\d+\.?\d*|\.\d+)([eE][-+]?\d+)?$");
        if (IsLiteral(a) && IsLiteral(b) && IsLiteral(c))
        {
            a += "L";
        }
        return $"fma({a}, {b}, {c})";
    }

    /// <summary>
    /// A minimum precision float input or constant cast to float: asint and
    /// asuint take no min16float, and fxc read its bits at full precision.
    /// </summary>
    private string AtFullPrecision(IEnumerable<HlslTreeNode> components, string compiled, int promoteToVectorSize = 0)
    {
        if (!components.Any(IsMinimumPrecisionFloatRead))
        {
            return compiled;
        }
        int size = Math.Max(components.Count(), promoteToVectorSize);
        return $"({(size == 1 ? "float" : $"float{size}")}){compiled}";
    }

    private bool IsMinimumPrecisionFloatRead(HlslTreeNode node)
    {
        if (node is not RegisterInputNode input)
        {
            return false;
        }
        RegisterKey key = input.RegisterComponentKey.RegisterKey;
        if (key is D3D10RegisterKey { OperandType: OperandType.ConstantBuffer } constantKey)
        {
            return _registers.FindConstant(constantKey, input.RegisterComponentKey.ComponentIndex)?.TypeInfo.ParameterType
                is ParameterType.Min16Float or ParameterType.Min10Float;
        }
        return _registers.RegisterDeclarations.TryGetValue(key, out RegisterDeclaration declaration)
            && declaration.MinPrecision is 1 or 2;
    }

    private string CompileUnrecorded(List<HlslTreeNode> components, int promoteToVectorSize)
    {
        if (components.Count == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(components));
        }

        // A float's bits where a float is wanted: reinterpret, don't convert. Only
        // if every component is bits; the inside is compiled as an integer vector.
        if (_readingAsFloat && components.All(c => ValueTypes.IsReinterpretedAsFloat(c)
            || IsIntegerRegisterReadAsFloat(c)
            || (_compileDepth == _floatArithmeticOperandDepth && IsIntegerVariableReadAsFloat(c))))
        {
            bool wasAssigningToInteger = _assigningToInteger;
            _readingAsFloat = false;
            _assigningToInteger = true;
            try
            {
                return $"asfloat({CompileUnrecorded(components, promoteToVectorSize)})";
            }
            finally
            {
                _readingAsFloat = true;
                _assigningToInteger = wasAssigningToInteger;
            }
        }

        // A float input read by iadd and the like: fxc would have converted it
        // with ftoi had the number been meant.
        if (_compileDepth == _integerArithmeticOperandDepth
            && components.All(c => c is RegisterInputNode or RelativeAddressNode && IsFloatValued(c)))
        {
            bool wasReadingAsFloat = _readingAsFloat;
            int wasIntegerArithmeticOperandDepth = _integerArithmeticOperandDepth;
            _integerArithmeticOperandDepth = -1;
            _readingAsFloat = true;
            try
            {
                string input = AtFullPrecision(components, CompileUnrecorded(components, promoteToVectorSize), promoteToVectorSize);
                return $"{(_assigningToUnsigned ? "asuint" : "asint")}({input})";
            }
            finally
            {
                _readingAsFloat = wasReadingAsFloat;
                _integerArithmeticOperandDepth = wasIntegerArithmeticOperandDepth;
            }
        }

        if (components.Count > 1)
        {
            // A dot broadcast to several lanes is one dot to fxc, which merges the
            // copies the templates built one per lane; it is written once.
            if (components.All(c => c is DotProductOperation)
                && components.Skip(1).All(c => NodeGrouper.AreNodesEquivalent(c, components[0])))
            {
                components = [.. components.Select(_ => components[0])];
            }
            if (TryCompileVectorByMatrixProduct(components) is string product)
            {
                return product;
            }
            if (TryCompileWholeLit(components) is string lit)
            {
                return lit;
            }
            if (RefractMatcher.TryMatch(components) is RefractMatcher.Match refract)
            {
                MarkGrouped(components, refract.Incident, refract.Normal, [refract.Eta]);
                // An argument needs no brackets: rcp's `(1 / ior)` is `1 / ior`.
                string eta = CompileAsFloat([refract.Eta]);
                eta = IsBracketed(eta) ? eta[1..^1] : eta;
                return $"refract({CompileAsFloat(refract.Incident)}, {CompileAsFloat(refract.Normal)}, {eta})";
            }

            // Lanes of one assignment are one statement: its values, not the
            // assignments, go in a constructor (a parallel assignment whose cycle
            // a named lane broke). A rerolled loop's lanes are one loop.
            IList<IList<HlslTreeNode>> componentGroups = components[0] is TempAssignmentNode
                && components.All(c => c is TempAssignmentNode assignment
                    && assignment.TempVariable.DeclarationIndex == ((TempAssignmentNode)components[0]).TempVariable.DeclarationIndex)
                || components.All(c => c is TempAssignmentNode { Value: RerolledSumNode })
                ? [components]
                : _nodeGrouper.GroupComponents(components);
            if (componentGroups.Count > 1)
            {
                if ((TryCompileTransposedDots(components) ?? TryCompileLaneDots(components)
                    ?? TryCompileConstructedMatrixProduct(components)) is string weighted)
                {
                    return weighted;
                }
                // An elementwise op with exactly one ungrouped operand stays one op
                // with a constructor around that operand, which fxc keeps as one
                // instruction; two half-ops in a constructor it keeps apart.
                if (IsElementwiseAcross(components) && CountUngroupedOperands(components) == 1
                    && !IsSplitOverRegisterReads(components))
                {
                    return CompileOperation((Operation)components[0], components, promoteToVectorSize);
                }
                if (TryCompileProductWithOne(components) is string productWithOne)
                {
                    return productWithOne;
                }
                if (TryCompileOffsetVector(components) is string offset)
                {
                    return offset;
                }
                if (TryCompileMovedLanes(components) is string moved)
                {
                    return moved;
                }
                return CompileVectorConstructor(components, componentGroups);
            }

            // A product's lanes read with an add of zero fxc folded are the adds.
            if (componentGroups[0].Count == components.Count
                && componentGroups[0].Where((node, i) => !ReferenceEquals(node, components[i])).Any())
            {
                components = [.. componentGroups[0]];
            }

            var multiplication = _nodeGrouper.MatrixMultiplicationGrouper.TryGetMultiplicationGroup(components);
            if (multiplication != null)
            {
                // A row index is compiled separately, so it bounds the match too.
                MarkGrouped(components, multiplication.Vector,
                    multiplication.ElementIndexNode == null ? [] : [multiplication.ElementIndexNode],
                    multiplication.BlendNode == null ? [] : [multiplication.BlendNode]);
                return _matrixMultiplicationCompiler.Compile(multiplication);
            }
            // Dots the multiplication grouper did not take whole have no vector form.
            if (components.All(c => c is DotProductOperation)
                && components.Distinct(ReferenceEqualityComparer.Instance).Count() > 1)
            {
                // Rows in another order are still one multiply, read through a swizzle.
                if (TryCompilePermutedMultiplication(components) is string permuted)
                {
                    return permuted;
                }
                if ((TryCompileTransposedDots(components) ?? TryCompileLaneDots(components)
                    ?? TryCompileConstructedMatrixProduct(components)) is string weighted)
                {
                    return weighted;
                }
                return CompileVectorConstructor(components,
                    [.. components.Select(c => (IList<HlslTreeNode>)[c])]);
            }

            var normalize = _nodeGrouper.NormalizeGrouper.TryGetContext(components);
            if (normalize != null)
            {
                MarkGrouped(components, normalize);
                var vector = CompileAsFloat(normalize);
                return $"normalize({vector})";
            }

            // Fallback for reflects IdiomRecovery did not reach.
            var reflect = _nodeGrouper.ReflectGrouper.TryGetContext(components);
            if (reflect != null)
            {
                MarkGrouped(components, reflect.Value.Incident, reflect.Value.Normal);
                return $"reflect({CompileAsFloat(reflect.Value.Incident)}, {CompileAsFloat(reflect.Value.Normal)})";
            }

            var cross = _nodeGrouper.CrossProductGrouper.TryGetContext(components);
            if (cross != null)
            {
                MarkGrouped(components, cross.Value.A, cross.Value.B);
                return $"cross({CompileAsFloat(cross.Value.A)}, {CompileAsFloat(cross.Value.B)})";
            }
        }

        // Components the grouper joined through a folded constant factor (or addend,
        // below) are written back as one op: `t1 + float4(1, 0, 3, 4)`.
        if (components.Count > 1
            && components.Any(c => c is MultiplyOperation)
            && components.Any(c => c is not MultiplyOperation)
            && components.All(c => c is not MultiplyOperation multiply
                || multiply.Factor1 is ConstantNode || multiply.Factor2 is ConstantNode))
        {
            // The restored 1 takes the type of the constants beside it; a float 1
            // among integers would turn an imad into a float mad with conversions.
            bool integerFactors = components
                .OfType<MultiplyOperation>()
                .Select(multiply => FactorOfFoldedMultiply(multiply))
                .All(factor => factor is ConstantNode constant && constant.IntegerValue != null)
                && !components.Any(IsFloatValued);
            List<HlslTreeNode> multiplied = [.. components.Select(FactoredOfFoldedMultiply)];
            List<HlslTreeNode> factors = [..
                components.Select(c => FactorOfFoldedMultiply(c, integerFactors))];
            // A bool as a float scaling constants selects them: `c ? float2(1, 2) : 0`
            // (fxc's `and` with 1.0f's bits, then `add r.y, r.x, r.x`).
            if (multiplied.All(node => ReferenceEquals(node, multiplied[0]))
                && multiplied[0] is MoveConditionalOperation select
                && select.Inputs[1] is ConstantNode { Value: 1 }
                && select.Inputs[2] is ConstantNode { Value: 0 }
                && !integerFactors && factors.All(factor => factor is ConstantNode)
                // The condition as the select writes it, in its own context.
                && Compile([select]) is string selected
                && selected.EndsWith(" ? 1.0 : 0", StringComparison.Ordinal))
            {
                return $"{selected[..^" ? 1.0 : 0".Length]} ? {Compile(factors, factors.Count)} : 0";
            }
            // Bracket a sum: `a + b * f` multiplies only b. A select too.
            string multipliedText = Compile(multiplied, promoteToVectorSize);
            if (IsSum(multiplied[0]) || multipliedText.Contains(" + ") && !IsBracketed(multipliedText)
                && !IsOneCall(multipliedText)
                || HasTopLevelSelect(multipliedText))
            {
                multipliedText = $"({multipliedText})";
            }
            return $"{multipliedText} * {Compile(factors, factors.Count)}";
        }

        if (components.Count > 1
            && components.Any(c => c is AddOperation)
            && components.Any(c => c is not AddOperation)
            && components.All(c => c is not AddOperation add || HasConstantAddend(add)))
        {
            // The restored 0 takes the type of the constants beside it.
            bool integer = components
                .OfType<AddOperation>()
                .Select(add => AddendOfFoldedAdd(add))
                .All(addend => addend is ConstantNode constant && constant.IntegerValue != null);
            List<HlslTreeNode> bases = [.. components.Select(BaseOfFoldedAdd)];
            List<HlslTreeNode> addends = [.. components.Select(
                c => AddendOfFoldedAdd(c, integer))];
            return $"{Compile(bases, promoteToVectorSize)} + {CompileLiteralOperand(components, addends)}";
        }

        // A value added to some lanes of a register read: `v + float3(0, h, 0)`.
        if (components.Count > 1
            && components.Any(c => c is AddOperation { IsLaneOfARead: true })
            && components.FirstOrDefault(c => c is RegisterInputNode) is HlslTreeNode read
            && components.All(c => c is AddOperation or RegisterInputNode)
            && FoldedSumOverRead(components, read) is (List<HlslTreeNode> readBases, List<HlslTreeNode> addedValues))
        {
            return $"{Compile(readBases, promoteToVectorSize)} + {CompileLiteralOperand(components, addedValues)}";
        }

        // The same for a constant subtracted: `t0 - float3(0, 0, 1)`.
        if (components.Count > 1
            && components.Any(c => c is SubtractOperation)
            && components.Any(c => c is not SubtractOperation)
            && components.All(c => c is SubtractOperation { Subtrahend: ConstantNode }
                || c is not (SubtractOperation or AddOperation)))
        {
            bool integer = components
                .OfType<SubtractOperation>()
                .All(subtract => ((ConstantNode)subtract.Subtrahend).IntegerValue != null);
            List<HlslTreeNode> minuends = [.. components.Select(
                c => c is SubtractOperation subtract ? subtract.Minuend : c)];
            List<HlslTreeNode> subtrahends = [.. components.Select(
                c => c is SubtractOperation subtract ? subtract.Subtrahend
                    : integer ? new ConstantNode(0) : new ConstantNode(0f))];
            return $"{Compile(minuends, promoteToVectorSize)} - {CompileLiteralOperand(components, subtrahends)}";
        }

        var first = components[0];

        if (first is ConstantNode)
        {
            return CompileConstant(components, promoteToVectorSize);
        }

        if (first is DoubleConstantNode)
        {
            return CompileDoubleConstant(components);
        }

        if (first is BufferCounterNode counter)
        {
            string counted = ResourceName(_registers.GetRegisterName(
                counter.Buffer.RegisterComponentKey.RegisterKey), counter.Buffer);
            return counter.IsIncrement
                ? $"{counted}.IncrementCounter()"
                : $"{counted}.DecrementCounter()";
        }

        if (first is CheckAccessFullyMappedOperation check
            && components.All(c => ReferenceEquals(c, check)))
        {
            // fxc reads a status as a number through check_access_fully_mapped, so
            // the mask is the status itself; a condition is the call, as written.
            // Statements (a store, an if) are no readers here: the bare status.
            string checkedStatus = CompileAsInteger([check.Value]);
            static bool ReadAsCondition(HlslTreeNode value) => value.Outputs.Count != 0 && value.Outputs.All(reader =>
                (reader is MoveConditionalOperation select && ReferenceEquals(select.Condition, value))
                || reader is LogicalAndOperation or LogicalOrOperation
                // Named, by what reads the variable.
                || (reader is TempAssignmentNode named && ReadAsCondition(named.TempVariable)));
            return ReadAsCondition(check) ? $"CheckAccessFullyMapped({checkedStatus})" : checkedStatus;
        }

        if (first is TiledStatusNode status)
        {
            if (status.NamedAs == null)
            {
                throw new NotImplementedException(
                    "A tiled-resource status was compiled before its access was named.");
            }
            return CompileTiledStatusName(status);
        }

        if (first is Operation operation)
        {
            return CompileOperation(operation, components, promoteToVectorSize);
        }

        if (first is LiteralTableNode literals)
        {
            string element = $"{literals.Table.Name}[{CompileAsInteger([literals.Index])}]";
            if (literals.Table.Width == 1)
            {
                return element;
            }
            // A table of vectors: its element whole, or swizzled to the lanes read.
            string swizzle = string.Concat(components.Select(component => "xyzw"[((LiteralTableNode)component).ComponentIndex]));
            // One lane promoted to a vector reads once: `offsets[i].x`.
            if (swizzle.Distinct().Count() == 1)
            {
                swizzle = swizzle[..1];
            }
            return swizzle == "xyzw"[..literals.Table.Width] ? element : $"{element}.{swizzle}";
        }

        if (first is IHasComponentIndex)
        {
            return CompileNodesWithComponents(components, first, promoteToVectorSize);
        }

        if (first is ComparisonNode comparison)
        {
            return CompileComparison(components, comparison);
        }

        if (first is GroupNode group)
        {
            return Compile(group.Inputs, promoteToVectorSize);
        }

        if (first is MatrixBlendNode blend)
        {
            return _matrixMultiplicationCompiler.CompileBlend(blend.Terms);
        }

        if (first is PhiNode)
        {
            // StatementFinalizer should have lowered every phi.
            throw new InvalidOperationException($"Phi node reached compilation without being lowered: {first} with inputs {string.Join(", ", first.Inputs.Select(i => i.GetType().Name + ":" + i))}.");
        }

        throw new NotImplementedException("Unsupported node: " + first.GetType().Name);
    }

    private static bool IsSum(HlslTreeNode node)
    {
        return node is AddOperation or SubtractOperation;
    }

    // Lanes a template writes as one call over a sum of products: cross, reflect.
    private bool IsWrittenAsCall(IEnumerable<HlslTreeNode> lanes)
    {
        List<HlslTreeNode> list = [.. lanes];
        return list.Count > 1
            && (_nodeGrouper.CrossProductGrouper.TryGetContext(list) != null
                || _nodeGrouper.ReflectGrouper.TryGetContext(list) != null);
    }

    private static bool IsSumOrMad(HlslTreeNode node)
    {
        return IsSum(node) || node is MultiplyAddOperation;
    }

    private static bool IsProductAddend(HlslTreeNode node)
    {
        return node is MultiplyOperation or NegateOperation { Value: MultiplyOperation }
            || IsWrittenAsMultiply([node]);
    }

    // A division not written as normalize(x).
    private bool IsQuotient(IEnumerable<HlslTreeNode> components)
    {
        List<HlslTreeNode> list = [.. components];
        return list.Any(c => c is DivisionOperation)
            && (list.Count == 1 || _nodeGrouper.NormalizeGrouper.TryGetContext(list) == null);
    }

    private static bool IsElementwiseAcross(List<HlslTreeNode> components)
    {
        if (components[0] is not Operation first || !IsElementwise(first))
        {
            return false;
        }
        // An attribute evaluation must take the input register itself (fxc crashes
        // on an expression), so only one instruction is one call.
        if (first is EvaluateAttributeOperation
            && components.Any(c => !HlslTreeNode.IsSameInstruction(c, first)))
        {
            return false;
        }
        return components.All(c => Operation.IsSameKind(c, first) && c.Inputs.Count == first.Inputs.Count);
    }

    /// <summary>
    /// Lanes of one vector each moved by one scalar, forwards, backwards or not
    /// at all: `float4(v.x - s, v.y + s, v.zw)` is `v + float4(-s, s, 0, 0)`, the
    /// one mad fxc made of it (`mad r, s, c(-1, 1, 0, 0), v`); as a constructor
    /// it costs a mov per lane group.
    /// </summary>
    private string TryCompileOffsetVector(List<HlslTreeNode> components)
    {
        HlslTreeNode scalar = null;
        var bases = new List<HlslTreeNode>();
        var signs = new List<int>();
        foreach (HlslTreeNode component in components)
        {
            (HlslTreeNode value, HlslTreeNode moved, int sign) = component switch
            {
                SubtractOperation subtract => (subtract.Minuend, subtract.Subtrahend, -1),
                AddOperation add when scalar != null && NodeGrouper.AreNodesEquivalent(add.Addend1, scalar)
                    => (add.Addend2, add.Addend1, 1),
                AddOperation add when add.Addend1 is RegisterInputNode => (add.Addend1, add.Addend2, 1),
                AddOperation add => (add.Addend2, add.Addend1, 1),
                _ => (component, null, 0),
            };
            if (moved != null)
            {
                if (moved is not RegisterInputNode
                    || scalar != null && !NodeGrouper.AreNodesEquivalent(moved, scalar))
                {
                    return null;
                }
                scalar ??= moved;
            }
            if (value is not RegisterInputNode)
            {
                return null;
            }
            bases.Add(value);
            signs.Add(sign);
        }
        // One moved lane is any lane of any offset: TrySignedOffsets writes that
        // as the mad by the signs, `uv.xy + float2(0, -1) * texel`.
        if (scalar == null || signs.Distinct().Count() < 2 || signs.Count(sign => sign != 0) < 2
            || _nodeGrouper.GroupComponents(bases).Count != 1)
        {
            return null;
        }
        string moving = Compile([scalar]);
        string offsets = string.Join(", ", signs.Select(sign => sign switch
        {
            1 => moving,
            -1 => $"-{moving}",
            _ => "0",
        }));
        return $"{Compile(bases)} + float{components.Count}({offsets})";
    }

    /// <summary>
    /// Leading lanes of one vector each moved by its own value or not at all:
    /// `float4(a + p.x, p.y, b + p.z, 1)` is `float4(p.xyz + float3(a, 0, b), 1)`,
    /// the one vector add fxc made of it (an instance's grid offset); lane by lane
    /// it costs a mad and a mov per lane.
    /// </summary>
    private string TryCompileMovedLanes(List<HlslTreeNode> components)
    {
        if (components.Any(IsDoubleValued))
        {
            return null;
        }
        var bases = new List<HlslTreeNode>();
        var moves = new List<HlslTreeNode[]>();
        foreach (HlslTreeNode component in components)
        {
            // The move as its factors: one node, or a product's two.
            (HlslTreeNode value, HlslTreeNode[] move) = component switch
            {
                AddOperation { Addend2: RegisterInputNode } add when add.Addend1 is not ConstantNode
                    => (add.Addend2, Factors(add.Addend1)),
                AddOperation { Addend1: RegisterInputNode } add when add.Addend2 is not ConstantNode
                    => (add.Addend1, Factors(add.Addend2)),
                MultiplyAddOperation { Addend: RegisterInputNode } mad => (mad.Addend, [mad.Factor1, mad.Factor2]),
                RegisterInputNode => (component, null),
                _ => (null, null),
            };
            if (value == null || IsIntegerValued(component)
                || _nodeGrouper.GroupComponents([.. bases, value]).Count != 1)
            {
                break;
            }
            bases.Add(value);
            moves.Add(move);
        }
        // Only an unmoved lane between moved ones: around them a constructor splits
        // cleanly (`float4(b.xy + d, b.zw)`), and reads better than a zero-padded add.
        int firstMoved = moves.FindIndex(m => m != null);
        int lastMoved = moves.FindLastIndex(m => m != null);
        if (bases.Count < 3 || firstMoved < 0 || firstMoved == lastMoved
            || !moves.Skip(firstMoved).Take(lastMoved - firstMoved).Contains(null)
            || bases.Distinct(ReferenceEqualityComparer.Instance).Count() != bases.Count)
        {
            return null;
        }
        bases = bases.Take(lastMoved + 1).ToList();
        moves = moves.Take(lastMoved + 1).ToList();
        // A literal factor every moved lane shares goes outside: `2 * float3(a, 0, b)`,
        // one mad, where `float3(2 * a, 0, 2 * b)` is a mul per lane first.
        ConstantNode common = moves.Where(m => m != null).Select(m => m.Length == 2
                ? m.OfType<ConstantNode>().FirstOrDefault() : null)
            .Aggregate((a, b) => a != null && b != null && a.Value == b.Value ? a : null);
        string Move(HlslTreeNode[] move) => move == null
            ? "0"
            : common != null ? Compile([move[0] is ConstantNode k && k.Value == common.Value ? move[1] : move[0]])
            : move.Length == 1 ? Compile([move[0]])
            : $"{CompileOperand([move[0]])} * {CompileOperand([move[1]])}";
        string offsets = $"float{bases.Count}({string.Join(", ", moves.Select(Move))})";
        string moved = common != null
            ? $"{Compile(bases)} + {Compile([common])} * {offsets}"
            : $"{Compile(bases)} + {offsets}";
        if (bases.Count == components.Count)
        {
            return moved;
        }
        string rest = Compile(components.Skip(bases.Count).ToList());
        return $"float{components.Count}({moved}, {rest})";
    }

    private static HlslTreeNode[] Factors(HlslTreeNode node) =>
        node is MultiplyOperation product ? [product.Factor1, product.Factor2] : [node];

    /// <summary>
    /// `float4(a * b.xyz, b.w)` as `float4(a, 1) * b`: one mul, which fxc can fuse
    /// with the add after it, where the constructor costs a mov beside the mul.
    /// Only under an add: elsewhere the constructor is as cheap, and fxc folds a
    /// negation or a constant into it. The first component must be a product, so
    /// the parent brackets it as one.
    /// </summary>
    private string TryCompileProductWithOne(List<HlslTreeNode> components)
    {
        if (components[0] is not MultiplyOperation
            // D3D9 arithmetic records no type, and is all float.
            || !components.All(c => IsFloatValued(c) || c is Operation && _registers.IsShaderModel3OrEarlier)
            || !components.All(c => c.Outputs.Any(o => o is AddOperation)) && !IsOneProductBesidePassed(components)
            || components.OfType<RegisterInputNode>().FirstOrDefault() is not RegisterInputNode passed)
        {
            return null;
        }
        RegisterKey vector = passed.RegisterComponentKey.RegisterKey;
        bool OfVector(HlslTreeNode node) =>
            node is RegisterInputNode register && register.RegisterComponentKey.RegisterKey.Equals(vector);
        var factors = new List<HlslTreeNode>();
        var others = new List<HlslTreeNode>();
        foreach (HlslTreeNode component in components)
        {
            if (OfVector(component))
            {
                factors.Add(component);
                others.Add(new ConstantNode(1f));
            }
            else if (component is MultiplyOperation product
                && product.Inputs.FirstOrDefault(OfVector) is HlslTreeNode factor)
            {
                factors.Add(factor);
                others.Add(product.Inputs[product.Inputs[1] == factor ? 0 : 1]);
            }
            else
            {
                return null;
            }
        }
        if (_nodeGrouper.GroupComponents(factors).Count != 1)
        {
            return null;
        }
        string othersText = Compile(others, components.Count);
        if (HasTopLevelSelect(othersText) || IsSum(others[0]))
        {
            othersText = $"({othersText})";
        }
        return $"{othersText} * {Compile(factors, components.Count)}";
    }

    // Products that would be one mul with a constructor around one operand, but
    // for the passed-through lanes: `float4(a, b, c, 1) * k`, its 1 a mov fxc
    // writes either way, where `float4(a * k.x, ..., k.w)` is a mul per lane.
    private bool IsOneProductBesidePassed(List<HlslTreeNode> components)
    {
        List<HlslTreeNode> products = [.. components.Where(c => c is MultiplyOperation)];
        return products.Count > 1
            && IsElementwiseAcross(products)
            && CountUngroupedOperands(products) == 1;
    }

    /// <summary>
    /// A structured access at a computed byte offset: an array member indexed by a
    /// variable, the offset being the member's plus the index times the element
    /// size (`e.w[k]`). Null where the offset is an immediate. Throws where the
    /// offset reaches no array member, rather than write the wrong element.
    /// </summary>
    public string CompileDynamicMember(RegisterKey resourceKey, string element,
        HlslTreeNode byteOffset, int memberByteOffset, IList<int> components)
    {
        if (byteOffset == null || byteOffset is ConstantNode)
        {
            return null;
        }
        (HlslTreeNode variable, int constant, bool subtracted) = RegisterState.SplitByteOffset(byteOffset);
        // A variable holding the whole offset (`t0` for `(j << 2) + 4`) still reaches
        // the member found before it was one; its constant is taken off in the index.
        bool isWhole = ReferenceEquals(variable, byteOffset) && memberByteOffset != 0;
        if (isWhole)
        {
            constant = memberByteOffset;
        }
        if (_registers.FindStructuredArrayMember(resourceKey, constant)
                is not var (path, bytes, index, component, width, wordsPerValue)
            || components.Any(c => component + c >= width))
        {
            throw new NotImplementedException(
                $"A structured access at a computed byte offset outside an array member ({resourceKey}).");
        }
        string indexText = isWhole
            ? $"({CompileAsInteger([variable])} - {constant}) / {bytes}"
            : CompileElementIndex(variable, bytes);
        if (subtracted)
        {
            // Taken away whole: `4 - (a % 5)`.
            indexText = indexText.Contains(' ') ? $"{index} - ({indexText})" : $"{index} - {indexText}";
        }
        else if (index != 0)
        {
            indexText = RegisterState.OffsetIndex(indexText, index);
        }
        // A double's two dwords are one value.
        int[] values = [.. components.Select(c => (component + c) / wordsPerValue).Distinct()];
        int valueWidth = width / wordsPerValue;
        bool whole = values.SequenceEqual(Enumerable.Range(0, valueWidth));
        string swizzle = valueWidth == 1 || whole
            ? ""
            : "." + string.Concat(values.Select(v => "xyzw"[v]));
        return $"{element}.{path}[{indexText}]{swizzle}";
    }

    /// <summary>
    /// Matrix elements read at computed byte offsets, `m[r][c]`, one per load. fxc
    /// addresses an element as the row's and the column's scaled terms (`(r << 2)
    /// + (c << 4)` for a column_major float4x4), so split back into those it
    /// compiles to the same address whatever the indices; `m[d / 4 % 4][d / 16]`
    /// of the whole offset would differ out of range. Null unless every load's
    /// offset is such a sum.
    /// </summary>
    private string CompileMatrixElements(RegisterKey resourceKey, string element, List<HlslTreeNode> loads)
    {
        if (_registers.StructuredMatrixLayout(resourceKey) is not var (perStored, rowMajor)
            || perStored < 2)
        {
            return null;
        }
        var lanes = new List<(string Row, string Column)>();
        foreach (LoadStructuredNode load in loads.Cast<LoadStructuredNode>())
        {
            int component = ((IHasComponentIndex)load.Inputs[2]).ComponentIndex;
            if (MatrixIndices(load.ByteOffset, component, perStored, rowMajor) is not var (row, column))
            {
                return null;
            }
            lanes.Add((row, column));
        }
        // A broadcast repeats its one lane.
        if (lanes.All(lane => lane == lanes[0]))
        {
            return $"{element}[{lanes[0].Row}][{lanes[0].Column}]";
        }
        string type = IsFloatValued(loads[0]) ? "float" : "int";
        return $"{type}{lanes.Count}({string.Join(", ", lanes.Select(lane => $"{element}[{lane.Row}][{lane.Column}]"))})";
    }

    // A matrix element's row and column at a computed byte offset plus a component.
    private (string Row, string Column)? MatrixIndices(HlslTreeNode byteOffset, int component,
        int perStored, bool rowMajor)
    {
        (HlslTreeNode variable, int constant, bool subtracted) = RegisterState.SplitByteOffset(byteOffset);
        constant += component * 4;
        if (subtracted || variable == null || constant < 0 || constant % 4 != 0)
        {
            return null;
        }
        int storedBytes = perStored * 4;
        HlslTreeNode lane = null;
        HlslTreeNode stored = null;
        foreach ((HlslTreeNode term, int scale) in ScaledTerms(variable))
        {
            if (scale == 4 && lane == null)
            {
                lane = term;
            }
            else if (scale == storedBytes && stored == null)
            {
                stored = term;
            }
            else
            {
                return null;
            }
        }
        string Index(HlslTreeNode term, int offset) => term == null
            ? offset.ToString(System.Globalization.CultureInfo.InvariantCulture)
            : offset == 0
            ? CompileAsInteger([term])
            : RegisterState.OffsetIndex(CompileAsInteger([term]), offset);
        string laneIndex = Index(lane, constant % storedBytes / 4);
        string storedIndex = Index(stored, constant / storedBytes);
        return rowMajor ? (storedIndex, laneIndex) : (laneIndex, storedIndex);
    }

    /// <summary>
    /// The value a variable is assigned where one assignment makes it, for a reader
    /// to see through to; null otherwise.
    /// </summary>
    public System.Func<TempVariableNode, HlslTreeNode> SingleAssignedValue { get; set; }

    // The terms of a byte offset with their scales: `(a << 2) + b * 16` is a by 4
    // and b by 16; anything else is itself by 1. A variable holding scaled inputs is
    // seen through: an input reads the same wherever it is compiled.
    private IEnumerable<(HlslTreeNode Term, int Scale)> ScaledTerms(HlslTreeNode offset)
    {
        if (offset is TempVariableNode variable
            && SingleAssignedValue?.Invoke(variable) is HlslTreeNode assigned
            && ScaledTerms(assigned).ToList() is { Count: > 0 } scaledInputs
            && scaledInputs.All(term => term is (RegisterInputNode or ConstantNode, > 1)))
        {
            return scaledInputs;
        }
        return offset switch
        {
            AddOperation add => ScaledTerms(add.Inputs[0]).Concat(ScaledTerms(add.Inputs[1])),
            ShiftLeftOperation { Amount: ConstantNode { IntegerValue: int amount } } left => [(left.Value, 1 << amount)],
            MultiplyOperation product
                when product.Inputs.FirstOrDefault(i => i is ConstantNode { IntegerValue: not null })
                    is ConstantNode { IntegerValue: int scale } size =>
                [(ReferenceEquals(product.Inputs[0], size) ? product.Inputs[1] : product.Inputs[0], scale)],
            _ => [(offset, 1)],
        };
    }

    /// <summary>
    /// A component of dword-addressed groupshared memory: `g0[i][dword]`, the dword
    /// being the byte offset over four plus the component.
    /// </summary>
    public string CompileGroupSharedDword(string name, string address, HlslTreeNode byteOffset,
        int elementByteOffset, int component)
    {
        string dword;
        if (byteOffset == null || byteOffset is ConstantNode)
        {
            dword = (elementByteOffset / 4 + component).ToString(System.Globalization.CultureInfo.InvariantCulture);
        }
        else
        {
            dword = CompileElementIndex(byteOffset, 4);
            if (component != 0)
            {
                dword = RegisterState.OffsetIndex(dword, component);
            }
        }
        return $"{name}[{address}][{dword}]";
    }

    // A byte offset as an element index: `k << 2` or `k * 4` over 4-byte elements
    // is k, fxc's bfi for a masked shift is the masked index; else a division.
    private string CompileElementIndex(HlslTreeNode offset, int bytes)
    {
        int shift = System.Numerics.BitOperations.Log2((uint)bytes);
        bool powerOfTwo = 1 << shift == bytes;
        switch (offset)
        {
            case ShiftLeftOperation { Amount: ConstantNode { IntegerValue: int amount } } left
                when powerOfTwo && amount == shift:
                return CompileAsInteger([left.Value]);
            case MultiplyOperation product
                when product.Inputs.FirstOrDefault(i => i is ConstantNode { IntegerValue: int m } && m == bytes)
                    is HlslTreeNode size:
                return CompileAsInteger([ReferenceEquals(product.Inputs[0], size) ? product.Inputs[1] : product.Inputs[0]]);
            case BitFieldInsertOperation
            {
                Width: ConstantNode { IntegerValue: int bits },
                Offset: ConstantNode { IntegerValue: int at },
                Value: ConstantNode { IntegerValue: 0 },
            } insert when powerOfTwo && at == shift:
                {
                    // `(i + 1) & 127`, not `(i + 1 & 127)`, whose `+` binds first unseen.
                    string masked = CompileAsInteger([insert.Insert]);
                    return masked.Contains(' ') ? $"({masked}) & {(1 << bits) - 1}" : $"{masked} & {(1 << bits) - 1}";
                }
            default:
                {
                    // Bracketed unless a name: `t0 / 4`, `(a + b) / 4`.
                    string bytesOffset = CompileAsInteger([offset]);
                    return bytesOffset.Contains(' ') ? $"({bytesOffset}) / {bytes}" : $"{bytesOffset} / {bytes}";
                }
        }
    }

    // Lanes the original computed in different instructions, the operand they do not
    // share being only reads of input registers: fxc gathers those with a mov each
    // before one op, so the original's source was split. Computed parts it writes
    // into the lanes as it goes, and over a constant register it splits the op itself.
    private bool IsSplitOverRegisterReads(List<HlslTreeNode> components)
    {
        return !_registers.IsTranslated
            && components
                .Select(c => c.SourceInstruction)
                .Where(instruction => instruction != 0)
                .Distinct()
                .Count() > 1
            && GathersRegisterReads(components);
    }

    // A product of them by one shared factor counts too: fxc folds it into a mad
    // and still gathers the reads (`float4(n, uv.x) * t + k`).
    private bool GathersRegisterReads(List<HlslTreeNode> components)
    {
        for (int operand = 0; operand < components[0].Inputs.Count; operand++)
        {
            List<HlslTreeNode> values = [.. components.Select(c => c.Inputs[operand])];
            if (_nodeGrouper.GroupComponents(values).Count > 1)
            {
                return values.All(IsInputRegisterRead)
                    || values.All(v => v is MultiplyOperation)
                        && IsElementwiseAcross(values)
                        && CountUngroupedOperands(values) == 1
                        && GathersRegisterReads(values);
            }
        }
        return false;
    }

    // `(id + 2) & 3`, not `id + 2 & 3`: right, since `+` binds first, but read as
    // `2 & 3`. Bracketed when another operator joins the operand at its top level;
    // `a & b & c` and calls are left as they are.
    private static string BracketedForBitwise(string operand, string bitwise)
    {
        int depth = 0;
        for (int i = 0; i < operand.Length; i++)
        {
            char c = operand[i];
            if (c is '(' or '[')
            {
                depth++;
            }
            else if (c is ')' or ']')
            {
                depth--;
            }
            else if (depth == 0 && c == ' ' && i + 1 < operand.Length)
            {
                int end = operand.IndexOf(' ', i + 1);
                string token = end < 0 ? operand[(i + 1)..] : operand[(i + 1)..end];
                if (token != bitwise && token is "+" or "-" or "*" or "/" or "%" or "<<" or ">>" or "<" or ">"
                    or "<=" or ">=" or "==" or "!=" or "&&" or "||" or "?" or "&" or "|" or "^")
                {
                    return $"({operand})";
                }
            }
        }
        return operand;
    }

    /// <summary>
    /// `v[i]` from `dp4 r, v, icb[i]` over identity rows, where v is a variable: the
    /// parser takes only constant and input reads, since a temp may be written out
    /// as `float4(a, b, c, d)`, which takes no subscript. fxc compiles `v[i]` back to
    /// the same dp4.
    /// </summary>
    private string TryCompileIdentityRowDot(HlslTreeNode dot)
    {
        for (int selector = 0; selector < 2; selector++)
        {
            if (dot.Inputs[selector] is not GroupNode { Inputs: var rows }
                || dot.Inputs[1 - selector] is not GroupNode { Inputs: var vector }
                || rows.Count != vector.Count
                || rows[0] is not RelativeAddressNode first
                || first.RegisterComponentKey.RegisterKey
                    is not D3D10RegisterKey { OperandType: OperandType.ImmediateConstantBuffer } icb
                || rows.Where((row, component) => row is not RelativeAddressNode read
                    || !icb.Equals(read.RegisterComponentKey.RegisterKey)
                    || read.ComponentIndex != component
                    || !ReferenceEquals(read.Index, first.Index)).Any()
                || !_registers.IsImmediateConstantBufferSubscriptTable(icb.Number, rows.Count)
                || !vector.All(lane => IsFloatValued(lane)))
            {
                continue;
            }
            string name = Compile(vector, rows.Count);
            if (!System.Text.RegularExpressions.Regex.IsMatch(name, @"^[A-Za-z_]\w*$"))
            {
                continue;
            }
            return $"{name}[{CompileAsInteger([first.Index])}]";
        }
        return null;
    }

    private static bool IsInputRegisterRead(HlslTreeNode node) =>
        node is RegisterInputNode { RegisterComponentKey.RegisterKey: D3D9RegisterKey { Type: RegisterType.Input or RegisterType.Texture } };

    private int CountUngroupedOperands(List<HlslTreeNode> components)
    {
        int ungrouped = 0;
        for (int operand = 0; operand < components[0].Inputs.Count; operand++)
        {
            List<HlslTreeNode> values = [.. components.Select(c => c.Inputs[operand])];
            if (_nodeGrouper.GroupComponents(values).Count > 1)
            {
                ungrouped++;
            }
        }
        return ungrouped;
    }

    /// <summary>
    /// What a select tests, bracketed where it is a select itself, since `?:` binds
    /// more loosely than anything else.
    /// </summary>
    private string CompileCondition(List<HlslTreeNode> components)
    {
        // A select between masks used as a condition is a select between bools:
        // `count ? count <= 1 : true`, not `: -1`.
        if (components.Count == 1
            && components[0].Inputs[0] is MoveConditionalOperation masks
            && IsMask(masks.Inputs[1]) && IsMask(masks.Inputs[2])
            && (masks.Inputs[1] is ComparisonNode || masks.Inputs[2] is ComparisonNode))
        {
            return $"({CompileCondition([masks])} ? {CompileMask(masks.Inputs[1])} : {CompileMask(masks.Inputs[2])})";
        }
        string condition = Compile(components.Select(g => g.Inputs[0]));
        return components.Any(g => g.Inputs[0] is CompareOperation or MoveConditionalOperation)
            ? $"({condition})"
            : condition;
    }

    /// <summary>
    /// An if's or a loop's condition. A cmp that selects a nonzero constant where
    /// v >= 0 and zero elsewhere is its test against zero, not the select its
    /// branches make: `if (v >= 0)`, not `if (step(0, v))`. The step recovery is
    /// for values (see <see cref="CompileOperation"/>). Any other cmp is truthy
    /// as its selected value is, so it stays the select.
    /// </summary>
    public string CompilePredicate(List<HlslTreeNode> components)
    {
        if (components.All(c => c is CompareOperation select
            && select.GreaterEqualValue is ConstantNode { Value: not 0 } taken
            && !float.IsNaN(taken.Value)
            && ConstantMatcher.IsZero(select.LessValue)))
        {
            return HalfDifferenceCondition(components)
                ?? ComparedCondition(components, negated: false)
                ?? $"{CompileCondition(components)} >= 0";
        }
        return Compile(components);
    }

    // A full-precision `a - b` of halves tested by a cmp, written `a >= b`: fxc
    // compiles a comparison at full precision whatever its operands, but
    // `a - b >= 0` as an add_pp.
    private string HalfDifferenceCondition(List<HlslTreeNode> components)
    {
        List<SubtractOperation> differences = [.. components.Select(g => g.Inputs[0] as SubtractOperation)];
        if (differences.Any(difference => difference == null || !IsHalfValued(difference)))
        {
            return null;
        }
        List<HlslTreeNode> minuends = [.. differences.Select(difference => difference.Minuend)];
        string left = CompileOperand(minuends);
        string right = CompileOperand(differences.Select(difference => difference.Subtrahend));
        // The constant on the right, as CompareConstantTemplate puts it.
        return minuends.All(ConstantMatcher.IsConstant) ? $"{right} <= {left}" : $"{left} >= {right}";
    }

    /// <summary>
    /// A cmp's test of `a - b`, or of `-x`, written as the comparison fxc compiled
    /// it from: `a >= b` and `x <= 0`, or where negated, the test failing, `b > a`
    /// and `x > 0`. Either spelling is one add and one cmp; null for any other
    /// value, which stays `v >= 0`.
    /// </summary>
    private string ComparedCondition(List<HlslTreeNode> components, bool negated)
    {
        List<HlslTreeNode> values = [.. components.Select(g => g.Inputs[0])];
        // A difference the select also takes, `d >= 0 ? d : d + 1`, is one value:
        // spelled as a comparison it would be written twice.
        if (components.Any(g => Contains(g.Inputs[1], g.Inputs[0]) || Contains(g.Inputs[2], g.Inputs[0])))
        {
            return null;
        }
        if (values.All(value => value is NegateOperation))
        {
            string negatedValue = CompileOperand(values.Select(value => value.Inputs[0]));
            return negated ? $"{negatedValue} > 0" : $"{negatedValue} <= 0";
        }
        if (!values.All(value => value is SubtractOperation))
        {
            return null;
        }
        List<HlslTreeNode> minuends = [.. values.Select(value => ((SubtractOperation)value).Minuend)];
        List<HlslTreeNode> subtrahends = [.. values.Select(value => ((SubtractOperation)value).Subtrahend)];
        string left = CompileOperand(minuends);
        string right = CompileOperand(subtrahends);
        // The constant on the right, as CompareConstantTemplate puts it.
        bool constantLeft = minuends.All(ConstantMatcher.IsConstant) && !subtrahends.All(ConstantMatcher.IsConstant);
        return (negated, constantLeft) switch
        {
            (false, false) => $"{left} >= {right}",
            (false, true) => $"{right} <= {left}",
            (true, false) => $"{left} < {right}",
            (true, true) => $"{right} > {left}",
        };
    }

    private static bool Contains(HlslTreeNode node, HlslTreeNode value)
    {
        HashSet<HlslTreeNode> visited = HlslTreeNode.NewNodeSet();
        var pending = new Stack<HlslTreeNode>([node]);
        while (pending.Count != 0)
        {
            HlslTreeNode next = pending.Pop();
            if (!visited.Add(next))
            {
                continue;
            }
            if (NodeGrouper.AreNodesEquivalent(next, value))
            {
                return true;
            }
            foreach (HlslTreeNode input in next.Inputs)
            {
                pending.Push(input);
            }
        }
        return false;
    }

    // A permutation that sorts both operands' distinct lanes together, or null if
    // they are already in order or no single order works.
    private static int[] InLaneOrder(IList<HlslTreeNode> left, IList<HlslTreeNode> right)
    {
        int?[] leftLanes = [.. left.Select(LaneOf)];
        int?[] rightLanes = [.. right.Select(LaneOf)];
        if (left.Count < 2
            || leftLanes.Concat(rightLanes).Any(lane => lane == null)
            || leftLanes.Distinct().Count() != left.Count
            || rightLanes.Distinct().Count() != right.Count)
        {
            return null;
        }
        int[] order = [.. Enumerable.Range(0, right.Count).OrderBy(i => rightLanes[i])];
        if (order.SequenceEqual(Enumerable.Range(0, right.Count)))
        {
            return null;
        }
        for (int i = 1; i < order.Length; i++)
        {
            if (leftLanes[order[i]] <= leftLanes[order[i - 1]])
            {
                return null;
            }
        }
        return order;
    }

    // The component a lane reads: its own, or that of every read under an
    // elementwise operation (`a.y - b.y` is lane y).
    private static int? LaneOf(HlslTreeNode node)
    {
        if (node is IHasComponentIndex component)
        {
            return component.ComponentIndex;
        }
        // A structured load's lane is the resource's component, past the element offset.
        if (node is LoadStructuredNode { IsRaw: false, Value: IHasComponentIndex loaded } load)
        {
            return load.ElementByteOffset / 4 + loaded.ComponentIndex;
        }
        if (node is not (AddOperation or SubtractOperation or MultiplyOperation or NegateOperation
            or AbsoluteOperation or MultiplyAddOperation or MinimumOperation or MaximumOperation))
        {
            return null;
        }
        int? lane = null;
        foreach (HlslTreeNode input in node.Inputs)
        {
            if (input is ConstantNode)
            {
                continue;
            }
            int? inputLane = LaneOf(input);
            if (inputLane == null || (lane != null && lane != inputLane))
            {
                return null;
            }
            lane = inputLane;
        }
        return lane;
    }

    // A shift left by one constant amount under 31 is written as a multiply.
    private static bool IsWrittenAsMultiply(List<HlslTreeNode> components)
    {
        // Every one a shift before its amount is read: a lane beside may be a
        // read with no second input.
        if (components.Count == 0 || !components.All(c => c is ShiftLeftOperation))
        {
            return false;
        }
        var amount = components.Select(g => g.Inputs[1]).ToList();
        return amount[0] is ConstantNode shift
            && amount.All(a => a is ConstantNode c && c.Value == shift.Value)
            && shift.Value >= 0 && shift.Value < 31
            && shift.Value == (int)shift.Value
            && !components.All(IsPackedBits);
    }

    // Shifted into place for a bitwise op: packing, `x | y << 16`, not `y * 65536`.
    private static bool IsPackedBits(HlslTreeNode shift)
    {
        return shift.Outputs.Count != 0
            && shift.Outputs.All(reader => reader is BitwiseOrOperation or BitwiseAndOperation or BitwiseXorOperation
                or BitFieldInsertOperation);
    }

    // A comparison, or a constant all ones or all zeroes.
    /// <summary>
    /// `length(a - b)` is distance(a, b), which fxc compiles the same way. Only a
    /// difference nothing else reads (see LengthTemplate): a shared one is better
    /// named once, and its length is then `length(t0)`.
    /// </summary>
    private string TryCompileDistance(List<HlslTreeNode> components)
    {
        if (components.Count != 1
            || components[0] is not LengthOperation { IsDistance: true }
            || components[0].Inputs[0] is not GroupNode difference
            || difference.Inputs.Count < 2
            || !difference.Inputs.All(c => c is SubtractOperation))
        {
            return null;
        }
        List<HlslTreeNode> minuends = [.. difference.Inputs.Select(c => ((SubtractOperation)c).Minuend)];
        List<HlslTreeNode> subtrahends = [.. difference.Inputs.Select(c => ((SubtractOperation)c).Subtrahend)];
        return $"distance({CompileAsFloat(minuends)}, {CompileAsFloat(subtrahends)})";
    }

    /// <summary>
    /// faceforward(n, i, ng), which fxc compiles to `dot(i, ng) >= 0 ? -n : n`, a
    /// select on one comparison; on shader model 3, where cmp selects against
    /// zero, to `n + (dot(i, ng) >= 0 ? -2 * n : 0)`. All of n: the dot sets the
    /// width, and lanes of it alone would be faceforward of a vector the shader
    /// never had.
    /// </summary>
    private string TryCompileFaceForward(List<HlslTreeNode> components)
    {
        var lanes = components.Select(FaceForwardLane).ToList();
        if (lanes[0] is not (DotProductOperation dot, _)
            || dot.X.Inputs.Count != components.Count
            || lanes.Any(lane => lane is not (DotProductOperation other, _) || !ReferenceEquals(other, dot)))
        {
            return null;
        }
        List<HlslTreeNode> normal = [.. lanes.Select(lane => lane.Value.Normal)];
        MarkGrouped(components, normal, dot.X.Inputs, dot.Y.Inputs);
        return $"faceforward({CompileAsFloat(normal)}, {CompileAsFloat(dot.X.Inputs)}, {CompileAsFloat(dot.Y.Inputs)})";
    }

    private static (DotProductOperation Dot, HlslTreeNode Normal)? FaceForwardLane(HlslTreeNode node)
    {
        if (node is MoveConditionalOperation select
            && IsDotAtLeastZero(select.Condition) is DotProductOperation selected
            && select.Source1 is NegateOperation negated
            && NodeGrouper.AreNodesEquivalent(negated.Value, select.Source2))
        {
            return (selected, select.Source2);
        }
        if (node is AddOperation add)
        {
            foreach ((HlslTreeNode normal, HlslTreeNode flip) in new[] { (add.Addend1, add.Addend2), (add.Addend2, add.Addend1) })
            {
                if (flip is CompareOperation
                    {
                        Value: DotProductOperation compared,
                        GreaterEqualValue: MultiplyOperation doubled,
                        LessValue: ConstantNode { Value: 0 }
                    }
                    && ((IsConstant(doubled.Factor1, -2) && NodeGrouper.AreNodesEquivalent(doubled.Factor2, normal))
                        || (IsConstant(doubled.Factor2, -2) && NodeGrouper.AreNodesEquivalent(doubled.Factor1, normal))))
                {
                    return (compared, normal);
                }
            }
        }
        return null;
    }

    private static bool IsConstant(HlslTreeNode node, float value)
    {
        return node is ConstantNode { IntegerValue: null } constant && constant.Value == value;
    }

    /// <summary>`dot(a, b) >= 0`, as SM4's ge or as a comparison: the dot.</summary>
    private static DotProductOperation IsDotAtLeastZero(HlslTreeNode condition)
    {
        return condition switch
        {
            GreaterEqualOperation { Inputs: [DotProductOperation dot, ConstantNode { Value: 0 }] } => dot,
            ComparisonNode
            {
                Comparison: IfComparison.GE, IsInteger: false,
                Left: DotProductOperation dot, Right: ConstantNode { Value: 0 }
            } => dot,
            _ => null,
        };
    }

    /// <summary>
    /// determinant(m), expanded by fxc into a dot or a difference of products of
    /// m's registers (see DeterminantCompiler). The expansion is one expression:
    /// none of it is named apart. A scalar written to several lanes arrives once
    /// per lane, as one node or as equal ones.
    /// </summary>
    private string TryCompileDeterminant(List<HlslTreeNode> components)
    {
        string determinant = _determinantCompiler.TryCompile(components[0]);
        if (determinant == null
            || components.Skip(1).Any(c => _determinantCompiler.TryCompile(c) != determinant))
        {
            return null;
        }
        MarkGrouped(components);
        return determinant;
    }

    private static bool IsMask(HlslTreeNode node)
    {
        return node is ComparisonNode
            || node is ConstantNode { IntegerValue: -1 or 0 }
            || node is ConstantNode { IntegerValue: null, Value: 0 };
    }

    private string CompileMask(HlslTreeNode mask)
    {
        return mask is ConstantNode constant
            ? (constant.Value == 0 && constant.IntegerValue is null or 0 ? "false" : "true")
            : Compile(mask);
    }

    // Each result component depends only on that component of the operands.
    // Conversions are left out: `(float4)float4(a, b, c, d)` reads worse.
    internal static bool IsElementwise(Operation operation)
    {
        return operation is AddOperation or SubtractOperation or MultiplyOperation
            or BitFieldExtractOperation or BitFieldInsertOperation
            or MultiplyAddOperation or FusedMultiplyAddOperation
            or DivisionOperation or NegateOperation or AbsoluteOperation
            or MinimumOperation or MaximumOperation or SaturateOperation or ClampOperation
            or LinearInterpolateOperation or SmoothStepOperation or StepOperation
            or MoveConditionalOperation
            or FractionalOperation or FloorOperation or CeilingOperation or RoundOperation
            or TruncateOperation or SquareRootOperation or ReciprocalOperation
            or ReciprocalSquareRootOperation or ExponentialOperation or LogOperation
            or NaturalExponentialOperation or NaturalLogarithmOperation or Log10Operation
            or DegreesOperation or RadiansOperation or TangentOperation
            or HyperbolicSineOperation or HyperbolicCosineOperation or HyperbolicTangentOperation
            or FilterWidthOperation
            or PowerOperation or SineOperation or CosineOperation or SignOperation
            or ArcSineOperation or ArcCosineOperation or ArcTangentOperation or ArcTangent2Operation
            or FloatingModuloOperation or EvaluateAttributeOperation
            or IsNotANumberOperation or IsInfiniteOperation or IsFiniteOperation;
    }

    /// <summary>
    /// ubfe and ibfe as shift and mask, with immediates folded to numbers. ibfe
    /// sign-extends by shifting the field to the top of an int and back down.
    /// </summary>
    private string CompileBitFieldExtract(BitFieldExtractOperation extract, List<HlslTreeNode> components)
    {
        List<HlslTreeNode> widths = [.. components.Select(c => c.Inputs[0])];
        List<HlslTreeNode> offsets = [.. components.Select(c => c.Inputs[1])];
        List<HlslTreeNode> values = [.. components.Select(c => c.Inputs[2])];
        string value = CompileIntegerOperand(values);
        string size = components.Count > 1 ? components.Count.ToString() : "";

        if (extract.IsUnsigned)
        {
            if (!IsUnsignedAlready(extract.Value))
            {
                value = $"(uint{size}){value}";
            }
            if (AllIntegers(widths, out int[] width) && AllIntegers(offsets, out int[] offset))
            {
                string shifted = offset.All(o => o == 0)
                    ? value
                    : $"{value} >> {CompileIntegers(offset)}";
                if (width.All(w => w >= 32))
                {
                    return shifted;
                }
                string masked = offset.All(o => o == 0) ? shifted : $"({shifted})";
                return $"{masked} & {CompileIntegers([.. width.Select(w => w >= 32 ? -1 : (1 << w) - 1)])}";
            }
            // A literal width's mask computed here, as for bfi: fxc float-folds it.
            string fieldMask = AllIntegers(widths, out int[] literalWidth)
                ? CompileIntegers([.. literalWidth.Select(w => w >= 32 ? -1 : (1 << w) - 1)])
                : $"((1 << {CompileOperand(widths)}) - 1)";
            return $"({value} >> {CompileOperand(offsets)}) & {fieldMask}";
        }

        if (IsUnsignedAlready(extract.Value))
        {
            value = $"(int{size}){value}";
        }
        if (AllIntegers(widths, out int[] signedWidth) && AllIntegers(offsets, out int[] signedOffset))
        {
            int[] up = [.. signedWidth.Zip(signedOffset, (w, o) => 32 - w - o)];
            int[] down = [.. signedWidth.Select(w => 32 - w)];
            string raised = up.All(u => u == 0) ? value : $"({value} << {CompileIntegers(up)})";
            return down.All(d => d == 0) ? raised : $"{raised} >> {CompileIntegers(down)}";
        }
        string upBy = $"32 - {CompileOperand(widths)} - {CompileOperand(offsets)}";
        return $"({value} << ({upBy})) >> (32 - {CompileOperand(widths)})";
    }

    /// <summary>
    /// bfi as masks: `(v &amp; ~65280) | ((b &lt;&lt; 8) &amp; 65280)`.
    /// </summary>
    private string CompileBitFieldInsert(List<HlslTreeNode> components)
    {
        List<HlslTreeNode> widths = [.. components.Select(c => c.Inputs[0])];
        List<HlslTreeNode> offsets = [.. components.Select(c => c.Inputs[1])];
        string insert = CompileIntegerOperand(components.Select(c => c.Inputs[2]));
        string value = CompileIntegerOperand(components.Select(c => c.Inputs[3]));

        // fxc writes `(x & 7) << 2` as a bfi into zero; omit the kept-base half.
        bool insertsIntoNothing = components.All(c => ConstantMatcher.IsZero(c.Inputs[3]));
        if (AllIntegers(widths, out int[] width) && AllIntegers(offsets, out int[] offset))
        {
            int[] mask = [.. width.Zip(offset, (w, o) => (w >= 32 ? -1 : (1 << w) - 1) << o)];
            // Hex only where the operand is a uint already: fxc types hex literals uint.
            bool unsignedInsert = components.All(c => IsUnsignedAlready(c.Inputs[2]));
            bool unsignedBase = components.All(c => IsUnsignedAlready(c.Inputs[3]));
            string maskText = unsignedInsert ? CompileMask(mask) : CompileIntegers(mask);
            string shifted = offset.All(o => o == 0) ? insert : $"({insert} << {CompileIntegers(offset)})";
            // Bracketed, since & binds loosely. Kept bits as a positive number where
            // possible: `& 16777215`, but `& ~65280` rather than `& -65281`.
            string keptText = mask.All(m => ~m >= 0)
                ? unsignedBase ? CompileMask([.. mask.Select(m => ~m)]) : CompileIntegers([.. mask.Select(m => ~m)])
                : $"~{(unsignedBase ? CompileMask(mask) : CompileIntegers(mask))}";
            // A field reaching bit 31 loses nothing to its shift but what the
            // mask would: `x << 2`, not `(x << 2) & -4`.
            string field = width.Zip(offset, (w, o) => w + o >= 32).All(top => top)
                ? shifted
                : $"({shifted} & {maskText})";
            // A condition's mask as one bit: `bits |= 1` under an if, `(c ? 1 : 0)`,
            // not `((c ? -1 : 0) & 1)`.
            if (components.Count == 1 && components[0].Inputs[2] is ComparisonNode condition && width[0] == 1
                && offset[0] is >= 0 and < 31)
            {
                field = $"({Compile([condition])} ? {1 << offset[0]} : 0)";
            }
            // A literal base keeps literal bits: `(x << 2) | 1`, not `(1 & 3) | ...`.
            if (!insertsIntoNothing && AllIntegers([.. components.Select(c => c.Inputs[3])], out int[] baseBits))
            {
                int[] kept = [.. baseBits.Zip(mask, (b, m) => b & ~m)];
                insertsIntoNothing = kept.All(k => k == 0);
                if (!insertsIntoNothing)
                {
                    return $"{field} | {CompileIntegers(kept)}";
                }
            }
            // A base with no bits inside the field keeps all of them: fxc packs bytes
            // by inserting each into the last, `(t & 16777215) | (w << 24)` where t
            // only ever held the low three bytes.
            if (!insertsIntoNothing
                && components.Select((c, i) => PossibleBits(c.Inputs[3], 0) & mask[i]).All(bits => bits == 0))
            {
                return $"{value} | {field}";
            }
            return insertsIntoNothing
                ? field
                : $"({value} & {keptText}) | {field}";
        }
        // Masked before the shift, the form fxc folds back into one bfi; shifted
        // then masked, it stays a shift, two ands and an or. A literal width's mask
        // is computed here: fxc folds `(1 << 31) - 1` at float precision, to 1 << 31.
        string widthMask = AllIntegers(widths, out int[] literalWidth)
            ? CompileIntegers([.. literalWidth.Select(w => w >= 32 ? -1 : (1 << w) - 1)])
            : $"((1 << {CompileOperand(widths)}) - 1)";
        string maskExpression = $"({widthMask} << {CompileOperand(offsets)})";
        string inserted = $"(({insert} & {widthMask}) << {CompileOperand(offsets)})";
        return insertsIntoNothing
            ? inserted
            : $"({value} & ~{maskExpression}) | {inserted}";
    }

    /// <summary>
    /// The bits an integer value can have set, as far as literal masks, shifts
    /// and inserts tell; all of them where nothing does.
    /// </summary>
    internal static int PossibleBits(HlslTreeNode node, int depth = 0)
    {
        if (depth > 8)
        {
            return -1;
        }
        static int? Literal(HlslTreeNode n) => n is ConstantNode { IntegerValue: int v } ? v : null;
        switch (node)
        {
            case ConstantNode { IntegerValue: int value }:
                return value;
            // Half bits fill the low 16; a count is at most 32.
            case FloatToHalfOperation:
                return 0xffff;
            case BitCountOperation:
                return 63;
            case BitwiseAndOperation:
                return PossibleBits(node.Inputs[0], depth + 1) & PossibleBits(node.Inputs[1], depth + 1);
            case BitwiseOrOperation or BitwiseXorOperation:
                return PossibleBits(node.Inputs[0], depth + 1) | PossibleBits(node.Inputs[1], depth + 1);
            case AddOperation:
                {
                    int a = PossibleBits(node.Inputs[0], depth + 1);
                    int b = PossibleBits(node.Inputs[1], depth + 1);
                    // Disjoint bits add without a carry.
                    return (a & b) == 0 ? a | b : -1;
                }
            case ShiftLeftOperation shift when Literal(shift.Amount) is int amount:
                return PossibleBits(shift.Value, depth + 1) << (amount & 31);
            case ShiftRightOperation { IsUnsigned: true } shift when Literal(shift.Amount) is int amount:
                return (int)((uint)PossibleBits(shift.Value, depth + 1) >> (amount & 31));
            case BitFieldInsertOperation when Literal(node.Inputs[0]) is int width
                    && Literal(node.Inputs[1]) is int offset:
                {
                    int mask = (width >= 32 ? -1 : (1 << width) - 1) << offset;
                    return mask | (PossibleBits(node.Inputs[3], depth + 1) & ~mask);
                }
            default:
                return -1;
        }
    }

    private static bool AllIntegers(List<HlslTreeNode> nodes, out int[] values)
    {
        values = new int[nodes.Count];
        for (int i = 0; i < nodes.Count; i++)
        {
            if (nodes[i] is not ConstantNode constant)
            {
                return false;
            }
            values[i] = constant.IntegerValue ?? (int)constant.Value;
        }
        return true;
    }

    private string CompileIntegers(int[] values)
    {
        return _constantCompiler.Compile([.. values.Select(v => new ConstantNode(v))]);
    }

    private string CompileMask(int[] values)
    {
        return values.Length == 1 && HexMask(new ConstantNode(values[0])) is string hex
            ? hex
            : CompileIntegers(values);
    }

    // Compiles a sub-expression, parenthesised when its operator binds more loosely.
    private string CompileOperand(IEnumerable<HlslTreeNode> components, int promoteToVectorSize = PromoteToAnyVectorSize)
    {
        List<HlslTreeNode> list = components.ToList();
        string compiled = Compile(list, promoteToVectorSize);
        // A comparison used as a value is its mask: all ones for true, not 1.
        if (list[0] is ComparisonNode)
        {
            return $"({compiled} ? -1 : 0)";
        }
        // By the node, unless written as one call (e.g. cross for three subtracts).
        return AssociativityTester.NeedsParenthesesAsOperand(list[0]) && !IsOneCall(compiled)
                && !IsBracketed(compiled)
            ? $"({compiled})"
            : compiled;
    }

    /// <summary>
    /// The arguments of text that is exactly one vector constructor of the given
    /// scalar type (`float2(a, b)` gives `a, b`), else null.
    /// </summary>
    public static string ConstructorArguments(string text, string scalarType)
    {
        if (!IsConstructor(text) || !System.Text.RegularExpressions.Regex.IsMatch(text, $@"^{scalarType}[234]\("))
        {
            return null;
        }
        int open = text.IndexOf('(');
        return text[(open + 1)..^1];
    }

    // Whether the text is exactly one vector constructor.
    private static bool IsConstructor(string text)
    {
        return IsOneCall(text)
            && System.Text.RegularExpressions.Regex.IsMatch(text, @"^(float|int|uint|bool)[234]\(");
    }

    // Whether the text is a negated product like `-0.5 * t.y`.
    private static bool IsNegatedProduct(string text)
    {
        if (text.Length < 2 || text[0] != '-' || text[1] == '-' || text[1] == ' ')
        {
            return false;
        }
        int depth = 0;
        for (int i = 1; i < text.Length; i++)
        {
            char c = text[i];
            depth += c == '(' || c == '[' ? 1 : c == ')' || c == ']' ? -1 : 0;
            if (depth == 0 && "+-/%?:<>=&|^!~".Contains(c)
                && !(c == '-' && i > 0 && (text[i - 1] == 'e' || text[i - 1] == 'E')))
            {
                return false;
            }
        }
        return true;
    }

    // Whether swapping operands is safe for fxc: plain arithmetic over registers,
    // constants and variables. Resource and call order set fxc's bindings, and
    // product placement decides which side fuses into a mad.
    private static bool CanReorder(IEnumerable<HlslTreeNode> first, IEnumerable<HlslTreeNode> second, bool products)
    {
        if (!products && first.Concat(second).Any(node => node is MultiplyOperation or MultiplyAddOperation
            or DotProductOperation or ShiftLeftOperation or NegateOperation { Value: MultiplyOperation }))
        {
            return false;
        }
        HashSet<HlslTreeNode> seen = HlslTreeNode.NewNodeSet();
        var pending = new Stack<HlslTreeNode>(first.Concat(second));
        while (pending.Count != 0)
        {
            HlslTreeNode node = pending.Pop();
            if (!seen.Add(node))
            {
                continue;
            }
            switch (node)
            {
                case ConstantNode or DoubleConstantNode or RegisterInputNode or TempVariableNode or LoopCounterNode:
                    continue;
                // But an input array, control points or vertices, keeps fxc's order: a
                // patch constant function's `patch[i] + patch[(i + 1) % 3]` per edge is
                // one loop to fxc only while each edge reads them the same way round
                // (three instructions in constant_register_beside_an_equal_float).
                case RelativeAddressNode { RegisterComponentKey.RegisterKey: D3D10RegisterKey
                    {
                        OperandType: OperandType.Input or OperandType.InputControlPoint or OperandType.OutputControlPoint
                    } }:
                    return false;
                // Indexed reads of registers, constants and local arrays bind nothing,
                // unlike a resource, whose register fxc gives in the order of use.
                // As are the templates' values over them: normalize, lit, reflect, mul.
                case GroupNode or Operation or ComparisonNode or RelativeAddressNode or IndexableTempLoadNode
                    or NormalizeOutputNode or LitOutputNode or ReflectOutputNode or MatrixMultiplyOutputNode
                    or MatrixRowNode or MatrixBlendNode or Msad4Node:
                    foreach (HlslTreeNode input in node.Inputs)
                    {
                        pending.Push(input);
                    }
                    continue;
                default:
                    return false;
            }
        }
        return true;
    }

    // A product whose factors fxc may take in either order: no constant, which
    // goes first by its own rule, and nothing whose order binds resources.
    private static bool CanonicalProduct(IEnumerable<HlslTreeNode> first, string firstText,
        IEnumerable<HlslTreeNode> second, string secondText)
    {
        // A chain stays on the left, `a * b * c`, as a sum does: moved right it
        // would need brackets, `c * (a * b)`.
        return first.First() is MultiplyOperation == second.First() is MultiplyOperation
            && !first.Any(node => node is ConstantNode) && !second.Any(node => node is ConstantNode)
            && !IsConstantText(firstText) && !IsConstantText(secondText)
            && CanReorder(first, second, products: true);
    }

    private static bool ChainGoesFirst(IEnumerable<HlslTreeNode> first, IEnumerable<HlslTreeNode> second)
    {
        return second.First() is MultiplyOperation && first.First() is not (MultiplyOperation or ConstantNode)
            && CanReorder(first, second, products: true);
    }

    // Canonical order for commutative operands, independent of fxc's scheduling:
    // temp, input, computed, constant buffer, literal; then natural text order.
    private static bool SortsAfter(HlslTreeNode firstNode, string first, HlslTreeNode secondNode, string second)
    {
        int firstRank = OperandRank(firstNode, first);
        int secondRank = OperandRank(secondNode, second);
        if (firstRank != secondRank)
        {
            return firstRank > secondRank;
        }
        // Terms of one array's elements go by element: a Bezier's `t0 * t0 * t0 *
        // patch[0].position + 3 * t0 * t0 * x * patch[1].position`, which its text
        // would swap.
        if (ElementIndex(first) is (string firstArray, int firstIndex)
            && ElementIndex(second) is (string secondArray, int secondIndex)
            && firstArray == secondArray && firstIndex != secondIndex)
        {
            return firstIndex > secondIndex;
        }
        return CompareNatural(first, second) > 0;
    }

    // The one literal element an operand reads of an array, or null for none or several.
    private static (string Array, int Index)? ElementIndex(string text)
    {
        var elements = System.Text.RegularExpressions.Regex.Matches(text, @"\b([A-Za-z_]\w*)\[(\d+)\]");
        return elements.Count == 1
            ? (elements[0].Groups[1].Value, int.Parse(elements[0].Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture))
            : null;
    }

    private static int OperandRank(HlslTreeNode node, string text)
    {
        if (node is ConstantNode || IsConstantText(text))
        {
            return 4;
        }
        return node switch
        {
            TempVariableNode or TempAssignmentNode => 0,
            RegisterInputNode register => register.RegisterComponentKey.RegisterKey switch
            {
                D3D10RegisterKey { OperandType: OperandType.ConstantBuffer or OperandType.ImmediateConstantBuffer } => 3,
                D3D9RegisterKey { Type: RegisterType.Const or RegisterType.ConstInt or RegisterType.ConstBool } => 3,
                _ => 1,
            },
            _ => 2,
        };
    }

    // Text order with each run of digits compared as the number it is.
    private static int CompareNatural(string a, string b)
    {
        int i = 0, j = 0;
        while (i < a.Length && j < b.Length)
        {
            if (char.IsDigit(a[i]) && char.IsDigit(b[j]))
            {
                int si = i, sj = j;
                while (i < a.Length && char.IsDigit(a[i])) i++;
                while (j < b.Length && char.IsDigit(b[j])) j++;
                string na = a[si..i].TrimStart('0'), nb = b[sj..j].TrimStart('0');
                int byLength = na.Length.CompareTo(nb.Length);
                if (byLength != 0) return byLength;
                int byDigits = string.CompareOrdinal(na, nb);
                if (byDigits != 0) return byDigits;
                continue;
            }
            // Swizzle letters in lane order, `.x` before `.w`.
            int byChar = InSwizzle(a, i) && InSwizzle(b, j)
                ? "xyzw".IndexOf(a[i]).CompareTo("xyzw".IndexOf(b[j]))
                : a[i].CompareTo(b[j]);
            if (byChar != 0) return byChar;
            i++;
            j++;
        }
        return (a.Length - i).CompareTo(b.Length - j);
    }

    // Whether the character at index is a lane of a swizzle: `.xzw`, and not `.width`.
    private static bool InSwizzle(string text, int index)
    {
        if ("xyzw".IndexOf(text[index]) < 0)
        {
            return false;
        }
        int start = index;
        while (start > 0 && "xyzw".IndexOf(text[start - 1]) >= 0)
        {
            start--;
        }
        int end = index;
        while (end < text.Length && "xyzw".IndexOf(text[end]) >= 0)
        {
            end++;
        }
        return start > 0 && text[start - 1] == '.' && end - start <= 4
            && (end == text.Length || !(char.IsLetterOrDigit(text[end]) || text[end] == '_'));
    }

    private static bool IsConstantText(string text)
    {
        return System.Text.RegularExpressions.Regex.IsMatch(text,
            @"^(-?[0-9][0-9.e+-]*|(float|int|uint|bool)[234]?\([-0-9.e+, ]*\)|true|false)$");
    }

    // Whether the text is in one pair of brackets from end to end.
    // Text a product can take as it is: a name, a call, a bracketed expression.
    private static bool IsBareOperand(string text) => !text.Contains(' ') || IsBracketed(text) || IsOneCall(text);

    // A name read through subscripts and members, `src[id + 1].x`: postfix binds
    // tighter than any operator, a cast's included.
    private static bool IsPostfixChain(string text)
    {
        int i = 0;
        while (i < text.Length && (char.IsLetterOrDigit(text[i]) || text[i] == '_'))
        {
            i++;
        }
        if (i == 0 || char.IsDigit(text[0]))
        {
            return false;
        }
        while (i < text.Length)
        {
            if (text[i] == '.')
            {
                int start = ++i;
                while (i < text.Length && (char.IsLetterOrDigit(text[i]) || text[i] == '_'))
                {
                    i++;
                }
                if (i == start)
                {
                    return false;
                }
            }
            else if (text[i] == '[')
            {
                int depth = 0;
                do
                {
                    depth += text[i] is '[' or '(' ? 1 : text[i] is ']' or ')' ? -1 : 0;
                    i++;
                }
                while (i < text.Length && depth != 0);
                if (depth != 0)
                {
                    return false;
                }
            }
            else
            {
                return false;
            }
        }
        return true;
    }

    // One call, `firstbithigh(t0)`, which a cast takes without brackets.
    private static bool IsCall(string text)
    {
        int open = text.IndexOf('(');
        return open > 0 && System.Text.RegularExpressions.Regex.IsMatch(text[..open], @"^[A-Za-z_]\w*$")
            && IsBracketed(text[open..]);
    }

    private static bool IsBracketed(string text)
    {
        if (text.Length < 2 || text[0] != '(' || text[^1] != ')')
        {
            return false;
        }
        int depth = 0;
        for (int i = 0; i < text.Length; i++)
        {
            depth += text[i] == '(' ? 1 : text[i] == ')' ? -1 : 0;
            if (depth == 0 && i != text.Length - 1)
            {
                return false;
            }
        }
        return depth == 0;
    }

    // A constant ±2^k: multiplying by it scales exactly, so it rounds alike wherever it goes.
    private static bool IsPowerOfTwoScale(HlslTreeNode node)
    {
        if (node is not ConstantNode constant)
        {
            return false;
        }
        int bits = System.BitConverter.SingleToInt32Bits(constant.Value);
        int exponent = (bits >> 23) & 0xFF;
        return (bits & 0x7FFFFF) == 0 && exponent != 0 && exponent != 0xFF;
    }

    // Whether the text is exactly one function call.
    // A `?` outside any brackets: the text is a select, or ends in one.
    private static bool HasTopLevelSelect(string text)
    {
        int depth = 0;
        foreach (char c in text)
        {
            depth += c is '(' or '[' ? 1 : c is ')' or ']' ? -1 : 0;
            if (c == '?' && depth == 0)
            {
                return true;
            }
        }
        return false;
    }

    // `max(a, b)` with its operands in their own order, as the max case writes it.
    private static string CanonicalMax(HlslTreeNode a, string aText, HlslTreeNode b, string bText)
    {
        return SortsAfter(a, aText, b, bText) ? $"max({bText}, {aText})" : $"max({aText}, {bText})";
    }

    // Every lane alike: the one node, or equal constants.
    private static bool IsOneValueRepeated(IEnumerable<HlslTreeNode> nodes)
    {
        HlslTreeNode first = nodes.First();
        return nodes.All(node => ReferenceEquals(node, first)
            || node is ConstantNode constant && first is ConstantNode firstConstant
                && constant.Value.Equals(firstConstant.Value));
    }

    // Every lane the one register lane, as a scalar broadcast across a vector.
    private static bool IsOneNodeRepeated(IEnumerable<HlslTreeNode> nodes)
    {
        HlslTreeNode first = nodes.First();
        return first is RegisterInputNode && nodes.Skip(1).Any() && nodes.All(node => ReferenceEquals(node, first));
    }

    /// <summary>
    /// Lanes that each add or subtract a lane of one vector to a lane of another,
    /// or are the other's lane alone, as one multiply-add by the signs:
    /// `uv.xy + float2(0, -1) * texel`, not `float2(uv.x, uv.y - texel.y)`. fxc's
    /// mad by l(0, -1, 1, -1) was folded lane by lane, and recompiled lane by lane
    /// each lane took a mov (a 3x3 PCF kernel, 42 instructions to 46).
    /// </summary>
    private string TrySignedOffsets(List<HlslTreeNode> components)
    {
        // Shader model 1-3 arithmetic is float; it records no kinds.
        if (components.Count < 2 || !_registers.IsShaderModel3OrEarlier && !components.All(IsFloatValued))
        {
            return null;
        }
        var bases = new List<HlslTreeNode>();
        var offsets = new List<HlslTreeNode>();
        var signs = new List<float>();
        foreach (HlslTreeNode component in components)
        {
            switch (component)
            {
                case AddOperation add when ScaledOffset(add) is (HlslTreeNode scaledBase, HlslTreeNode scaled, float scale):
                    bases.Add(scaledBase);
                    offsets.Add(scaled);
                    signs.Add(scale);
                    break;
                case AddOperation add:
                    bases.Add(add.Inputs[0]);
                    offsets.Add(add.Inputs[1]);
                    signs.Add(1);
                    break;
                case SubtractOperation subtract:
                    bases.Add(subtract.Inputs[0]);
                    offsets.Add(subtract.Inputs[1]);
                    signs.Add(-1);
                    break;
                default:
                    bases.Add(component);
                    offsets.Add(null);
                    signs.Add(0);
                    break;
            }
        }
        // Signs of one kind are a plain vector sum already. The signed lanes are
        // one instruction's, the mad the signs were folded out of.
        List<HlslTreeNode> signed = [.. components.Where((_, k) => signs[k] != 0)];
        if (signs.Distinct().Count() < 2 || signed.Count * 2 < components.Count
            || signed[0].SourceInstruction == 0
            || signed.Any(c => c.SourceInstruction != signed[0].SourceInstruction))
        {
            return null;
        }
        // Lanes of names alone: their text is the name and lane, compiled freely.
        if (!bases.Concat(offsets).All(n => n is null or RegisterInputNode or TempVariableNode))
        {
            return null;
        }
        return SignedOffsets(bases, offsets, signs);
    }

    // `k * x + base`: fxc's mad by l(-2, 0), its zero lane folded away.
    private static (HlslTreeNode Base, HlslTreeNode Offset, float Factor)? ScaledOffset(AddOperation add)
    {
        for (int side = 0; side < 2; side++)
        {
            if (add.Inputs[side] is MultiplyOperation product)
            {
                for (int factor = 0; factor < 2; factor++)
                {
                    if (product.Inputs[factor] is ConstantNode { Value: not 0 } constant && !float.IsNaN(constant.Value)
                        && product.Inputs[1 - factor] is not ConstantNode)
                    {
                        return (add.Inputs[1 - side], product.Inputs[1 - factor], constant.Value);
                    }
                }
            }
        }
        return null;
    }

    private string SignedOffsets(List<HlslTreeNode> bases, List<HlslTreeNode> offsets, List<float> signs)
    {
        List<string> baseParts = [.. bases.Select(b => Compile([b]))];
        if (SwizzleOfOneName(baseParts, allowMembers: true) is not (string baseName, string baseSwizzle))
        {
            return null;
        }
        // A lane alone was multiplied by zero.
        List<string> offsetParts = [.. offsets.Select(o => o == null ? null : Compile([o]))];
        string offsetName = offsetParts.Select(part => part == null ? null
            : System.Text.RegularExpressions.Regex.Match(part, @"^([A-Za-z_]\w*(?:\.[A-Za-z_]\w*)*)\.[xyzw]$") is { Success: true } m
                ? m.Groups[1].Value : "").FirstOrDefault(name => name != null);
        if (string.IsNullOrEmpty(offsetName))
        {
            return null;
        }
        // Its lanes in the result's places, `.xy` for two lanes, so the zero's
        // lane is known; fxc's mad read the offset that way. A variable without
        // that lane, `float2 t0` read as `t0.xyz`, does not compile: the zero
        // lane was a constant, not the variable's.
        int? offsetWidth = offsets.OfType<TempVariableNode>().FirstOrDefault()?.VariableSize;
        if (offsetWidth < offsetParts.Count)
        {
            return null;
        }
        // Every lane offset, the offset is read as it was: `texel.xyxy` for the
        // diagonal taps of a bloom's mad by l(1, -1, -1, 1).
        bool everyLane = offsetParts.All(part => part != null);
        for (int k = 0; k < offsetParts.Count && !everyLane; k++)
        {
            string inPlace = $"{offsetName}.{"xyzw"[k]}";
            if (offsetParts[k] != null && offsetParts[k] != inPlace)
            {
                return null;
            }
            offsetParts[k] = inPlace;
        }
        if (SwizzleOfOneName(offsetParts, allowMembers: true) is not (string offsetVector, string offsetSwizzle)
            || offsetVector != offsetName || offsetName == baseName)
        {
            return null;
        }
        // The base as its lanes compile together: `t2`, not `t2.xy`, for all of one.
        return $"{Compile(bases)} + float{signs.Count}({string.Join(", ", signs.Select(sign => Compile([new ConstantNode(sign)])))}) * {offsetName}.{offsetSwizzle}";
    }

    /// <summary>
    /// A column-major matrix's row, element by element, is the row: `dq[i][0]`,
    /// not `float4(dq[i][0][0], dq[i][0][1], dq[i][0][2], dq[i][0][3])`. Each
    /// element is its own register there, so nothing grouped the lanes before.
    /// </summary>
    private string MatrixRowOfElements(List<string> parts)
    {
        string prefix = null;
        for (int k = 0; k < parts.Count; k++)
        {
            var match = System.Text.RegularExpressions.Regex.Match(parts[k], @"^(.+\]|[A-Za-z_]\w*)\[(\d+)\]\[(\d+)\]$");
            string rowText = match.Success ? $"{match.Groups[1].Value}[{match.Groups[2].Value}]" : null;
            if (rowText == null || (prefix != null && rowText != prefix)
                || match.Groups[3].Value != k.ToString(System.Globalization.CultureInfo.InvariantCulture))
            {
                return null;
            }
            prefix = rowText;
        }
        string name = System.Text.RegularExpressions.Regex.Match(prefix, @"^[A-Za-z_]\w*").Value;
        if (_registers.ConstantDeclarations.FirstOrDefault(c => c.Name == name) is not ConstantDeclaration matrix
            || matrix.TypeInfo.Rows < 2 || matrix.TypeInfo.MemberInfo != null
            || matrix.TypeInfo.Columns < parts.Count)
        {
            return null;
        }
        return matrix.TypeInfo.Columns == parts.Count ? prefix : $"{prefix}.{"xyzw"[..parts.Count]}";
    }

    // Parts each a swizzle of the same plain name: the name and their lanes joined.
    // With members, `i.texcoord.x` is a lane of `i.texcoord`.
    private static (string Name, string Swizzle)? SwizzleOfOneName(List<string> parts, bool allowMembers = false)
    {
        string name = null;
        var swizzle = new System.Text.StringBuilder();
        foreach (string part in parts)
        {
            var match = System.Text.RegularExpressions.Regex.Match(part, allowMembers
                ? @"^([A-Za-z_]\w*(?:\.[A-Za-z_]\w*)*)\.([xyzw]{1,4})$"
                : @"^([A-Za-z_]\w*)\.([xyzw]{1,4})$");
            if (!match.Success || (name != null && match.Groups[1].Value != name))
            {
                return null;
            }
            name = match.Groups[1].Value;
            swizzle.Append(match.Groups[2].Value);
        }
        return swizzle.Length <= 4 ? (name, swizzle.ToString()) : null;
    }

    internal static bool IsOneCall(string text)
    {
        int open = text.IndexOf('(');
        if (open <= 0 || text[^1] != ')'
            || !text.Take(open).All(c => char.IsLetterOrDigit(c) || c == '_' || c == '.'))
        {
            return false;
        }
        int depth = 0;
        for (int i = open; i < text.Length; i++)
        {
            depth += text[i] == '(' ? 1 : text[i] == ')' ? -1 : 0;
            if (depth == 0 && i != text.Length - 1)
            {
                return false;
            }
        }
        return depth == 0;
    }

    private bool IsFloatRegister(RegisterInputNode register)
    {
        return _registers.GetDeclaredType(register.RegisterComponentKey) == DeclaredType.Float;
    }

    // The depth of the operands of the float arithmetic being compiled, or -1.
    // A conversion's operand or an array index deeper down is still an integer.
    private int _floatArithmeticOperandDepth = -1;

    // That float arithmetic, and the one a cast being compiled is an operand of.
    private Operation _floatArithmetic;
    private Operation _castOperandOf;

    // Likewise for integer arithmetic, where a float input read directly is its bits.
    private int _integerArithmeticOperandDepth = -1;

    // An integer variable read directly by float arithmetic holds a float's bits
    // (fxc reused the register), so it is read back with asfloat.
    private static bool IsIntegerVariableReadAsFloat(HlslTreeNode value)
    {
        return value is TempVariableNode { IsInteger: true, IsBool: false, IsBits: false, IsDouble: false };
    }

    /// <summary>
    /// An SM4 integer uniform or input read by float arithmetic with no conversion:
    /// fxc would have written utof/itof had the number been meant, so these are bits.
    /// Only where every reader that says anything says float.
    /// </summary>
    private bool IsIntegerRegisterReadAsFloat(HlslTreeNode value)
    {
        // A relative read is typed by its array's base register.
        RegisterComponentKey key = value switch
        {
            RegisterInputNode register => register.RegisterComponentKey,
            RelativeAddressNode relative => relative.RegisterComponentKey,
            _ => null,
        };
        if (key == null
            || key.RegisterKey is not D3D10RegisterKey
                { OperandType: OperandType.ConstantBuffer or OperandType.ImmediateConstantBuffer or OperandType.Input
                    or OperandType.InputPatchConstant or OperandType.InputControlPoint
                    or OperandType.OutputControlPoint })
        {
            return false;
        }
        return _registers.GetDeclaredType(key) is DeclaredType.Int or DeclaredType.Uint
            && ValueTypes.ReadAsInteger(value) == false;
    }

    // An operand of a bitwise op or shift: a float is reinterpreted with asint,
    // since its bits are wanted and HLSL rejects these ops on floats (X3082).
    /// <summary>
    /// An operand of an add or subtract. In integers, a value stored as a float -
    /// a float variable (a mask a float shares), or a groupshared member declared
    /// float holding integer bits - adds its bits, not the float: NaN for -1. A
    /// register read is reinterpreted on its own.
    /// </summary>
    private string CompileArithmeticOperand(IEnumerable<HlslTreeNode> operand, bool inIntegers)
    {
        return inIntegers && operand.All(a => a is TempVariableNode { IsInteger: false })
                || IsFloatTypedLoad(operand, inIntegers)
            ? $"asint({Compile(operand)})"
            : CompileOperand(operand);
    }

    private bool IsFloatTypedLoad(IEnumerable<HlslTreeNode> operand, bool inIntegers) =>
        inIntegers && operand.All(a => a is LoadStructuredNode && IsFloatValued(a));

    // reinterpretUnsigned: a float's bits go in as asuint, for a bitwise operand
    // of a uint, where asint would make a mixed int and uint expression.
    // A negative integer literal as the uint it converts to, in hex; null for others.
    /// <summary>
    /// A bit mask literal in hex where its bits say more than its value:
    /// `& 0xff00`, `& 0x7f800000`. Low masks (255, 1023, 65535) read as they are.
    /// </summary>
    private static string HexMask(HlslTreeNode node)
    {
        return node is ConstantNode { IntegerValue: int value } && value > 0
            && (value > 65535 || value >= 256 && (value & 1) == 0)
            ? $"0x{value:x}"
            : null;
    }

    private static string UnsignedLiteral(HlslTreeNode node)
    {
        return node is ConstantNode { IntegerValue: int value } && value < 0
            ? $"0x{unchecked((uint)value):x8}"
            : null;
    }

    private string CompileIntegerOperand(IEnumerable<HlslTreeNode> components, bool reinterpretUnsigned = false)
    {
        List<HlslTreeNode> list = components.ToList();
        // A condition as an integer is its mask; asint takes no bool.
        if (IsBoolean(list[0]) && list[0] is not ComparisonNode)
        {
            return $"({Compile(list)} ? -1 : 0)";
        }
        if (IsFloatValued(list[0]))
        {
            return $"{(reinterpretUnsigned ? "asuint" : "asint")}({AtFullPrecision(list, Compile(list))})";
        }
        // A select's float branch is bits here too.
        bool wasAssigningToInteger = _assigningToInteger;
        _assigningToInteger = true;
        try
        {
            return CompileOperand(list);
        }
        finally
        {
            _assigningToInteger = wasAssigningToInteger;
        }
    }

    /// <summary>
    /// An integer argument of an interlocked operation; a float there is its bits.
    /// </summary>
    public string CompileIntegerArgument(HlslTreeNode node, bool unsigned = false)
    {
        if (unsigned && UnsignedLiteral(node) is string literal)
        {
            return literal;
        }
        string compiled = CompileAsInteger([node]);
        if (!IsFloatValued(node))
        {
            return compiled;
        }
        // asint into a uint argument draws fxc warning X3203.
        return unsigned ? $"asuint({compiled})" : $"asint({compiled})";
    }

    // An atomic min or max takes the overload from the value's type, so a value
    // HLSL types the other way is cast.
    public string CompileMinMaxArgument(HlslTreeNode node, bool isUnsigned)
    {
        string compiled = CompileIntegerArgument(node, isUnsigned);
        if (IsFloatValued(node))
        {
            return compiled;
        }
        if (!isUnsigned)
        {
            return SignedOperand([node], compiled);
        }
        // A uint destination makes it unsigned too, but its type is not to hand; a
        // literal that is not negative reads the same either way.
        if (IsUnsignedAlready(node) || node is ConstantNode { Value: >= 0 })
        {
            return compiled;
        }
        return $"(uint){(IsBracketed(compiled) || IsPlainName(compiled) ? compiled : $"({compiled})")}";
    }

    // Whether a value is a float, from the value itself: its readers here are
    // integer instructions by construction.
    public bool IsFloatValued(HlslTreeNode node)
    {
        return node switch
        {
            TempVariableNode temp => !temp.IsInteger,
            RegisterInputNode register => IsFloatRegister(register),
            RelativeAddressNode relative => DeclaredTypeOfVertexRead(relative) == DeclaredType.Float,
            ConvertOperation convert => convert.TargetType is not ("int" or "uint"),
            // These read one type and make the other.
            FloatToHalfOperation => false,
            HalfToFloatOperation => true,
            BitsToDoubleOperation => true,
            // A condition is a mask, and SM4 makes ge its own operation.
            ComparisonNode or GreaterEqualOperation => false,
            IndexableTempLoadNode load => !load.IsIntegerElement,
            // A texel of a float view (a sample into a register a switch shares).
            TextureLoadOutputNode texel => !texel.IsIntegerTexel,
            ResourceLoadNode load => load.IsIntegerTexel == false,
            // A select of two floats is one, whatever its recorded facts say.
            MoveConditionalOperation select when IsFloatValued(select.Source1)
                && IsFloatValued(select.Source2) => true,
            // Recorded facts, which templates hand on to the nodes they build.
            Operation operation => ValueTypes.ComputesInIntegers(operation) == false,
            _ => false,
        };
    }

    /// <summary>
    /// Whether a value is an integer, a register read with no recorded kind by
    /// its declared type.
    /// </summary>
    private bool IsBoolConstantRead(HlslTreeNode node)
    {
        return node is RegisterInputNode { RegisterComponentKey.RegisterKey: D3D9RegisterKey { Type: RegisterType.Const } key }
            && _registers.FindConstant(key)?.TypeInfo.ParameterType is ParameterType.Bool;
    }

    // A read of an int or bool uniform through its shader model 3 float register.
    private bool IsIntegerConstantRead(HlslTreeNode node)
    {
        return node is RegisterInputNode { RegisterComponentKey.RegisterKey: D3D9RegisterKey { Type: RegisterType.Const } key }
            && _registers.FindConstant(key)?.TypeInfo.ParameterType is ParameterType.Int or ParameterType.Bool;
    }

    public bool IsIntegerValued(HlslTreeNode node)
    {
        // An SM4 register holds what it is declared, however it is read after.
        DeclaredType declared = node switch
        {
            RegisterInputNode { RegisterComponentKey.RegisterKey: D3D10RegisterKey } register
                => _registers.GetDeclaredType(register.RegisterComponentKey),
            RelativeAddressNode relative => DeclaredTypeOfVertexRead(relative),
            _ => DeclaredType.Unknown,
        };
        if (declared is DeclaredType.Int or DeclaredType.Uint)
        {
            return true;
        }
        // Nor does a float one become an integer by being read as bits.
        if (declared == DeclaredType.Float)
        {
            return false;
        }
        return ValueTypes.IsIntegerValue(node) == true;
    }

    // A stage input read through a dynamic vertex index (`patch[i].id`), or a
    // cbuffer array element (`n[j]`).
    private DeclaredType DeclaredTypeOfVertexRead(RelativeAddressNode relative)
    {
        // The immediate constant buffer: float4, or uint4 holding an integer table.
        if (relative.RegisterComponentKey.RegisterKey is D3D10RegisterKey { OperandType: OperandType.ImmediateConstantBuffer })
        {
            return _registers.GetDeclaredType(relative.RegisterComponentKey);
        }
        return relative.RegisterComponentKey.RegisterKey is D3D10RegisterKey
            {
                OperandType: OperandType.Input or OperandType.InputControlPoint or OperandType.OutputControlPoint
                    or OperandType.ConstantBuffer
            }
            ? _registers.GetDeclaredType(relative.RegisterComponentKey)
            : DeclaredType.Unknown;
    }

    /// <summary>
    /// Set while compiling a value assigned to an integer variable, so a constructor
    /// is not written `int2 t0 = float2(a, b)`.
    /// </summary>
    private bool _assigningToInteger;

    /// <summary>
    /// Like _assigningToInteger, but cleared on entering an operation.
    /// </summary>
    private bool _assignedDirectlyToInteger;

    // Assigning to a bool variable: comparisons construct a boolN, as an intN
    // would convert to it (`ine`) and back.
    private bool _assigningToBool;

    private static HlslTreeNode FactoredOfFoldedMultiply(HlslTreeNode node)
    {
        return node is not MultiplyOperation multiply
            ? node
            : multiply.Factor1 is ConstantNode ? multiply.Factor2 : multiply.Factor1;
    }

    // The constant factor, or a fresh 1 (not a graph node, so nothing reads it).
    private static HlslTreeNode FactorOfFoldedMultiply(HlslTreeNode node, bool integer = false)
    {
        return node is not MultiplyOperation multiply
            ? (integer ? new ConstantNode(1) : new ConstantNode(1f))
            : multiply.Factor1 is ConstantNode ? multiply.Factor1 : multiply.Factor2;
    }

    // Each lane's part of the register read and the value added to it, a fresh 0
    // where none is; null unless the reads make one vector.
    private (List<HlslTreeNode> Bases, List<HlslTreeNode> Added)? FoldedSumOverRead(
        List<HlslTreeNode> components, HlslTreeNode read)
    {
        List<HlslTreeNode> bases = [];
        List<HlslTreeNode> added = [];
        foreach (HlslTreeNode component in components)
        {
            if (component is not AddOperation sum)
            {
                bases.Add(component);
                added.Add(new ConstantNode(0f));
            }
            else if (_nodeGrouper.CanGroupComponents(sum.Addend2, read))
            {
                bases.Add(sum.Addend2);
                added.Add(sum.Addend1);
            }
            else if (_nodeGrouper.CanGroupComponents(sum.Addend1, read))
            {
                bases.Add(sum.Addend1);
                added.Add(sum.Addend2);
            }
            else
            {
                return null;
            }
        }
        return _nodeGrouper.GroupComponents(bases).Count == 1 ? (bases, added) : null;
    }

    private static bool HasConstantAddend(AddOperation add)
    {
        return add.Addend1 is ConstantNode || add.Addend2 is ConstantNode;
    }

    private static HlslTreeNode BaseOfFoldedAdd(HlslTreeNode node)
    {
        return node is not AddOperation add
            ? node
            : add.Addend1 is ConstantNode ? add.Addend2 : add.Addend1;
    }

    // The constant addend, or a fresh 0 (not a graph node, so nothing reads it).
    private static HlslTreeNode AddendOfFoldedAdd(HlslTreeNode node, bool integer = false)
    {
        return node is not AddOperation add
            ? (integer ? new ConstantNode(0) : new ConstantNode(0f))
            : add.Addend1 is ConstantNode ? add.Addend1 : add.Addend2;
    }

    /// <summary>
    /// Dots of several vectors with one other, written as the matrix multiply they
    /// are: `float3(dot(t, l), dot(b, l), dot(n, l))` is `mul(float3x3(t, b, n), l)`.
    /// The values are the same, but fxc lays out the rows of a matrix differently
    /// from separate vectors - it can keep one rotated for a cross product reading
    /// it, so the dot normalizing it sums in another order and rounds differently.
    /// </summary>
    private string TryCompileConstructedMatrixProduct(List<HlslTreeNode> components)
    {
        if (_registers.IsShaderModel3OrEarlier
            || components.Count is < 2 or > 4
            || !components.All(c => c is DotProductOperation { X: GroupNode, Y: GroupNode }))
        {
            return null;
        }
        List<DotProductOperation> dots = [.. components.Cast<DotProductOperation>()];
        GroupNode vector = (GroupNode)dots[0].Y;
        int width = vector.Length;
        if (width < 2
            || !dots.All(dot => ((GroupNode)dot.X).Length == width
                && (ReferenceEquals(dot.Y, vector) || NodeGrouper.AreNodesEquivalent(dot.Y.Inputs, vector.Inputs))))
        {
            return null;
        }
        string rows = string.Join(", ", dots.Select(dot => Compile([dot.X], width)));
        return $"mul(float{dots.Count}x{width}({rows}), {Compile([vector], width)})";
    }

    /// <summary>
    /// Dots against one weight vector over transposed values, written as a weighted
    /// sum: `float3(dot(float3(t1.x, t6.x, t0.x), k), ...)` is
    /// `t1 * k.x + t6 * k.y + t0 * k.z`. Taken only if the sum measures without
    /// vector constructors.
    /// </summary>
    private string TryCompileTransposedDots(List<HlslTreeNode> components)
    {
        if (!components.All(c => c is DotProductOperation))
        {
            return null;
        }
        List<DotProductOperation> dots = [.. components.Cast<DotProductOperation>()];
        for (int shared = 0; shared < 2; shared++)
        {
            if (dots[0].Inputs[shared] is not GroupNode weights || weights.Length < 2
                || !dots.All(dot => dot.Inputs[shared] is GroupNode other
                    && other.Length == weights.Length
                    && Enumerable.Range(0, weights.Length).All(j => SameValue(other[j], weights[j])))
                || !dots.All(dot => dot.Inputs[1 - shared] is GroupNode values
                    && values.Length == weights.Length)
                // A broadcast dot is one value, not a transpose (asked by value).
                || !Enumerable.Range(0, weights.Length).All(j => ColumnDiffers(dots, 1 - shared, j)))
            {
                continue;
            }
            if (TryCompileProductSums(dots.Select(dot => Enumerable.Range(0, weights.Length)
                .Select(j => (((GroupNode)dot.Inputs[1 - shared])[j], weights[j])).ToList()).ToList()) is string weighted)
            {
                return weighted;
            }
        }
        return null;
    }

    /// <summary>
    /// Dots each pairing the same components of two values, written as their
    /// products summed: `float4(dot(c.xy, t.xy), dot(c.zw, t.zw), dot(c.xz, t.xz), ...)`
    /// is `t.xzxy * c.xzxy + t.ywzw * c.ywzw`, a mul and a mad where the dots
    /// are a dp2 a component. Three components or more: two dots cost the same.
    /// </summary>
    private string TryCompileLaneDots(List<HlslTreeNode> components)
    {
        if (components.Count < 3 || !components.All(c => c is DotProductOperation dot
                && dot.Inputs[0] is GroupNode first && dot.Inputs[1] is GroupNode second
                && first.Length == second.Length
                && Enumerable.Range(0, first.Length).All(j =>
                    first[j] is IHasComponentIndex a && second[j] is IHasComponentIndex b
                    && a.ComponentIndex == b.ComponentIndex)))
        {
            return null;
        }
        List<DotProductOperation> dots = [.. components.Cast<DotProductOperation>()];
        int length = ((GroupNode)dots[0].Inputs[0]).Length;
        if (!dots.All(dot => ((GroupNode)dot.Inputs[0]).Length == length))
        {
            return null;
        }
        // In the dot's operand order, which is the instruction's from shader model 4;
        // shader model 3 dots put constants first, so their products put them last.
        int first = _registers.IsShaderModel3OrEarlier ? 1 : 0;
        return TryCompileProductSums(dots.Select(dot => Enumerable.Range(0, length)
            .Select(j => (((GroupNode)dot.Inputs[first])[j], ((GroupNode)dot.Inputs[1 - first])[j])).ToList()).ToList());
    }

    /// <summary>
    /// Each component as its products summed, for the compiler to group across
    /// components. Taken only if the sum measures without vector constructors.
    /// </summary>
    private string TryCompileProductSums(List<List<(HlslTreeNode Value, HlslTreeNode Weight)>> components)
    {
        var built = new List<HlslTreeNode>();
        var sums = new List<HlslTreeNode>();
        foreach (List<(HlslTreeNode Value, HlslTreeNode Weight)> factors in components)
        {
            // A weight of 1 or -1 is the value or its negation: `t1.zy - t1.yx`,
            // not `-1 * t1.yx + 1 * t1.zy`. Of two, the added one goes first, as
            // `-a + b` is `b - a` exactly.
            List<(HlslTreeNode Value, HlslTreeNode Weight)> terms = factors;
            if (terms.Count == 2 && ConstantMatcher.IsNegativeOne(terms[0].Weight)
                && !ConstantMatcher.IsNegativeOne(terms[1].Weight))
            {
                terms = [terms[1], terms[0]];
            }
            HlslTreeNode sum = null;
            foreach ((HlslTreeNode value, HlslTreeNode weight) in terms)
            {
                bool negated = ConstantMatcher.IsNegativeOne(weight);
                HlslTreeNode term;
                if (ConstantMatcher.IsOne(weight) || negated && sum != null)
                {
                    term = value;
                }
                else
                {
                    term = negated
                        ? new NegateOperation(value)
                        : new MultiplyOperation(value, weight) { ConsumesInteger = false };
                    built.Add(term);
                }
                if (sum != null)
                {
                    sum = negated
                        ? new SubtractOperation(sum, term) { ConsumesInteger = false }
                        : new AddOperation(sum, term) { ConsumesInteger = false };
                    built.Add(sum);
                }
                else
                {
                    sum = term;
                }
            }
            sums.Add(sum);
        }
        try
        {
            string measured = Measure([sums]).Recording[^1].Text;
            if (System.Text.RegularExpressions.Regex.IsMatch(measured, @"\b(float|int|uint|half|double|bool)[234]\("))
            {
                return null;
            }
            // Bracketed when nested: the node is a dot, which callers don't bracket.
            string weighted = Compile(sums);
            return _compileDepth > _topDepth ? $"({weighted})" : weighted;
        }
        finally
        {
            // Detach the temporary nodes from the graph's readers.
            foreach (HlslTreeNode node in built)
            {
                foreach (HlslTreeNode input in node.Inputs)
                {
                    input.Outputs.Remove(node);
                }
            }
            // And from the recording, or naming would see them twice.
            HashSet<HlslTreeNode> temporary = HlslTreeNode.NewNodeSet();
            temporary.UnionWith(built);
            Recording?.RemoveAll(record => record.Nodes.Any(temporary.Contains));
            GroupMatches?.RemoveAll(match => match.Any(temporary.Contains));
            Grouped?.ExceptWith(temporary);
        }
    }

    // Whether no two of the dots read the same value at this place of this side.
    private static bool ColumnDiffers(List<DotProductOperation> dots, int side, int place)
    {
        var column = dots.Select(dot => ((GroupNode)dot.Inputs[side])[place]).ToList();
        for (int a = 0; a < column.Count; a++)
        {
            for (int b = a + 1; b < column.Count; b++)
            {
                if (SameValue(column[a], column[b]))
                {
                    return false;
                }
            }
        }
        return true;
    }

    /// <summary>
    /// Dots that are a matrix multiply's rows out of order, as the multiply read
    /// through a swizzle; null where no order is the whole matrix.
    /// </summary>
    private string TryCompilePermutedMultiplication(List<HlslTreeNode> components)
    {
        foreach (int[] order in Orders(components.Count).Skip(1))
        {
            List<HlslTreeNode> rows = [.. order.Select(i => components[i])];
            MatrixMultiplicationContext multiplication =
                _nodeGrouper.MatrixMultiplicationGrouper.TryGetMultiplicationGroup(rows);
            if (multiplication == null || multiplication.MatrixRowCount != rows.Count)
            {
                continue;
            }
            MarkGrouped(rows, multiplication.Vector,
                multiplication.ElementIndexNode == null ? [] : [multiplication.ElementIndexNode],
                    multiplication.BlendNode == null ? [] : [multiplication.BlendNode]);
            string swizzle = string.Concat(Enumerable.Range(0, components.Count)
                .Select(i => "xyzw"[Array.IndexOf(order, i)]));
            return $"{_matrixMultiplicationCompiler.Compile(multiplication)}.{swizzle}";
        }
        return null;
    }

    // All permutations of 0..count-1, identity first.
    private static IEnumerable<int[]> Orders(int count)
    {
        static IEnumerable<int[]> Permute(int[] prefix, int[] rest)
        {
            if (rest.Length == 0)
            {
                yield return prefix;
                yield break;
            }
            for (int i = 0; i < rest.Length; i++)
            {
                foreach (int[] order in Permute([.. prefix, rest[i]], [.. rest.Where((_, j) => j != i)]))
                {
                    yield return order;
                }
            }
        }
        return Permute([], [.. Enumerable.Range(0, count)]);
    }

    private string CompileVectorConstructor(List<HlslTreeNode> components, IList<IList<HlslTreeNode>> componentGroups)
    {
        UngroupConstantGroups(componentGroups);

        // An integer assignment makes an int constructor only if no component is a
        // float; doubles always make a double vector.
        string integerType = _assigningToUnsigned ? "uint" : "int";
        // Mixed components assigned straight to an integer variable: it holds bits,
        // so the float components are reinterpreted.
        bool reinterpretFloats = _assignedDirectlyToInteger
            && components.Any(IsFloatValued) && !components.All(IsFloatValued);
        string type = components.All(IsDoubleValued)
            ? "double"
            : _assigningToBool
                && components.All(c => c is ComparisonNode or LogicalAndOperation or LogicalOrOperation)
                ? "bool"
            : reinterpretFloats || (_assigningToInteger && !components.Any(IsFloatValued))
                ? integerType
            // A float constructor reads a half cast lane at full precision, and fxc
            // then drops the _pp of the instruction computing it.
            : components.Any(c => c is ConvertOperation { TargetType: "half" })
                && components.All(c => IsHalfValued(c))
                ? "half"
                : "float";
        if (type == "float" && !reinterpretFloats && TrySignedOffsets(components) is string offsets)
        {
            return offsets;
        }
        var parts = new List<string>();
        for (int g = 0; g < componentGroups.Count; g++)
        {
            IList<HlslTreeNode> group = componentGroups[g];
            // A run of transposed dots beside other components is offered on its
            // own and stands as one argument.
            if (!reinterpretFloats && group.Count == 1 && group[0] is DotProductOperation)
            {
                int end = g;
                while (end + 1 < componentGroups.Count && componentGroups[end + 1].Count == 1
                    && componentGroups[end + 1][0] is DotProductOperation)
                {
                    end++;
                }
                if (end > g && end - g + 1 < components.Count
                    && TryCompileTransposedDots([.. componentGroups.Skip(g).Take(end - g + 1).Select(r => r[0])]) is string run)
                {
                    parts.Add(run);
                    g = end;
                    continue;
                }
            }
            // Lanes of one instruction beside others, scaled by one factor:
            // `float4(float3(r, g, b) * t, 1)` is the one mul fxc wrote, where
            // `float4(t * r, t * g, t * b, 1)` reads as three.
            if (type == "float" && !reinterpretFloats && OneInstructionRun(componentGroups, g) is int opEnd)
            {
                List<HlslTreeNode> lanes = [.. componentGroups.Skip(g).Take(opEnd - g + 1).Select(r => r[0])];
                parts.Add(CompileOperation((Operation)lanes[0], lanes, lanes.Count));
                g = opEnd;
                continue;
            }
            // Lanes dividing by one divisor divide once: `float3(a, b, c) / d` is
            // one div to fxc, three lanes of `a / d` three.
            if (type == "float" && !reinterpretFloats && SharedDivisorRun(componentGroups, g) is int runEnd)
            {
                List<HlslTreeNode> quotients = [.. componentGroups.Skip(g).Take(runEnd - g + 1).Select(r => r[0])];
                string dividends = string.Join(", ", quotients.Select(q => Compile([q.Inputs[0]])));
                string divisor = Compile([quotients[0].Inputs[1]]);
                parts.Add($"float{quotients.Count}({dividends}) / {(divisor.Contains(' ') ? $"({divisor})" : divisor)}");
                g = runEnd;
                continue;
            }
            // A bool converts by itself: no reinterpreting call around it.
            if (type == "float" && !reinterpretFloats && group.Count == 1 && BoolLane(group[0]) is string boolLane)
            {
                parts.Add(boolLane);
                continue;
            }
            // A half lane needs no cast to half.
            if (type == "half")
            {
                group = [.. group.Select(c => c is ConvertOperation { TargetType: "half" } cast
                    && IsHalfValued(cast.Value) ? cast.Value : c)];
            }
            string compiled = Compile(group, group.Count);
            if (reinterpretFloats && IsFloatValued(group[0]))
            {
                compiled = $"as{integerType}({compiled})";
            }
            // A float constructor read as floats: an integer variable in it holds
            // bits, as one read directly by float arithmetic does.
            else if (type == "float" && _readingAsFloat && group.All(IsIntegerVariableReadAsFloat))
            {
                compiled = $"asfloat({compiled})";
            }
            // A broadcast whose text stays scalar is repeated once per component;
            // a constructor does not pad scalars.
            int copies = group.Count > 1 && BroadcastsScalar(group) ? group.Count : 1;
            // An expression is swizzled rather than written out again for each lane:
            // `float4((0.8 * t + 0.2).xxx, 1)`.
            if (copies > 1 && !System.Text.RegularExpressions.Regex.IsMatch(compiled, @"^-?[\w.]+$"))
            {
                parts.Add((IsOneCall(compiled) ? compiled : $"({Unbracketed(compiled)})") + "." + new string('x', copies));
                continue;
            }
            parts.AddRange(Enumerable.Repeat(compiled, copies));
        }
        // Lanes of one product side by side are one swizzle of it:
        // `mul(v, m).xz`, not `float2(mul(v, m).x, mul(v, m).z)`.
        if (type == "float" && parts.Count > 1)
        {
            parts = MergeProductLanes(parts);
            if (parts.Count == 1)
            {
                return parts[0];
            }
        }
        // Lanes of one name in a type they already have are a swizzle of it, and
        // all of it in order the name: `g0`, not `int4(g0.x, g0.y, g0.z, g0.w)`.
        if (type == "float" && parts.Count > 1 && MatrixRowOfElements(parts) is string row)
        {
            return row;
        }
        if (parts.Count > 1 && SwizzleOfOneName(parts) is (string name, string swizzle)
            && (type == "float" ? components.All(IsFloatValued)
                : type is "int" or "uint" && !components.Any(IsFloatValued) && !components.Any(IsDoubleValued)))
        {
            return swizzle == "xyzw" ? name : $"{name}.{swizzle}";
        }
        // Each part is one argument among commas: the brackets a nested sum gets
        // are not needed there.
        return $"{type}{components.Count}({string.Join(", ", parts.Select(Unbracketed))})";
    }

    private static List<string> MergeProductLanes(List<string> parts)
    {
        var merged = new List<string>();
        foreach (string part in parts)
        {
            if (merged.Count != 0 && ProductLanes(merged[^1]) is (string product, string lanes)
                && ProductLanes(part) is (string next, string nextLanes) && next == product)
            {
                merged[^1] = $"{product}.{lanes}{nextLanes}";
            }
            else
            {
                merged.Add(part);
            }
        }
        return merged;
    }

    // `mul(...)` and its swizzle, where the call's brackets close at its end.
    private static (string Product, string Lanes)? ProductLanes(string part)
    {
        System.Text.RegularExpressions.Match match =
            System.Text.RegularExpressions.Regex.Match(part, @"^(mul\(.*\))\.([xyzw]+)$");
        if (!match.Success)
        {
            return null;
        }
        string product = match.Groups[1].Value;
        int depth = 0;
        for (int i = 0; i < product.Length; i++)
        {
            depth += product[i] == '(' ? 1 : product[i] == ')' ? -1 : 0;
            if (depth == 0 && i > 3 && i < product.Length - 1)
            {
                return null;
            }
        }
        return (product, match.Groups[2].Value);
    }

    /// <summary>
    /// The last group of a run of two or more one-lane groups from group g on that
    /// one instruction computes as products by one shared factor; null if there
    /// is none, or the run is the whole vector.
    /// </summary>
    private int? OneInstructionRun(IList<IList<HlslTreeNode>> groups, int g)
    {
        if (groups[g] is not [Operation first] || first.SourceInstruction == 0)
        {
            return null;
        }
        int end = g;
        while (end + 1 < groups.Count && groups[end + 1] is [HlslTreeNode next]
            && HlslTreeNode.IsSameInstruction(next, first))
        {
            end++;
        }
        if (end == g || end - g + 1 == groups.Count)
        {
            return null;
        }
        List<HlslTreeNode> lanes = [.. groups.Skip(g).Take(end - g + 1).Select(r => r[0])];
        // Only lanes scaled by one factor: other ops read as well lane by lane.
        return lanes.All(lane => lane is MultiplyOperation)
            && Enumerable.Range(0, 2).Any(side => lanes.All(lane => ReferenceEquals(lane.Inputs[side], lanes[0].Inputs[side])))
            && CountUngroupedOperands(lanes) == 1
            ? end
            : null;
    }

    /// <summary>
    /// The last group of a run of two or more one-lane divisions from group g on,
    /// all by equivalent divisors; null if there is none.
    /// </summary>
    private static int? SharedDivisorRun(IList<IList<HlslTreeNode>> groups, int g)
    {
        if (groups[g] is not [DivisionOperation first])
        {
            return null;
        }
        int end = g;
        while (end + 1 < groups.Count && groups[end + 1] is [DivisionOperation next]
            && NodeGrouper.AreNodesEquivalent(next.Inputs[1], first.Inputs[1]))
        {
            end++;
        }
        return end > g ? end : null;
    }

    /// <summary>
    /// A lane that is 1.0 or 0 by a bool, as the bool: a float constructor
    /// converts it, and fxc then ands the lanes' masks with 1.0 in one
    /// instruction, where a select or a step per lane is an and each.
    /// </summary>
    private string BoolLane(HlslTreeNode lane)
    {
        if (lane is MoveConditionalOperation select
            && select.Source1 is ConstantNode { IntegerValue: null, Value: 1 }
            && select.Source2 is ConstantNode { Value: 0 }
            && IsBoolean(select.Condition))
        {
            // A condition, not a float's bits: no asfloat around its mask.
            bool wasReadingAsFloat = _readingAsFloat;
            _readingAsFloat = false;
            try
            {
                return Compile([select.Condition]);
            }
            finally
            {
                _readingAsFloat = wasReadingAsFloat;
            }
        }
        if (lane is StepOperation step)
        {
            return $"{Bracketed(Compile([step.Value]))} >= {Bracketed(Compile([step.Edge]))}";
        }
        return null;

        static string Bracketed(string text) => text.Contains(' ') ? $"({text})" : text;
    }

    /// <summary>Whether the group is one value whose text is a scalar.</summary>
    // A dot operand that is one scalar in every lane, cast to the dot's width.
    private string WidenedScalar(HlslTreeNode side, string compiled, int width)
    {
        if (side is not GroupNode group || group.Inputs.Count != width || !BroadcastsScalar(group.Inputs))
        {
            return compiled;
        }
        string bracketed = IsBracketed(compiled) || !compiled.Contains(' ') ? compiled : $"({compiled})";
        return $"(float{width}){bracketed}";
    }

    private bool BroadcastsScalar(IList<HlslTreeNode> group)
    {
        HlslTreeNode head = group[0];
        return group.Skip(1).All(c => SameValue(c, head))
            && BroadcastWidth(head, group.Count) == 1;
    }

    private static bool SameValue(HlslTreeNode a, HlslTreeNode b)
    {
        return ReferenceEquals(a, b)
            || (a is DoubleConstantNode doubleA && b is DoubleConstantNode doubleB
                && doubleA.Value == doubleB.Value)
            || NodeGrouper.AreNodesEquivalent(a, b);
    }

    /// <summary>
    /// How wide a broadcast's text comes out when compiled with `requested`
    /// components. Must mirror what each compile case does with the width.
    /// </summary>
    private int BroadcastWidth(HlslTreeNode node, int requested)
    {
        switch (node)
        {
            case ConstantNode or DoubleConstantNode
                or DotProductOperation or LengthOperation or LoadStructuredNode
                or VectorComponentNode:
                return 1;
            case GroupNode vector:
                // Distinct components set their own width; a repeated one is as asked.
                return vector.Inputs.Skip(1).All(c => SameValue(c, vector.Inputs[0]))
                    ? requested
                    : vector.Inputs.Count;
            case MultiplyOperation:
                return MaxBroadcastWidth(node.Inputs, requested);
            // One value in every lane is a scalar cast, `(float)`; only a half
            // cast may leave its operand bare, as wide as that comes out.
            case ConvertOperation convert:
                return convert.TargetType == "half" ? requested : 1;
            case MoveConditionalOperation or CompareOperation:
                // The branches carry the width, not the condition.
                return MaxBroadcastWidth(node.Inputs.Skip(1), requested);
            case ComparisonNode comparison
                when comparison.IsUnsigned && !IsUnsignedAlready(comparison.Left)
                    && !IsUnsignedAlready(comparison.Right):
                // The (uintN) cast is as wide as the comparison.
                return requested;
            case TextureLoadOutputNode lod
                when lod.Controls.HasFlag(TextureLoadControls.CalculateLod):
                return 1;
            case RenderTargetSampleCountNode:
                return 1;
            case TempVariableNode:
                return 1;
            // Other component reads spread into a swizzle.
            case IHasComponentIndex:
                return requested;
            default:
                return MaxBroadcastWidth(node.Inputs, 1);
        }
    }

    private int MaxBroadcastWidth(IEnumerable<HlslTreeNode> nodes, int requested)
    {
        int width = 1;
        foreach (HlslTreeNode node in nodes)
        {
            width = Math.Max(width, BroadcastWidth(node, requested));
        }
        return width;
    }

    private static void UngroupConstantGroups(IList<IList<HlslTreeNode>> componentGroups)
    {
        int i = 0;
        while (i < componentGroups.Count)
        {
            var componentGroup = componentGroups[i];
            if (componentGroup.All(c => c is ConstantNode))
            {
                componentGroups.RemoveAt(i);
                foreach (var groupComponent in componentGroup)
                {
                    componentGroups.Insert(i, new[] { groupComponent });
                    i++;
                }
            }
            else
            {
                i++;
            }
        }
    }

    // Double literals: one number where all agree, else a double constructor.
    private string CompileDoubleConstant(List<HlslTreeNode> components)
    {
        string[] values = [.. components.Select(c =>
            ConstantFormatter.FormatHlsl(((DoubleConstantNode)c).Value))];
        if (values.All(v => v == values[0]))
        {
            return values[0];
        }
        return $"double{values.Length}({string.Join(", ", values)})";
    }

    private string CompileConstant(List<HlslTreeNode> components, int promoteToVectorSize)
    {
        var constantComponents = components.Cast<ConstantNode>().ToArray();
        string compiled = _constantCompiler.Compile(constantComponents, _assigningToUnsigned);
        return _compileDepth == _halfLiteralDepth && compiled.StartsWith("float") && IsConstructor(compiled)
            ? "half" + compiled["float".Length..]
            : compiled;
    }

    /// <summary>
    /// The depth whose literal vectors are operands of a _pp instruction. fxc shares a
    /// literal between instructions by value, and the first spelling's type decides:
    /// `half4(t, 1)` beside a float3(0, 0, 1) addend is a mov of a float 1, beside
    /// a half3(0, 0, 1) a mov_pp.
    /// </summary>
    private int _halfLiteralDepth = -1;

    // Every lane read by a half cast: one _pp instruction (D3D9 has no other half).
    private bool IsPartialPrecisionArithmetic(List<HlslTreeNode> components)
    {
        return _registers.IsShaderModel3OrEarlier
            && components.All(c => c.Outputs.Any(reader => reader is ConvertOperation { TargetType: "half" }));
    }

    // The literal operand of a folded zero's lanes, half where they are _pp.
    private string CompileLiteralOperand(List<HlslTreeNode> components, List<HlslTreeNode> literal)
    {
        int wasHalfLiteralDepth = _halfLiteralDepth;
        _halfLiteralDepth = IsPartialPrecisionArithmetic(components) ? _compileDepth + 1 : -1;
        try
        {
            return Compile(literal, literal.Count);
        }
        finally
        {
            _halfLiteralDepth = wasHalfLiteralDepth;
        }
    }

    /// <summary>
    /// Set while compiling a float operation's operands, where bits get an asfloat.
    /// </summary>
    private bool _readingAsFloat;

    private string CompileOperation(Operation operation, List<HlslTreeNode> components, int promoteToVectorSize)
    {
        bool wasReadingAsFloat = _readingAsFloat;
        // From what the operation computes in, else the value it makes. Bitwise ops
        // and moves are listed explicitly: they take whatever they are given.
        bool wasReadingAsBits = _readingAsBits;
        bool wasAssignedDirectly = _assignedDirectlyToInteger;
        int wasFloatArithmeticOperandDepth = _floatArithmeticOperandDepth;
        int wasIntegerArithmeticOperandDepth = _integerArithmeticOperandDepth;
        Operation wasFloatArithmetic = _floatArithmetic;
        Operation wasCastOperandOf = _castOperandOf;
        _castOperandOf = operation is ConvertOperation && _compileDepth == _floatArithmeticOperandDepth
            ? _floatArithmetic
            : null;
        _assignedDirectlyToInteger = false;
        _readingAsBits = operation is BitwiseAndOperation or BitwiseOrOperation or BitwiseXorOperation
            or BitwiseNotOperation or ShiftLeftOperation or ShiftRightOperation
            or BitFieldExtractOperation or BitFieldInsertOperation;
        _readingAsFloat = operation switch
        {
            BitwiseAndOperation or BitwiseOrOperation or BitwiseXorOperation
                or BitwiseNotOperation or ShiftLeftOperation or ShiftRightOperation
                or BitFieldExtractOperation or BitFieldInsertOperation
                or MoveOperation or MoveConditionalOperation => false,
            // itof reads an integer whatever its bits came from.
            ConvertOperation convert => convert.TargetType is "int" or "uint",
            // These test a float, though they make a mask; f32tof16 converts one
            // into half bits, so an integer variable holding float bits is asfloat.
            IsNotANumberOperation or IsInfiniteOperation or IsFiniteOperation
                or FloatToHalfOperation => true,
            _ => (ValueTypes.ComputesInIntegers(operation) ?? ValueTypes.IsIntegerValue(operation)) != true,
        };
        _floatArithmeticOperandDepth = _readingAsFloat
            && operation is AddOperation or SubtractOperation or MultiplyOperation
                or DivisionOperation or MultiplyAddOperation
            ? _compileDepth + 1
            : -1;
        _floatArithmetic = _floatArithmeticOperandDepth == -1 ? null : operation;
        int wasHalfLiteralDepth = _halfLiteralDepth;
        _halfLiteralDepth = _floatArithmeticOperandDepth != -1 && IsPartialPrecisionArithmetic(components)
            ? _floatArithmeticOperandDepth
            : -1;
        _integerArithmeticOperandDepth = !_readingAsFloat
            && ValueTypes.ComputesInIntegers(operation) == true
            && operation is AddOperation or SubtractOperation or MultiplyOperation
                or DivisionOperation or MultiplyAddOperation
            ? _compileDepth + 1
            : -1;
        try
        {
            return CompileOperationOperands(operation, components, promoteToVectorSize);
        }
        finally
        {
            _readingAsFloat = wasReadingAsFloat;
            _readingAsBits = wasReadingAsBits;
            _assignedDirectlyToInteger = wasAssignedDirectly;
            _floatArithmeticOperandDepth = wasFloatArithmeticOperandDepth;
            _integerArithmeticOperandDepth = wasIntegerArithmeticOperandDepth;
            _floatArithmetic = wasFloatArithmetic;
            _castOperandOf = wasCastOperandOf;
            _halfLiteralDepth = wasHalfLiteralDepth;
        }
    }

    /// <summary>
    /// Set while compiling a bitwise op's or shift's operands, so an integer texel
    /// is not wrapped in asfloat (`asfloat(mask.Load(p)) &amp; 4` is X3082).
    /// </summary>
    private bool _readingAsBits;

    // Set beside _assigningToInteger for an unsigned variable, so constants say uint.
    private bool _assigningToUnsigned;

    private string CompileOperationOperands(Operation operation, List<HlslTreeNode> components, int promoteToVectorSize)
    {
        switch (operation)
        {
            case NegateOperation _:
                {
                    string name = operation.Mnemonic;
                    IEnumerable<HlslTreeNode> input = components.Select(g => g.Inputs[0]);
                    // Unary minus binds before %: `-a % b` is (-a) % b, which a uint b
                    // makes a huge dividend. An integer quotient likewise.
                    bool isAssociative = AssociativityTester.TestForMultiplication(input.First())
                        && input.First() is not ModuloOperation
                        && !(input.First() is DivisionOperation && !IsFloatValued(input.First()));
                    if (components.All(_skippedNegations.Contains))
                    {
                        // The value stands as the product's operand: an integer
                        // variable in it is bits, asfloat as for any float operand.
                        int wasOperandDepth = _floatArithmeticOperandDepth;
                        _floatArithmeticOperandDepth = _compileDepth + 1;
                        try
                        {
                            string unsigned = Compile(input);
                            return isAssociative ? unsigned : $"({unsigned})";
                        }
                        finally
                        {
                            _floatArithmeticOperandDepth = wasOperandDepth;
                        }
                    }
                    string value = Compile(input);
                    return isAssociative
                        ? $"-{value}"
                        : $"-({value})";
                }

            // Before ConsumerOperation. HLSL picks firstbit_hi or firstbit_shi by
            // operand type, so the unsigned one casts where needed.
            case FirstBitHighOperation high:
                {
                    string value = Compile(components.Select(g => g.Inputs[0]));
                    if (high.IsUnsigned && !IsUnsignedAlready(high.Value))
                    {
                        string size = components.Count > 1 ? components.Count.ToString() : "";
                        // A cast binds tightly: `(uint)a + b` casts only a.
                        string cast = high.Value is RegisterInputNode or ConstantNode
                            or TempVariableNode or TempAssignmentNode
                            ? value
                            : $"({value})";
                        value = $"(uint{size}){cast}";
                    }
                    // firstbit_shi counts from the sign: a uint value would pick firstbit_hi.
                    else if (!high.IsUnsigned)
                    {
                        value = SignedOperand(components.Select(g => g.Inputs[0]), value);
                    }
                    return $"firstbithigh({value})";
                }

            // rcp() is Shader Model 5's; earlier compilers (the Xbox 360's
            // among them) have only the division, which fxc compiles to rcp.
            case ReciprocalOperation _ when _registers.IsShaderModel3OrEarlier:
                {
                    List<HlslTreeNode> divisor = [.. components.Select(g => g.Inputs[0])];
                    bool divisorIsAssociative = AssociativityTester.TestForMultiplication(divisor[0])
                        && divisor[0] is not MultiplyOperation && !IsQuotient(divisor);
                    string value = Compile(divisor);
                    // An integer divisor would divide as integers: an int uniform too,
                    // which shader model 3 keeps in a float register (`1 / steps` is 0).
                    string one = IsIntegerValued(divisor[0]) || divisor.Any(IsIntegerConstantRead) ? "1.0" : "1";
                    string quotient = divisorIsAssociative ? $"{one} / {value}" : $"{one} / ({value})";
                    // Bracketed when nested: the node is a call, which callers don't bracket.
                    return _compileDepth > _topDepth ? $"({quotient})" : quotient;
                }

            case ConsumerOperation _:
                {
                    string name = operation.HlslFunction;
                    var operand = components.Select(g => g.Inputs[0]).ToList();
                    string value = Compile(operand);
                    // imax(x, -x) takes the bits as signed; HLSL's abs of a uint does
                    // nothing (and its sign is 0 or 1), so a uint operand (a thread id,
                    // a uint buffer element, `id.x - 4`) is cast to int first.
                    if (operation is AbsoluteOperation or SignOperation)
                    {
                        value = SignedOperand(operand, value);
                    }
                    return $"{name}({value})";
                }

            case BitsToDoubleOperation _:
                {
                    // asdouble takes uints; grouped so a double2 is one call.
                    bool wasAssigningToUnsigned = _assigningToUnsigned;
                    _assigningToUnsigned = true;
                    try
                    {
                        string low = CompileAsInteger(components.Select(c => c.Inputs[0]));
                        string high = CompileAsInteger(components.Select(c => c.Inputs[1]));
                        return $"asdouble({low}, {high})";
                    }
                    finally
                    {
                        _assigningToUnsigned = wasAssigningToUnsigned;
                    }
                }

            case SignGreaterOrEqualOperation _:
            case SignLessOperation _:
                {
                    // sge and slt yield 1 or 0; there is no HLSL function for them.
                    string comparison = operation is SignLessOperation ? "<" : ">=";
                    string value1 = CompileOperand(components.Select(g => g.Inputs[0]));
                    string value2 = CompileOperand(components.Select(g => g.Inputs[1]));
                    // `x > 0 ? 1 : 0`, as written, not `(0 < x) ? 1 : 0`: the value first.
                    if (components.All(g => g.Inputs[0] is ConstantNode))
                    {
                        return $"{value2} {(operation is SignLessOperation ? ">" : "<=")} {value1} ? 1 : 0";
                    }
                    return $"({value1} {comparison} {value2}) ? 1 : 0";
                }

            case ShiftLeftOperation _:
                {
                    // fxc emits ishl for a multiply by a power of two; writing it back
                    // as a multiply also avoids `<<` on an untyped float temp.
                    var amount = components.Select(g => g.Inputs[1]).ToList();
                    if (IsWrittenAsMultiply(components) && amount[0] is ConstantNode shift)
                    {
                        // Bracket a sum: `(a + b) * 65536`.
                        var shifted = components.Select(g => g.Inputs[0]).ToList();
                        // A float-typed value is shifted as its bits: asint, or the
                        // product is a float multiply (or X3082 under a `&`).
                        string value = CompileIntegerOperand(shifted);
                        return string.Format("{0} * {1}",
                            IsSum(shifted[0]) ? $"({value})" : value,
                            1 << (int)shift.Value);
                    }
                    return string.Format("{0} << {1}",
                        CompileIntegerOperand(components.Select(g => g.Inputs[0])),
                        CompileOperand(amount));
                }

            case ShiftRightOperation shiftRight:
                {
                    // A float's bits shifted unsigned are asuint's, not a cast of asint's.
                    bool shiftsFloatBits = shiftRight.IsUnsigned && IsFloatValued(shiftRight.Inputs[0])
                        && !IsBoolean(shiftRight.Inputs[0]);
                    string value = CompileIntegerOperand(components.Select(g => g.Inputs[0]), shiftsFloatBits);
                    // HLSL picks the >> kind from the operand type, so ushr casts to
                    // uintN (a bare (uint) over a vector is X3014).
                    if (shiftsFloatBits)
                    {
                    }
                    else if (shiftRight.IsUnsigned && !IsUnsignedAlready(shiftRight.Inputs[0]))
                    {
                        string size = components.Count > 1 ? components.Count.ToString() : "";
                        value = $"(uint{size}){value}";
                    }
                    // And ishr casts a uint value to int, or it fills with zeros.
                    else if (!shiftRight.IsUnsigned)
                    {
                        value = SignedOperand(components.Select(g => g.Inputs[0]), value);
                    }
                    return string.Format("{0} >> {1}", value,
                        CompileOperand(components.Select(g => g.Inputs[1])));
                }

            case BitFieldExtractOperation extract:
                return CompileBitFieldExtract(extract, components);

            case BitFieldInsertOperation _:
                return CompileBitFieldInsert(components);

            case BitwiseNotOperation _:
                {
                    IEnumerable<HlslTreeNode> input = components.Select(g => g.Inputs[0]);
                    // A float's bits, or a condition's mask: `~` takes only an
                    // integer (X3082). Either is a call or bracketed already.
                    if (IsFloatValued(input.First()) || IsBoolean(input.First()))
                    {
                        return $"~{CompileIntegerOperand(input)}";
                    }
                    bool isAssociative = AssociativityTester.TestForMultiplication(input.First());
                    string value = Compile(input);
                    return isAssociative ? $"~{value}" : $"~({value})";
                }

            case BitwiseAndOperation _:
            case BitwiseOrOperation _:
            case BitwiseXorOperation _:
                {
                    string bitwise = operation switch
                    {
                        BitwiseAndOperation _ => "&",
                        BitwiseOrOperation _ => "|",
                        _ => "^",
                    };
                    var operand1 = components.Select(g => g.Inputs[0]);
                    var operand2 = components.Select(g => g.Inputs[1]);
                    string text1 = CompileIntegerOperand(operand1, _assigningToUnsigned);
                    string text2 = CompileIntegerOperand(operand2, _assigningToUnsigned);
                    // A mask beside a uint is the uint it converts to: `key ^ 0x80000000`,
                    // not `key ^ -2147483648`.
                    if (components.Count == 1)
                    {
                        // fxc types a hex literal uint, whatever its value: only beside
                        // a uint, or `(asint(f) & 0x7f800000) - bias` shifts unsigned.
                        if (IsUnsignedAlready(operand1.First()))
                        {
                            text2 = HexMask(operand2.First()) ?? text2;
                        }
                        if (IsUnsignedAlready(operand2.First()))
                        {
                            text1 = HexMask(operand1.First()) ?? text1;
                        }
                        if (IsUnsignedAlready(operand1.First()) && UnsignedLiteral(operand2.First()) is string literal2)
                        {
                            text2 = literal2;
                        }
                        else if (IsUnsignedAlready(operand2.First()) && UnsignedLiteral(operand1.First()) is string literal1)
                        {
                            text1 = literal1;
                        }
                    }
                    // An accumulation names its variable first, `t1 = t1 | bit`; other
                    // operands go in canonical order, since fxc's schedule varies.
                    bool accumulates = _compileDepth == _topDepth && _assignedVariables != null;
                    if (accumulates && operand2.All(_assignedVariables.Contains)
                        && !operand1.Any(_assignedVariables.Contains))
                    {
                        (text1, text2) = (text2, text1);
                    }
                    else if (!(accumulates && operand1.Concat(operand2).Any(_assignedVariables.Contains))
                        && CanReorder(operand1, operand2, products: true)
                        && SortsAfter(operand1.First(), text1, operand2.First(), text2))
                    {
                        (text1, text2) = (text2, text1);
                    }
                    return $"{BracketedForBitwise(text1, bitwise)} {bitwise} {BracketedForBitwise(text2, bitwise)}";
                }

            case AddOperation _:
                {
                    if (TryCompileFaceForward(components) is string flippedNormal)
                    {
                        return flippedNormal;
                    }
                    var addend1 = components.Select(g => g.Inputs[0]);
                    var addend2 = components.Select(g => g.Inputs[1]);
                    if (TryCompileNegatedProductAdd(components) is string difference)
                    {
                        return difference;
                    }
                    bool decided = true;
                    // A sum written as one call, `cross(a, b)`, needs no brackets: it
                    // is no sum for the order either.
                    bool sum1 = IsSumOrMad(addend1.First()) && !IsWrittenAsCall(addend1);
                    bool sum2 = IsSumOrMad(addend2.First()) && !IsWrittenAsCall(addend2);
                    // The sum goes first: `b + c + a` keeps the order `a + (b + c)`
                    // computed, unlike `a + b + c`. A mad is a sum too, and second it
                    // needs brackets (gbuffer_write).
                    if (sum2 && !sum1)
                    {
                        (addend1, addend2) = (addend2, addend1);
                    }
                    // An accumulation names what it adds to first: `t0 = t0 + x`, and
                    // deeper, `t9 = t9 + a * w + b * w`, not `a * w + t9 + b * w`.
                    else if (_assignedVariables != null
                        && (_compileDepth == _topDepth || IsProductAddend(addend1.First()))
                        && addend2.All(_assignedVariables.Contains)
                        && !addend1.Any(_assignedVariables.Contains))
                    {
                        (addend1, addend2) = (addend2, addend1);
                    }
                    // A select goes second: `x + (c ? a : b)`.
                    else if (addend1.First() is MoveConditionalOperation or CompareOperation
                        && addend2.First() is not (MoveConditionalOperation or CompareOperation)
                        && !IsSum(addend2.First())
                        && !(_assignedVariables != null && addend1.Any(_assignedVariables.Contains)))
                    {
                        (addend1, addend2) = (addend2, addend1);
                    }
                    else
                    {
                        decided = sum1 || sum2
                            || (_assignedVariables != null
                                && addend1.Concat(addend2).Any(_assignedVariables.Contains)
                                && _compileDepth == _topDepth);
                    }
                    // An integer add of a float variable adds its bits (a mask kept in
                    // a variable a float shares), not the float: NaN for -1. A register
                    // read is reinterpreted on its own.
                    bool integerAdd = ValueTypes.ComputesInIntegers((Operation)components[0]) == true;
                    string right = CompileArithmeticOperand(addend2, integerAdd);
                    string leftText = CompileArithmeticOperand(addend1, integerAdd);
                    // Otherwise canonical order, as fxc's schedule picks either.
                    bool namedPair = _compileDepth == _topDepth
                        && addend1.All(a => a is TempVariableNode) && addend2.All(a => a is TempVariableNode);
                    // Not a float sum a normalize reads: which side is which decides
                    // whether fxc keeps its nrm (point_lights' `normalize(t12 + t10)`).
                    // Nor two selects, whose variables are named in the order they are
                    // read: put in order by text, they would swap names each round.
                    bool floatsInOrder = !components.Any(sum => sum.Outputs.Any(reader => reader is NormalizeOutputNode))
                        && !(addend1.First() is MoveConditionalOperation && addend2.First() is MoveConditionalOperation);
                    // A product goes first, in the shape of fxc's mad, `a * b + c`:
                    // written second it can cost an instruction (packed_cbuffer's
                    // `t0 - 0.02 * t5`). Two products, or none, go by their text.
                    bool product1 = IsProductAddend(addend1.First());
                    bool product2 = IsProductAddend(addend2.First());
                    // A dot written out is a sum, and goes first as one: second it
                    // needs brackets (gbuffer_write).
                    bool writtenSum1 = addend1.First() is DotProductOperation && IsBracketed(leftText);
                    bool writtenSum2 = addend2.First() is DotProductOperation && IsBracketed(right);
                    if (!decided && writtenSum2 && !writtenSum1 && !IsBracketed(leftText))
                    {
                        (addend1, addend2) = (addend2, addend1);
                        (leftText, right) = (right[1..^1], leftText);
                    }
                    else if (!decided && writtenSum1)
                    {
                        leftText = leftText[1..^1];
                    }
                    else if (!decided && !writtenSum2 && (namedPair || floatsInOrder)
                        && CanReorder(addend1, addend2, products: true)
                        && (product2 && !product1
                            || product1 == product2 && SortsAfter(addend1.First(), leftText, addend2.First(), right)))
                    {
                        (addend1, addend2) = (addend2, addend1);
                        (leftText, right) = (right, leftText);
                    }
                    // A shift written as a multiply binds as one: `x * 2 + y`, `y + x * 2`.
                    if (IsWrittenAsMultiply(addend1.ToList()) && IsBracketed(leftText))
                    {
                        leftText = leftText[1..^1];
                    }
                    if (IsWrittenAsMultiply(addend2.ToList()) && IsBracketed(right))
                    {
                        right = right[1..^1];
                    }
                    // `0.5 - 0.5 * y`, not `0.5 + -0.5 * y`; negation is exact.
                    if (!IsSum(addend2.First()) && IsNegatedProduct(right))
                    {
                        return $"{leftText} - {right[1..]}";
                    }
                    // `2 * x` for fxc's `add r0, x, x`: a value added to itself is doubled.
                    if (!integerAdd && leftText == right
                        && components.All(sum => ReferenceEquals(sum.Inputs[0], sum.Inputs[1])
                            || NodeGrouper.AreNodesEquivalent(sum.Inputs[0], sum.Inputs[1])))
                    {
                        return IsBareOperand(right) ? $"2 * {right}" : $"2 * ({right})";
                    }
                    return string.Format("{0} + {1}",
                        leftText,
                        IsSum(addend2.First()) && !IsOneCall(right) ? $"({right})" : right);
                }

            case SubtractOperation _:
                {
                    if (TryCompileDeterminant(components) is string subtractDeterminant)
                    {
                        return subtractDeterminant;
                    }
                    bool integerSubtract = ValueTypes.ComputesInIntegers((Operation)components[0]) == true;
                    var subtrahend = components.Select(g => g.Inputs[1]).ToList();
                    string right = CompileArithmeticOperand(subtrahend, integerSubtract);
                    // Any lane being a sum makes the vector's text one, not only the first:
                    // `v - (c.xyz + float3(0, 0, 512))`, never `v - c.xyz + float3(0, 0, 512)`.
                    return string.Format("{0} - {1}",
                        CompileArithmeticOperand(components.Select(g => g.Inputs[0]), integerSubtract),
                        subtrahend.Any(IsSum) ? $"({right})" : right);
                }

            case MultiplyOperation _:
                {
                    var multiplicand1 = components.Select(g => g.Inputs[0]);
                    var multiplicand2 = components.Select(g => g.Inputs[1]);

                    if (!(multiplicand1.First() is ConstantNode) && multiplicand2.First() is ConstantNode)
                    {
                        var temp = multiplicand1;
                        multiplicand1 = multiplicand2;
                        multiplicand2 = temp;
                    }

                    // In integers, a float-typed load is its bits, as for an add.
                    bool integerMultiply = ValueTypes.ComputesInIntegers((Operation)components[0]) == true;
                    // A scalar the other side's lanes all multiply is written once,
                    // `t0.xyz * p.y`, not `t0.xyz * p.yyy`: the vector sets the width.
                    int promote1 = promoteToVectorSize, promote2 = promoteToVectorSize;
                    if (promoteToVectorSize > 1 && components.Count == promoteToVectorSize)
                    {
                        bool same1 = IsOneNodeRepeated(multiplicand1), same2 = IsOneNodeRepeated(multiplicand2);
                        // The other side must differ by lane, or it is a scalar too and
                        // the product would lose its width (`3 * texcoord.yyy`).
                        if (same1 && !IsOneValueRepeated(multiplicand2))
                        {
                            multiplicand1 = multiplicand1.Take(1).ToList();
                            promote1 = 1;
                        }
                        else if (same2 && !IsOneValueRepeated(multiplicand1))
                        {
                            multiplicand2 = multiplicand2.Take(1).ToList();
                            promote2 = 1;
                        }
                    }
                    string first = IsFloatTypedLoad(multiplicand1, integerMultiply)
                        ? $"asint({Compile(multiplicand1, promote1)})"
                        : Compile(multiplicand1, promote1);
                    string second = IsFloatTypedLoad(multiplicand2, integerMultiply)
                        ? $"asint({Compile(multiplicand2, promote2)})"
                        : Compile(multiplicand2, promote2);
                    // Otherwise canonical order, as fxc's schedule picks either: two
                    // named values at the top, or two operands neither a constant.
                    if ((_compileDepth == _topDepth
                            && multiplicand1.All(m => m is TempVariableNode) && multiplicand2.All(m => m is TempVariableNode)
                            || CanonicalProduct(multiplicand1, first, multiplicand2, second))
                        && SortsAfter(multiplicand1.First(), first, multiplicand2.First(), second)
                        // A chain goes first, `a * b * c` rather than `c * (a * b)`.
                        || ChainGoesFirst(multiplicand1, multiplicand2))
                    {
                        (multiplicand1, multiplicand2) = (multiplicand2, multiplicand1);
                        (first, second) = (second, first);
                    }
                    // Keep `a * (b / c)`: `a * b / c` rounds differently. Every lane: one
                    // whose zero was folded away is bare beside a sum.
                    bool firstIsAssociative = multiplicand1.All(AssociativityTester.TestForMultiplication);
                    // `%` binds like `/`: `3 * (i % 3)`, not `(3 * i) % 3`. A product
                    // on the right keeps its brackets beside a constant too: fxc multiplies
                    // in the order written, and `0.9 * a * b` rounds as `(0.9 * a) * b`.
                    // Integers, and a power of two's exact scaling, round alike either way.
                    bool secondIsAssociative = multiplicand2.All(AssociativityTester.TestForMultiplication)
                        && !IsQuotient(multiplicand2)
                        && multiplicand2.First() is not ModuloOperation
                        && !(multiplicand2.First() is MultiplyOperation
                            && (multiplicand1.First() is not ConstantNode
                                || (!integerMultiply && !multiplicand1.All(IsPowerOfTwoScale))));
                    // Whatever the node, a ternary in the text binds looser than `*`.
                    firstIsAssociative &= !HasTopLevelSelect(first);
                    secondIsAssociative &= !HasTopLevelSelect(second);
                    return (firstIsAssociative || IsOneCall(first) ? first : $"({first})")
                        + " * "
                        + (secondIsAssociative || IsOneCall(second) ? second : $"({second})");
                }

            case ModuloOperation _:
                {
                    var dividend = components.Select(g => g.Inputs[0]).ToList();
                    var divisor = components.Select(g => g.Inputs[1]).ToList();
                    string left = CompileOperand(dividend);
                    string right = CompileOperand(divisor);
                    if (components.First() is ModuloOperation { IsSigned: true })
                    {
                        (left, right) = (SignedOperand(dividend, left), SignedOperand(divisor, right));
                    }
                    else
                    {
                        (left, right) = UnsignedOperands(dividend, left, divisor, right);
                    }
                    // % binds like /: bracket a sum, and a divisor that is a product
                    // or quotient. Any lane being one makes the vector's text one.
                    bool bracketDividend = dividend.Any(IsSum);
                    bool bracketDivisor = divisor.Any(d => IsSum(d) || d is MultiplyOperation or ModuloOperation)
                        || IsQuotient(divisor);
                    return string.Format("{0} % {1}",
                        bracketDividend ? $"({left})" : left,
                        bracketDivisor ? $"({right})" : right);
                }

            case DivisionOperation _:
                {
                    var dividend = components.Select(g => g.Inputs[0]).ToList();
                    var divisor = components.Select(g => g.Inputs[1]).ToList();

                    // rsq is parsed as 1 / sqrt for the templates; one no template
                    // took is written back as rsqrt.
                    if (ConstantMatcher.IsOne(dividend.First())
                        && divisor.First() is SquareRootOperation
                        && components.First() is DivisionOperation { IsDivideInstruction: false })
                    {
                        return $"rsqrt({Compile(divisor.Select(d => d.Inputs[0]))})";
                    }
                    // So is one by an rsq's length that normalize did not take
                    // (`normalize(v).xyz` of a float4 v): SM4 divides by a length. SM3
                    // has no divide, so its a / length(v) is the rsq it was; XNA's
                    // Xbox 360 compiler makes the same code of either spelling.
                    if (!_registers.IsShaderModel3OrEarlier
                        && divisor.First() is LengthOperation { IsReciprocalRoot: true } rootLength
                        && divisor.All(d => ReferenceEquals(d, rootLength)))
                    {
                        string vector = Compile([rootLength.Inputs[0]]);
                        if (dividend.All(ConstantMatcher.IsOne))
                        {
                            return $"rsqrt(dot({vector}, {vector}))";
                        }
                        string factor = Compile(dividend);
                        return string.Format(
                            AssociativityTester.TestForMultiplication(dividend.First()) ? "{0} * rsqrt(dot({1}, {1}))" : "({0}) * rsqrt(dot({1}, {1}))",
                            factor, vector);
                    }
                    // A multiply by an rsq is one too: a / sqrt(x) is a sqrt and a div.
                    if (divisor.All(d => d is SquareRootOperation { IsReciprocalRoot: true }))
                    {
                        string factor = Compile(dividend);
                        return string.Format(
                            AssociativityTester.TestForMultiplication(dividend.First()) ? "{0} * rsqrt({1})" : "({0}) * rsqrt({1})",
                            factor, Compile(divisor.Select(d => d.Inputs[0])));
                    }

                    // A divisor that is a product or quotient needs brackets too. One
                    // lane needing them makes the whole vector's text need them.
                    bool dividendIsAssociative = dividend.All(AssociativityTester.TestForMultiplication);
                    bool divisorIsAssociative = divisor.All(AssociativityTester.TestForMultiplication)
                        && !divisor.Any(d => d is MultiplyOperation) && !IsQuotient(divisor);
                    string format = (dividendIsAssociative ? "{0}" : "({0})")
                        + " / "
                        + (divisorIsAssociative ? "{1}" : "({1})");

                    string quotientLeft = Compile(dividend);
                    string quotientRight = Compile(divisor);
                    if (components.First() is DivisionOperation { IsSigned: true })
                    {
                        (quotientLeft, quotientRight) =
                            (SignedOperand(dividend, quotientLeft), SignedOperand(divisor, quotientRight));
                        // A cast is a unary prefix: no brackets needed around it.
                        format = (dividendIsAssociative || quotientLeft.StartsWith("(int") ? "{0}" : "({0})")
                            + " / "
                            + (divisorIsAssociative || quotientRight.StartsWith("(int") ? "{1}" : "({1})");
                    }
                    // udiv's quotient; a float division consumes no integers.
                    else if (components.First().ConsumesInteger == true)
                    {
                        (quotientLeft, quotientRight) =
                            UnsignedOperands(dividend, quotientLeft, divisor, quotientRight);
                        format = (dividendIsAssociative || quotientLeft.StartsWith("(uint") ? "{0}" : "({0})")
                            + " / "
                            + (divisorIsAssociative || quotientRight.StartsWith("(uint") ? "{1}" : "({1})");
                    }
                    return string.Format(format, quotientLeft, quotientRight);
                }

            case MaximumOperation _:
            case MinimumOperation _:
            case PowerOperation _:
            case ArcTangent2Operation _:
                {
                    // min/max pick the overload from the operands: one unsigned operand
                    // makes the call unsigned, and imin/imax cast unsigned operands to
                    // int. Each operand is compiled once, its cast decided first: a
                    // second compile records it twice, which reads as a value written
                    // out twice and names it (`uint t4 = g0; min(t4, 32)`).
                    bool isUnsigned = operation is MinimumOperation { IsUnsigned: true }
                        or MaximumOperation { IsUnsigned: true };
                    string size = components.Count > 1 ? components.Count.ToString() : "";
                    bool castsToUnsigned = isUnsigned
                        && !IsUnsignedAlready(operation.Inputs[0]) && !IsUnsignedAlready(operation.Inputs[1]);
                    bool castsToInt = !isUnsigned && operation is MinimumOperation or MaximumOperation
                        && ValueTypes.ComputesInIntegers(operation) == true;
                    string CompileOperandOf(int index, string cast) => cast != null
                        ? $"({cast}{size}){CompileOperand(components.Select(g => g.Inputs[index]))}"
                        : Compile(components.Select(g => g.Inputs[index]));
                    var value1 = CompileOperandOf(0, castsToUnsigned ? "uint"
                        : castsToInt && IsUnsignedAlready(operation.Inputs[0]) ? "int" : null);
                    var value2 = CompileOperandOf(1,
                        castsToInt && IsUnsignedAlready(operation.Inputs[1]) ? "int" : null);

                    var name = operation.HlslFunction;
                    // min and max take their operands in an order of their own, as
                    // fxc's schedule picks either.
                    if (operation is MinimumOperation or MaximumOperation
                        && CanReorder(components.Select(g => g.Inputs[0]), components.Select(g => g.Inputs[1]), products: true)
                        && SortsAfter(operation.Inputs[0], value1, operation.Inputs[1], value2))
                    {
                        (value1, value2) = (value2, value1);
                    }

                    return $"{name}({value1}, {value2})";
                }

            case ConvertOperation convert:
                {
                    // A cast binds tightly: `(int)a + b` converts only a.
                    var value = components.Select(g => g.Inputs[0]).ToList();
                    string compiledValue;
                    // Built as an integer constructor, of the conversion's signedness.
                    bool constructed = false;
                    // Lanes of one utof/itof over unlike values: an integer constructor,
                    // `(float2)uint2(a & 1, a >> 1)`.
                    if (convert.SourceUnsigned != null && convert.TargetType is "float" or "double" or "min16float" or "min10float"
                        && value.Count > 1 && _nodeGrouper.GroupComponents(value).Count > 1)
                    {
                        bool wasAssigningToUnsigned = _assigningToUnsigned;
                        _assigningToUnsigned = convert.SourceUnsigned == true;
                        try
                        {
                            compiledValue = CompileAsInteger(value);
                            constructed = IsConstructor(compiledValue);
                        }
                        finally
                        {
                            _assigningToUnsigned = wasAssigningToUnsigned;
                        }
                    }
                    // itof/utof of a float-declared value converts its bits.
                    else if (convert.SourceUnsigned != null && convert.TargetType is "float" or "double" or "min16float" or "min10float"
                        && value.All(IsFloatValued))
                    {
                        compiledValue = $"{(convert.SourceUnsigned == true ? "asuint" : "asint")}({AtFullPrecision(value, Compile(value))})";
                    }
                    else
                    {
                        compiledValue = Compile(value);
                    }
                    bool isSingleTerm = value[0] is RegisterInputNode
                        || value[0] is ConstantNode
                        || value[0] is TempVariableNode or LoopCounterNode
                        || value[0] is ConvertOperation
                        // Calls (and negation) need no extra brackets.
                        || value[0] is ConsumerOperation
                        || value[0] is MaximumOperation or MinimumOperation
                            or PowerOperation or ArcTangent2Operation or ClampOperation or SmoothStepOperation
                            or LinearInterpolateOperation or FusedMultiplyAddOperation
                            or DotProductOperation or LengthOperation
                            or FirstBitHighOperation
                        || value[0] is VectorComponentNode;
                    // A value HLSL types half already. Literals alone take the type of
                    // what reads them, so a half operand has to be there too. Read by
                    // arithmetic, the brackets stay where they group: `a + (b + c)`
                    // is not the sum fxc makes of `a + b + c`.
                    // Only once written: names are chosen from the text as measured
                    // with the casts.
                    if (Recording == null && convert.TargetType == "half" && value.All(IsHalfAlready)
                        // Lanes of literals gather into a float4(...), a float.
                        && !System.Text.RegularExpressions.Regex.IsMatch(compiledValue, @"\bfloat[234]?\b"))
                    {
                        bool groups = _castOperandOf != null
                            && !(isSingleTerm || IsBracketed(compiledValue) || IsConstructor(compiledValue))
                            && (value[0] is AddOperation or SubtractOperation or MultiplyAddOperation
                                || _castOperandOf is MultiplyOperation or DivisionOperation);
                        return groups ? $"({compiledValue})" : compiledValue;
                    }
                    // As wide as the value: `(float2)`, not `(float)`. One value in
                    // every lane is a scalar cast, broadcast where it is read: a
                    // `(float3)t4` inside a lane the constructor repeats is X3014.
                    bool oneValue = components.Skip(1).All(c => SameValue(c, components[0]));
                    string castType = components.Count > 1 && !oneValue
                        ? convert.TargetType + components.Count
                        : convert.TargetType;
                    // utof of an int: HLSL would convert it as signed (itof), so it
                    // goes through uint first.
                    if (convert.SourceUnsigned == true && convert.TargetType is "float" or "double" or "min16float" or "min10float"
                        && value.Any(IsSignedAlready))
                    {
                        string uintType = components.Count > 1 ? $"uint{components.Count}" : "uint";
                        compiledValue = isSingleTerm || IsBracketed(compiledValue)
                            ? $"({uintType}){compiledValue}"
                            : $"({uintType})({compiledValue})";
                        isSingleTerm = true;
                    }
                    // itof of a uint: HLSL would convert it as unsigned (utof).
                    else if (convert.SourceUnsigned == false && convert.TargetType is "float" or "double" or "min16float" or "min10float"
                        && value.Any(IsUnsignedAlready) && !constructed)
                    {
                        compiledValue = SignedOperand(value, compiledValue);
                        isSingleTerm = true;
                    }
                    return isSingleTerm || IsBracketed(compiledValue) || IsConstructor(compiledValue)
                            || IsPostfixChain(compiledValue)
                        ? $"({castType}){compiledValue}"
                        : $"({castType})({compiledValue})";
                }

            case LinearInterpolateOperation _:
                {
                    // `lrp dst, s, y, x` is lerp(x, y, s).
                    var amount = Compile(components.Select(g => g.Inputs[0]));
                    var to = Compile(components.Select(g => g.Inputs[1]));
                    var from = Compile(components.Select(g => g.Inputs[2]));

                    return $"lerp({from}, {to}, {amount})";
                }

            case CompareOperation _:
                {
                    if (TryCompileLaneSelect(components) is string laneSelect)
                    {
                        return laneSelect;
                    }
                    if (TryCompileStep(components) is string step)
                    {
                        return step;
                    }
                    var value2 = Compile(components.Select(g => g.Inputs[1]), components.Count);
                    var value3 = Compile(components.Select(g => g.Inputs[2]), components.Count);
                    // A bool uniform is 0 or 1 in its float register: `-b >= 0` is `!b`,
                    // the select `b ? x : y` with its arms the other way round.
                    if (components.All(g => g.Inputs[0] is NegateOperation { Value: HlslTreeNode flag }
                            && IsBoolConstantRead(flag))
                        && components.Select(g => g.Inputs[0].Inputs[0]).Distinct(ReferenceEqualityComparer.Instance).Count() == 1)
                    {
                        return $"{Compile([components[0].Inputs[0].Inputs[0]])} ? {value3} : {value2}";
                    }
                    // `c.a > 0.5 ? c : 0`, as written, not `0.5 - c.a >= 0 ? 0 : c`:
                    // the value first and the default last.
                    if (components.All(g => ConstantMatcher.IsZero(g.Inputs[1]))
                        && !components.All(g => ConstantMatcher.IsConstant(g.Inputs[2]))
                        && ComparedCondition(components, negated: true) is string less)
                    {
                        return $"{less} ? {value3} : {value2}";
                    }
                    var value1 = HalfDifferenceCondition(components)
                        ?? ComparedCondition(components, negated: false)
                        ?? $"{CompileCondition(components)} >= 0";

                    return $"{value1} ? {value2} : {value3}";
                }
            case GreaterEqualOperation _:
                {
                    // Bracketed as a comparison's are: `(b ? x : y) >= (b ? z : w)`.
                    var value1 = CompileOperand(components.Select(g => g.Inputs[0]));
                    var value2 = CompileOperand(components.Select(g => g.Inputs[1]));
                    // The constant on the right, as CompareConstantTemplate puts a
                    // ComparisonNode's: `t0 <= 1`, not `1 >= t0`. The same test.
                    if (components.All(g => g.Inputs[0] is ConstantNode)
                        && !components.Any(g => g.Inputs[1] is ConstantNode))
                    {
                        return $"{value2} <= {value1}";
                    }
                    return $"{value1} >= {value2}";
                }
            case VectorComponentNode select:
                {
                    // The whole vector: narrowing it would shift what the index names.
                    string vector = Compile([select.Vector], select.Vector.Length);
                    return $"{vector}[{CompileAsInteger([select.Index])}]";
                }
            case DotProductOperation _:
                {
                    if (TryCompileDeterminant(components) is string dotDeterminant)
                    {
                        return dotDeterminant;
                    }
                    // Keep the full width: dot(r0.ww, r1.xx) is a dp2add, dot(r0.w, r1.x)
                    // a multiply.
                    int vectorSize = components[0].Inputs[0] is GroupNode vector
                        ? vector.Inputs.Count
                        : PromoteToAnyVectorSize;
                    if (components.Count == 1 && TryCompileIdentityRowDot(components[0]) is string lane)
                    {
                        return lane;
                    }
                    // A row of a column major matrix spans its registers: as
                    // `dot(m[3], v)` fxc gathers it a lane at a time first, as
                    // `mul(m, v).w` it reads the columns it holds already.
                    if (components.Count == 1 && TryCompileMatrixRowDot(components[0]) is string rowProduct)
                    {
                        return rowProduct;
                    }
                    // dot(a.yzx, b.yzx) is dot(a, b).
                    if (components.Count == 1
                        && components[0].Inputs[0] is GroupNode left
                        && components[0].Inputs[1] is GroupNode right
                        && left.Inputs.Count == right.Inputs.Count
                        && InLaneOrder(left.Inputs, right.Inputs) is int[] order)
                    {
                        return $"dot({Compile([.. order.Select(i => left.Inputs[i])], vectorSize)}, "
                            + $"{Compile([.. order.Select(i => right.Inputs[i])], vectorSize)})";
                    }
                    // One scalar against another in every lane (`dp2 r, c.zz, c.zz`
                    // for `2 * radius * radius`) is their product that many times.
                    if (components.Count == 1
                        && components[0].Inputs[0] is GroupNode { Inputs.Count: > 1 } scaled
                        && components[0].Inputs[1] is GroupNode { Inputs.Count: > 1 } by
                        && scaled.Inputs.Count == by.Inputs.Count
                        && scaled.Inputs.Skip(1).All(lane => SameValue(lane, scaled.Inputs[0]))
                        && by.Inputs.Skip(1).All(lane => SameValue(lane, by.Inputs[0])))
                    {
                        return $"{scaled.Inputs.Count} * {CompileOperand([scaled.Inputs[0]])} * {CompileOperand([by.Inputs[0]])}";
                    }
                    var x = Compile(components.Select(g => g.Inputs[0]), vectorSize);
                    var y = Compile(components.Select(g => g.Inputs[1]), vectorSize);
                    // A scalar repeated across the lanes still counts each: `dp2 r,
                    // a.xx, b.xx` is 2ab, but dot(a, b) of two scalars is ab.
                    if (components.Count == 1 && vectorSize > 1)
                    {
                        x = WidenedScalar(components[0].Inputs[0], x, vectorSize);
                        y = WidenedScalar(components[0].Inputs[1], y, vectorSize);
                    }
                    return $"dot({x}, {y})";
                }
            case LengthOperation _:
                {
                    if (TryCompileDistance(components) is string distance)
                    {
                        return distance;
                    }
                    var value1 = Compile(components.Select(g => g.Inputs[0]));
                    return $"length({value1})";
                }
            case LoadStructuredNode load:
                {
                    // The address is an integer index; a broadcast reads one element,
                    // so a repeated address stays scalar.
                    var addressInputs = components.Select(g => g.Inputs[0]).ToList();
                    var address = CompileAsInteger(
                        addressInputs.Skip(1).All(a => SameValue(a, addressInputs[0]))
                            ? [addressInputs[0]]
                            : addressInputs);
                    var resource = (RegisterInputNode)components[0].Inputs[2];
                    RegisterKey resourceKey = resource.RegisterComponentKey.RegisterKey;
                    if (_registers.IsDwordAddressedThreadGroupSharedMemory(resourceKey) && load.VectorLane >= 0)
                    {
                        // Lanes of a vector element, its index the offset input.
                        string vectors = _registers.GetRegisterName(resourceKey);
                        string vectorType = _registers.ThreadGroupSharedTypes.TryGetValue(
                            resourceKey.Number, out string vectorDeclared) ? vectorDeclared : "float";
                        int width = _registers.VectorLaneThreadGroupSharedMemory[resourceKey.Number] / 4;
                        List<HlslTreeNode> indices = [.. components.Select(g => g.Inputs[1])];
                        string lanes = string.Concat(components.Select(g => "xyzw"[((LoadStructuredNode)g).VectorLane]));
                        if (indices.Skip(1).All(index => SameValue(index, indices[0])))
                        {
                            string vector = $"{vectors}[{address}][{CompileAsInteger([indices[0]])}]";
                            return lanes == "xyzw"[..width] ? vector : $"{vector}.{lanes}";
                        }
                        List<string> elementLanes = [.. components.Select(g =>
                            $"{vectors}[{address}][{CompileAsInteger([g.Inputs[1]])}].{"xyzw"[((LoadStructuredNode)g).VectorLane]}")];
                        return $"{vectorType}{elementLanes.Count}({string.Join(", ", elementLanes)})";
                    }
                    if (_registers.IsDwordAddressedThreadGroupSharedMemory(resourceKey))
                    {
                        string shared = _registers.GetRegisterName(resourceKey);
                        List<string> dwords = [.. components.Select(g => CompileGroupSharedDword(shared, address,
                            ((LoadStructuredNode)g).ByteOffset, ((LoadStructuredNode)g).ElementByteOffset,
                            ((IHasComponentIndex)g.Inputs[2]).ComponentIndex))];
                        string sharedType = _registers.ThreadGroupSharedTypes.TryGetValue(
                            resourceKey.Number, out string declared) ? declared : "float";
                        return dwords.Count == 1 ? dwords[0]
                            : $"{sharedType}{dwords.Count}({string.Join(", ", dwords)})";
                    }
                    if (load.IsGroupShared)
                    {
                        // Raw groupshared memory is declared as an array (or a scalar).
                        string sharedName = _registers.GetRegisterName(resourceKey);
                        // Lanes of one read at literal dwords each name their own:
                        // `g1.xy` of a vector, `uint2(g1[0], g1[1])` of an array.
                        if (addressInputs.Count > 1 && addressInputs.Any(a => !SameValue(a, addressInputs[0])))
                        {
                            List<string> references = [.. addressInputs.Select(a =>
                                _registers.GroupSharedElementReference(resourceKey, sharedName, CompileAsInteger([a])))];
                            if (SwizzleOfOneName(references) is (string vectorName, string lanes))
                            {
                                return lanes == "xyzw" ? vectorName : $"{vectorName}.{lanes}";
                            }
                            string laneType = IsFloatValued(components[0]) ? "float" : _assigningToUnsigned ? "uint" : "int";
                            return $"{laneType}{references.Count}({string.Join(", ", references)})";
                        }
                        return _registers.GroupSharedElementReference(resourceKey, sharedName, address);
                    }
                    if (load.IsRaw)
                    {
                        // LoadN up to the highest component, then a swizzle.
                        int width = components.Max(g => ((IHasComponentIndex)g.Inputs[2]).ComponentIndex) + 1;
                        string rawSwizzle = GetAstSourceSwizzleName(
                            components.Select(g => (IHasComponentIndex)g.Inputs[2]), width);
                        string method = width == 1 ? "Load" : $"Load{width}";
                        return $"{ResourceName(_registers.GetRegisterName(resourceKey), resource)}.{method}({address}{CompileStatusArgument(load.Status)}){rawSwizzle}";
                    }
                    // The swizzle goes after the subscript; components come from the
                    // resource operand. The byte offset picks a matrix row or a member.
                    string element = load.Status != null
                        ? $"{ResourceName(_registers.GetRegisterName(resourceKey), resource)}.Load({address}{CompileStatusArgument(load.Status)})"
                        : $"{ResourceName(_registers.GetRegisterName(resourceKey), resource)}[{address}]";
                    // Lanes of one member that fxc read with loads of their own
                    // (`tint.x` with the matrix's last column, `tint.yz` after it):
                    // each lane's dword counted from the first load's offset.
                    if (components.Select(g => ((LoadStructuredNode)g).ElementByteOffset).Distinct().Count() > 1)
                    {
                        int start = components.Min(g => ((LoadStructuredNode)g).ElementByteOffset);
                        List<int> dwords = [.. components.Select(g => (((LoadStructuredNode)g).ElementByteOffset - start) / 4
                            + ((IHasComponentIndex)g.Inputs[2]).ComponentIndex)];
                        if (_registers.NameStructuredMembers(resourceKey, element, start, dwords) is string spanning)
                        {
                            return spanning;
                        }
                        string laneType = IsFloatValued(components[0]) ? "float" : load.IsUnsignedElement == true ? "uint" : "int";
                        return $"{laneType}{components.Count}({string.Join(", ", components.Select(g => Compile([g])))})";
                    }
                    if (CompileMatrixElements(resourceKey, element, components) is string matrixElements)
                    {
                        return matrixElements;
                    }
                    if (CompileDynamicMember(resourceKey, element, load.ByteOffset, load.MemberByteOffset,
                        [.. components.Select(g => ((IHasComponentIndex)g.Inputs[2]).ComponentIndex)])
                        is string dynamicMember)
                    {
                        return dynamicMember;
                    }
                    string members = _registers.NameStructuredMembers(resourceKey, element,
                        load.ElementByteOffset,
                        [.. components.Select(g => ((IHasComponentIndex)g.Inputs[2]).ComponentIndex)]);
                    if (members != null)
                    {
                        return members;
                    }
                    // Wide groupshared memory is a struct of synthesized members named
                    // by start offset (no reflection data).
                    if (_registers.ThreadGroupSharedMember(resourceKey, load.ElementByteOffset)
                        is var (memberName, memberComponents, memberBase))
                    {
                        // A load can start in one member and end in the next (.w of
                        // m0 and the float m4): then each component names its own.
                        var lanes = components.Select(g => _registers.ThreadGroupSharedMember(resourceKey,
                            load.ElementByteOffset + ((IHasComponentIndex)g.Inputs[2]).ComponentIndex * 4)).ToList();
                        if (lanes.Any(lane => lane?.Name != memberName))
                        {
                            List<string> parts = [.. lanes.Select(lane => lane.Value.Components == 1
                                ? $"{element}.{lane.Value.Name}"
                                : $"{element}.{lane.Value.Name}.{"xyzw"[lane.Value.ComponentBase]}")];
                            return parts.Count == 1 ? parts[0]
                                : $"{(IsFloatValued(components[0]) ? "float" : load.IsUnsignedElement == true ? "uint" : "int")}{parts.Count}({string.Join(", ", parts)})";
                        }
                        return $"{element}.{memberName}" + GetAstSourceSwizzleName(
                            components.Select(g => (IHasComponentIndex)g.Inputs[2]),
                            memberComponents,
                            componentBase: -memberBase);
                    }
                    // A double takes two components; the swizzle names values.
                    int loadPerElement = _registers.GetStructuredComponentsPerElement(resourceKey);
                    // A matrix element: the rows the lanes reach, swizzled within one
                    // (a load may span two: 16 bytes of a float3x3).
                    if (loadPerElement == 1)
                    {
                        List<int> lanes = [.. components.Select(g => ((IHasComponentIndex)g.Inputs[2]).ComponentIndex)];
                        string rows = _registers.ApplyStructuredElementRow(resourceKey, element,
                            load.ElementByteOffset, lanes);
                        if (!ReferenceEquals(rows, element))
                        {
                            return rows;
                        }
                    }
                    string row = _registers.ApplyStructuredElementRow(resourceKey, element,
                        load.ElementByteOffset);
                    // For a scalar or vector element the offset selects a component
                    // (.w of a uint4 is offset 12), so it is the swizzle's base.
                    int componentBase = ReferenceEquals(row, element)
                        ? -load.ElementByteOffset / 4
                        : 0;
                    return row + GetAstSourceSwizzleName(
                        components.Select(g => (IHasComponentIndex)g.Inputs[2]),
                        _registers.GetRegisterMaskedLength(resourceKey) / loadPerElement,
                        componentBase: componentBase,
                        componentsPerElement: loadPerElement);
                }
            case LogicalAndOperation _:
            case LogicalOrOperation _:
                {
                    if (components.All(c => ReferenceEquals(c, operation)) && TryCompileAnyAll(operation, out string anyAll))
                    {
                        return anyAll;
                    }
                    string op = operation is LogicalAndOperation ? "&&" : "||";
                    // An or under an and keeps its brackets: && binds tighter.
                    string Operand(int index)
                    {
                        string text = Compile(components.Select(g => g.Inputs[index]));
                        return operation is LogicalAndOperation
                            && components[0].Inputs[index] is LogicalOrOperation
                            && !text.StartsWith("any(")
                            ? $"({text})"
                            : text;
                    }
                    string first = Operand(0);
                    string second = Operand(1);
                    // In an order of their own, as fxc's schedule picks either; a chain
                    // of the same operator stays on the left, `a && b && c`.
                    var operand1 = components.Select(g => g.Inputs[0]);
                    var operand2 = components.Select(g => g.Inputs[1]);
                    bool chain1 = operand1.First().GetType() == operation.GetType();
                    bool chain2 = operand2.First().GetType() == operation.GetType();
                    if (CanReorder(operand1, operand2, products: true)
                        && (chain2 && !chain1
                            || chain1 == chain2 && SortsAfter(operand1.First(), first, operand2.First(), second)))
                    {
                        (first, second) = (second, first);
                    }
                    return $"{first} {op} {second}";
                }

            case ClampOperation clamp:
                {
                    var operands = Enumerable.Range(0, 3)
                        .Select(i => components.Select(g => g.Inputs[i]).ToList())
                        .ToList();
                    var compiled = operands.Select(o => Compile(o)).ToList();
                    // Like min and max, clamp takes its overload from the operands.
                    if (ValueTypes.ComputesInIntegers(clamp) == true)
                    {
                        if (clamp.IsUnsigned && !operands.Any(o => IsUnsignedAlready(o[0])))
                        {
                            string size = components.Count > 1 ? components.Count.ToString() : "";
                            compiled[0] = $"(uint{size}){CompileOperand(operands[0])}";
                        }
                        else if (!clamp.IsUnsigned)
                        {
                            for (int i = 0; i < 3; i++)
                            {
                                compiled[i] = SignedOperand(operands[i], compiled[i]);
                            }
                        }
                    }
                    // min and max take either operand first, so which max is clamped
                    // and which operand is the value is fxc's choice: the pair whose
                    // max writes first is clamped, value and low in their own order.
                    if (ValueTypes.ComputesInIntegers(clamp) != true)
                    {
                        if (components.Count == 1 && operands[2][0] is MaximumOperation high
                            && CanReorder(operands[0], operands[1], products: true)
                            && CanReorder(high.Inputs, [], products: true))
                        {
                            string clampedMax = CanonicalMax(operands[0][0], compiled[0], operands[1][0], compiled[1]);
                            if (CompareNatural(compiled[2], clampedMax) < 0)
                            {
                                operands = [[high.Inputs[0]], [high.Inputs[1]], operands[2]];
                                compiled = [Compile([high.Inputs[0]]), Compile([high.Inputs[1]]), clampedMax];
                            }
                        }
                        if (CanReorder(operands[0], operands[1], products: true)
                            && SortsAfter(operands[0][0], compiled[0], operands[1][0], compiled[1]))
                        {
                            (compiled[0], compiled[1]) = (compiled[1], compiled[0]);
                        }
                    }
                    return $"clamp({compiled[0]}, {compiled[1]}, {compiled[2]})";
                }

            case FusedMultiplyAddOperation _:
                return FusedMultiplyAdd(
                    Compile(components.Select(g => g.Inputs[0])),
                    Compile(components.Select(g => g.Inputs[1])),
                    Compile(components.Select(g => g.Inputs[2])));

            case SmoothStepOperation _:
                return string.Format("smoothstep({0}, {1}, {2})",
                    Compile(components.Select(g => g.Inputs[0])),
                    Compile(components.Select(g => g.Inputs[1])),
                    Compile(components.Select(g => g.Inputs[2])));

            case StepOperation _:
                return string.Format("step({0}, {1})",
                    Compile(components.Select(g => g.Inputs[0])),
                    Compile(components.Select(g => g.Inputs[1])));

            case EvaluateAttributeOperation evaluate:
                {
                    // The sample index or offset is one integer for all components.
                    string attribute = Compile(components.Select(g => g.Inputs[0]));
                    // The whole attribute, then its lanes: fxc gives one call per lane of
                    // an input the same destination, the last overwriting the others.
                    // Leading lanes (.xy) are a truncation fxc compiles as one call; one
                    // lane alone (.x) is split too, as its sibling lanes are.
                    string lanes = "";
                    if (System.Text.RegularExpressions.Regex.Match(attribute, @"^([\w.]+)(\.[xyzw]{1,4})$")
                        is { Success: true } swizzled
                        && !(swizzled.Groups[2].Value.Length > 2
                            && "xyzw".StartsWith(swizzled.Groups[2].Value[1..], StringComparison.Ordinal)))
                    {
                        (attribute, lanes) = (swizzled.Groups[1].Value, swizzled.Groups[2].Value);
                    }
                    if (evaluate.Place == EvaluateAttributeAt.Centroid)
                    {
                        return $"{evaluate.HlslName}({attribute}){lanes}";
                    }
                    string at = CompileAsInteger(
                        evaluate.Inputs.Skip(1).ToList());
                    return $"{evaluate.HlslName}({attribute}, {at}){lanes}";
                }

            case FloatingModuloOperation _:
                return string.Format("fmod({0}, {1})",
                    Compile(components.Select(g => g.Inputs[0])),
                    Compile(components.Select(g => g.Inputs[1])));

            case MoveConditionalOperation _:
                {
                    if (TryCompileFaceForward(components) is string faceForward)
                    {
                        return faceForward;
                    }
                    var value1 = CompileCondition(components);

                    // A movc moves bits, but HLSL's mixed select converts. So a branch
                    // of the other kind is reinterpreted to the kind the select is
                    // read as - compiled in its own kind, so a constructor of
                    // integers under asfloat is an int vector, not a float one that
                    // converted them. Constants don't say their kind.
                    bool BranchIs(int input, bool floats) => components.All(c =>
                        c.Inputs[input] is not ConstantNode
                        && (floats ? IsFloatValued(c.Inputs[input]) : IsIntegerValued(c.Inputs[input])));
                    string CompileBranch(int branch)
                    {
                        int other = 3 - branch;
                        IEnumerable<HlslTreeNode> nodes = components.Select(g => g.Inputs[branch]);
                        bool intoInteger = _assigningToInteger;
                        // A condition moved as a value is its mask, bits where a float
                        // is wanted; asint and asfloat take no bool.
                        if (!_assigningToBool && components.All(c => IsBoolean(c.Inputs[branch])))
                        {
                            string mask = CompileMaskValue([.. nodes]);
                            return intoInteger ? mask : $"asfloat{mask}";
                        }
                        // Beside a mask, a float constant into an integer is its bits.
                        if (intoInteger && !_assigningToBool
                            && components.All(c => c.Inputs[branch] is ConstantNode { IntegerValue: null }
                                && IsBoolean(c.Inputs[other])))
                        {
                            return CompileIntegers([.. components.Select(c =>
                                BitConverter.SingleToInt32Bits(((ConstantNode)c.Inputs[branch]).Value))]);
                        }
                        if (intoInteger && components.Count > 1
                            && components.Any(c => c.Inputs[branch] is not ConstantNode && IsFloatValued(c.Inputs[branch]))
                            && components.Any(c => c.Inputs[branch] is not ConstantNode && IsIntegerValued(c.Inputs[branch])))
                        {
                            // Mixed, so each float component is reinterpreted by itself.
                            string reinterpret = _assigningToUnsigned ? "asuint" : "asint";
                            List<string> parts = [.. nodes.Select(n => n is not ConstantNode && IsFloatValued(n)
                                ? $"{reinterpret}({AtFullPrecision([n], CompileAsFloat([n]))})"
                                : IsBoolean(n) ? CompileMaskValue([n])
                                : CompileAsInteger([n]))];
                            return $"{(_assigningToUnsigned ? "uint" : "int")}{parts.Count}({string.Join(", ", parts)})";
                        }
                        // Into a float, likewise: a lane of integer bits (an int cbuffer
                        // member moved as is) is reinterpreted by itself, not converted.
                        if (!intoInteger && components.Count > 1
                            && components.Any(c => c.Inputs[branch] is not ConstantNode && IsFloatValued(c.Inputs[branch]))
                            && components.Any(c => c.Inputs[branch] is not ConstantNode && IsIntegerValued(c.Inputs[branch])))
                        {
                            List<string> parts = [.. nodes.Select(n => IsBoolean(n) ? $"asfloat{CompileMaskValue([n])}"
                                : n is not ConstantNode && IsIntegerValued(n)
                                ? $"asfloat({CompileAsInteger([n])})"
                                : CompileAsFloat([n]))];
                            return $"float{parts.Count}({string.Join(", ", parts)})";
                        }
                        // Into an integer, a float branch is bits even beside constants.
                        bool otherIsConstant = components.All(c => c.Inputs[other] is ConstantNode);
                        // Into a float, an integer branch is bits beside a float constant.
                        bool otherIsFloatConstant = components.All(c => c.Inputs[other] is ConstantNode { IntegerValue: null });
                        if (!(intoInteger ? BranchIs(branch, true) && (BranchIs(other, false) || otherIsConstant)
                            : BranchIs(branch, false) && (BranchIs(other, true) || otherIsFloatConstant)))
                        {
                            return Compile(nodes, components.Count);
                        }
                        string call = intoInteger ? (_assigningToUnsigned ? "asuint" : "asint") : "asfloat";
                        bool wasAssigningToInteger = _assigningToInteger;
                        bool wasReadingAsFloat = _readingAsFloat;
                        _assigningToInteger = !intoInteger;
                        _readingAsFloat = intoInteger;
                        try
                        {
                            string compiled = Compile(nodes, components.Count);
                            return $"{call}({(intoInteger ? AtFullPrecision(nodes, compiled, components.Count) : compiled)})";
                        }
                        finally
                        {
                            _assigningToInteger = wasAssigningToInteger;
                            _readingAsFloat = wasReadingAsFloat;
                        }
                    }
                    var value2 = CompileBranch(1);
                    var value3 = CompileBranch(2);

                    // `cond ? 1 : 0` is int to HLSL; a float constant branch gets a
                    // decimal point (the other is promoted by it). A zero beside integers
                    // is one of them: the same bits.
                    bool zeroBesideIntegers(int branch) => AreIntegerConstants(components, 3 - branch)
                        && components.All(c => c.Inputs[branch] is ConstantNode { Value: 0 });
                    if (AreConstants(components, 1) && AreConstants(components, 2)
                        && (AreFloatConstants(components, 1) || AreFloatConstants(components, 2)))
                    {
                        // One decimal point types both: `c ? 1.0 : 0`, as a bool's
                        // and with 1.0 is written.
                        bool isZero(int branch) => components.All(c => c.Inputs[branch] is ConstantNode { Value: 0 });
                        if (AreFloatConstants(components, 1) && !zeroBesideIntegers(1)
                            && !(isZero(1) && AreFloatConstants(components, 2) && !isZero(2)))
                        {
                            value2 = WithDecimalPoint(value2);
                        }
                        if (AreFloatConstants(components, 2) && !zeroBesideIntegers(2)
                            && !(isZero(2) && AreFloatConstants(components, 1) && !isZero(1)))
                        {
                            value3 = WithDecimalPoint(value3);
                        }
                    }

                    // Conditions that don't form one vector make separate selects, not
                    // `float2(a, b) ? 1.0 : 0`.
                    if (components.Count > 1 && IsConstructor(value1))
                    {
                        // A bool converts to 1.0 or 0: `float4(a, b, c, d)` is one and
                        // of the masks with 1.0 to fxc, four selects four ands.
                        if (components.All(c => c.Inputs[1] is ConstantNode { IntegerValue: null, Value: 1 }
                                && c.Inputs[2] is ConstantNode { Value: 0 }
                                && IsBoolean(c.Inputs[0])))
                        {
                            return $"float{components.Count}({string.Join(", ", components.Select(c => Compile([c.Inputs[0]])))})";
                        }
                        // Likewise into an integer: a bool converts to 1 or 0, one and.
                        if (_assigningToInteger
                            && components.All(c => c.Inputs[1] is ConstantNode { IntegerValue: 1 }
                                && c.Inputs[2] is ConstantNode { Value: 0 }
                                && IsBoolean(c.Inputs[0])))
                        {
                            return $"{(_assigningToUnsigned ? "uint" : "int")}{components.Count}({string.Join(", ", components.Select(c => Compile([c.Inputs[0]])))})";
                        }
                        string selects = string.Join(", ", components.Select(c =>
                            $"{Compile([c.Inputs[0]])} ? {Branch(c.Inputs[1])} : {Branch(c.Inputs[2])}"));
                        // Compiled as integers (under asfloat), the lanes are bits: a float
                        // constructor would convert 1065353216 to a number.
                        string selectType = !_assigningToInteger ? "float" : _assigningToUnsigned ? "uint" : "int";
                        return $"{selectType}{components.Count}({selects})";

                        string Branch(HlslTreeNode branch)
                        {
                            string text = Compile([branch]);
                            return branch is ConstantNode { IntegerValue: null } ? WithDecimalPoint(text) : text;
                        }
                    }
                    // A select on none of the lanes being set is one on all being so
                    // with the branches swapped: `all(a) ? x : 0`, not `!all(a) ? 0 : x`.
                    if (components[0].Inputs[0] is ComparisonNode { Comparison: IfComparison.EQ }
                        && (value1.StartsWith("!any(") || value1.StartsWith("!all(")))
                    {
                        return $"{value1[1..]} ? {value3} : {value2}";
                    }
                    return $"{value1} ? {value2} : {value3}";
                }
            default:
                throw new NotImplementedException(operation.GetType().Name);
        }
    }

    // A value HLSL types bool: a comparison, a logical combination of them (any
    // and all come as ors and ands) or a bool variable.
    private static bool IsBoolean(HlslTreeNode node)
    {
        return node is ComparisonNode or GreaterEqualOperation or LogicalAndOperation or LogicalOrOperation
            or TempVariableNode { IsBool: true }
            or TempAssignmentNode { TempVariable.IsBool: true };
    }

    /// <summary>
    /// Conditions an SM4 comparison wrote into an integer as its mask (all ones for
    /// true), or null when not every value is a condition: a bool converts to 1.
    /// </summary>
    public string CompileConditionsAsMask(IList<HlslTreeNode> values)
    {
        return values.All(IsBoolean) ? CompileMaskValue([.. values]) : null;
    }

    // A condition as the integer an SM4 comparison makes, bracketed:
    // `(a < b ? -1 : 0)`, all ones for true.
    private string CompileMaskValue(List<HlslTreeNode> conditions)
    {
        bool wasAssigningToBool = _assigningToBool;
        _assigningToBool = true;
        try
        {
            return $"({Compile(conditions)} ? -1 : 0)";
        }
        finally
        {
            _assigningToBool = wasAssigningToBool;
        }
    }

    private static bool AreConstants(List<HlslTreeNode> components, int inputIndex)
    {
        return components.All(c => c.Inputs[inputIndex] is ConstantNode);
    }

    private static bool AreIntegerConstants(List<HlslTreeNode> components, int inputIndex)
    {
        return components.All(c => c.Inputs[inputIndex] is ConstantNode { IntegerValue: not null });
    }

    private static bool AreFloatConstants(List<HlslTreeNode> components, int inputIndex)
    {
        return components.All(c => c.Inputs[inputIndex] is ConstantNode { IntegerValue: null });
    }

    // Adds ".0" to a literal of only digits and minus signs.
    private static string WithDecimalPoint(string value)
    {
        return value.Any(c => !char.IsAsciiDigit(c) && c != (char)45) ? value : value + ".0";
    }

    // A register index into an array of matrices is element * rows; undo a visible
    // multiply rather than emitting a division.
    public string CompileRegisterIndexAsElement(RelativeAddressNode address, int rows)
    {
        return address.IndexCountsElements
            ? CompileAsInteger([address.Index])
            : CompileRegisterIndexAsElement(address.Index, rows);
    }

    public string CompileRegisterIndexAsElement(HlslTreeNode index, int rows)
    {
        if (CompileColorIndex(index, rows) is string colorIndex)
        {
            return colorIndex;
        }
        // DXBC shifts where D3D9 multiplies.
        if (index is ShiftLeftOperation shift
            && shift.Inputs[1] is ConstantNode shiftAmount
            && rows == 1 << (int)shiftAmount.Value)
        {
            return CompileAsInteger([shift.Inputs[0]]);
        }
        if (index is MultiplyOperation multiply)
        {
            for (int i = 0; i < 2; i++)
            {
                if (multiply.Inputs[i] is ConstantNode constant && constant.Value == rows)
                {
                    return CompileAsInteger([multiply.Inputs[1 - i]]);
                }
            }
        }
        // fxc masks and scales in one bfi: `m[(i + 1) & 7]` is
        // `bfi r0.x, l(3), l(2), i + 1, l(0)`. Dropping the shift recovers the mask.
        if (index is BitFieldInsertOperation insert
            && insert.Inputs[0] is ConstantNode { IntegerValue: int width }
            && insert.Inputs[1] is ConstantNode { IntegerValue: int offset }
            && ConstantMatcher.IsZero(insert.Inputs[3])
            && width < 32 && rows == 1 << offset)
        {
            // Both brackets are needed: & binds more loosely than + and more
            // tightly than | and ^.
            string masked = CompileAsInteger([insert.Inputs[2]]);
            if (insert.Inputs[2] is not (RegisterInputNode or ConstantNode
                or TempVariableNode or TempAssignmentNode))
            {
                masked = $"({masked})";
            }
            return $"({masked} & {(1 << width) - 1})";
        }
        // The same mask as its own and: `m[i & 7]` is `(i << 2) & 28`.
        if (index is BitwiseAndOperation and
            && rows > 1 && (rows & (rows - 1)) == 0)
        {
            int shiftBits = System.Numerics.BitOperations.Log2((uint)rows);
            for (int i = 0; i < 2; i++)
            {
                if (and.Inputs[i] is ConstantNode { IntegerValue: int mask }
                    && (mask & (rows - 1)) == 0
                    && and.Inputs[1 - i] is ShiftLeftOperation scaled
                    && scaled.Inputs[1] is ConstantNode { Value: var amount } && amount == shiftBits)
                {
                    string masked = CompileAsInteger([scaled.Inputs[0]]);
                    if (scaled.Inputs[0] is not (RegisterInputNode or ConstantNode
                        or TempVariableNode or TempAssignmentNode))
                    {
                        masked = $"({masked})";
                    }
                    return $"({masked} & {mask >> shiftBits})";
                }
            }
        }
        // Bracketed unless a name: `/` binds more tightly than `&`, `+` or `-`, so
        // `(y * 4) & 28 / 4` read `& 7` of the register index, the wrong element.
        string registerIndex = CompileAsInteger([index]);
        return registerIndex.Contains(' ') ? $"({registerIndex}) / {rows}" : $"{registerIndex} / {rows}";
    }

    /// <summary>
    /// `D3DCOLORtoUBYTE4(indices).x` for the address `indices.z * 255.001953 * rows`.
    /// fxc takes the intrinsic for an integer and moves it to a0 as it is; the
    /// product written out is a float, which it truncates first.
    /// </summary>
    private string CompileColorIndex(HlslTreeNode index, int rows)
    {
        if (index is not MultiplyOperation multiply)
        {
            return null;
        }
        for (int i = 0; i < 2; i++)
        {
            // A whole multiple of the rows is the source's own factor: `bones[i.z * 3]`
            // of a float4 array a bone's three rows apart.
            int factor = Enumerable.Range(1, 4).FirstOrDefault(times => IsColorScale(multiply.Inputs[i], rows * times));
            if (factor != 0
                && multiply.Inputs[1 - i] is RegisterInputNode
                && System.Text.RegularExpressions.Regex.Match(
                    Compile(multiply.Inputs[1 - i]), @"^(.+)\.([xyzw])$") is { Success: true } lane)
            {
                // The intrinsic reads a D3DCOLOR's bgra: x and z trade places.
                char component = lane.Groups[2].Value[0] switch { 'x' => 'z', 'z' => 'x', char c => c };
                string scaled = factor == 1 ? "" : $" * {factor}";
                return ColorIndexVariables.TryGetValue(lane.Groups[1].Value, out string variable)
                    ? $"{variable}.{component}{scaled}"
                    : $"D3DCOLORtoUBYTE4({lane.Groups[1].Value}).{component}{scaled}";
            }
            // A rerolled loop's `blendindices[i]`: the lanes z, y, x, w in turn.
            if (IsColorScale(multiply.Inputs[i], rows)
                && multiply.Inputs[1 - i] is VectorComponentNode { Vector: GroupNode lanes } select
                && lanes.Inputs.All(input => input is RegisterInputNode)
                && System.Text.RegularExpressions.Regex.Match(
                    Compile(lanes.Inputs[0]), @"^(.+)\.z$") is { Success: true } input)
            {
                string counter = CompileAsInteger([select.Index]);
                return ColorIndexVariables.TryGetValue(input.Groups[1].Value, out string variable)
                    ? $"{variable}[{counter}]"
                    : $"D3DCOLORtoUBYTE4({input.Groups[1].Value})[{counter}]";
            }
        }
        return null;
    }

    /// <summary>
    /// Inputs the writer declared as `int4 v = D3DCOLORtoUBYTE4(input);`, by the
    /// input's text: their color indices read lanes of the variable.
    /// </summary>
    public Dictionary<string, string> ColorIndexVariables { get; } = [];

    /// <summary>
    /// The input a color index scales, or null: `i.blendindices` of
    /// `i.blendindices.z * 765.005859`.
    /// </summary>
    public HlslTreeNode ColorIndexInput(HlslTreeNode index)
    {
        if (index is not MultiplyOperation multiply)
        {
            return null;
        }
        for (int i = 0; i < 2; i++)
        {
            if (multiply.Inputs[1 - i] is RegisterInputNode input
                && Enumerable.Range(1, 4).Any(rows => IsColorScale(multiply.Inputs[i], rows)))
            {
                return input;
            }
        }
        return null;
    }

    private static bool IsColorScale(HlslTreeNode node, int rows)
    {
        return node is ConstantNode { Value: float scale }
            && Math.Abs(scale - 255.001953f * rows) < 1e-3f * rows;
    }

    /// <summary>
    /// An input lane scaled to a register index by D3DCOLORtoUBYTE4, left unnamed:
    /// a variable would hide it from the subscript that writes it so.
    /// </summary>
    public static bool IsColorIndex(HlslTreeNode node)
    {
        return node is MultiplyOperation multiply
            && node.Outputs.Count > 0
            && node.Outputs.All(reader => reader is RelativeAddressNode or MatrixBlendNode)
            && Enumerable.Range(0, 2).Any(i => multiply.Inputs[1 - i] is RegisterInputNode
                && Enumerable.Range(1, 4).Any(rows => IsColorScale(multiply.Inputs[i], rows)));
    }

    /// <summary>
    /// A Load address that is a texel plus a constant, written as
    /// `int3(t2, 0) + int3(1, 0, 0)` rather than `int3(t2 + int2(1, 0), 0)`, which
    /// fxc compiles to one more instruction. Only with a constant mip level. Lanes
    /// that are inputs fxc reads in place, which no other load reads as this
    /// address unmoved, go lane by lane, `int3(id.x, id.y + 62, 0)`: fxc then
    /// reuses lanes it moved for another load, where the vector add moves them all.
    /// </summary>
    private string CompileOffsetAddress(List<HlslTreeNode> address)
    {
        if (address.Count < 2 || address[^1] is not ConstantNode mip
            || (mip.IntegerValue is null && mip.Value != MathF.Floor(mip.Value)))
        {
            return null;
        }
        var bases = new List<HlslTreeNode>();
        var offsets = new List<HlslTreeNode>();
        bool offset = false;
        foreach (HlslTreeNode lane in address.Take(address.Count - 1))
        {
            if (lane is AddOperation add
                && add.Inputs.Count(input => input is ConstantNode { IntegerValue: not null }) == 1
                && add.Inputs.Single(input => input is not ConstantNode { IntegerValue: not null }) is HlslTreeNode laneBase
                && laneBase is not ConstantNode)
            {
                bases.Add(laneBase);
                offsets.Add(add.Inputs.Single(input => input is ConstantNode { IntegerValue: not null }));
                offset = true;
            }
            // A lane that is a sum already: fxc adds it on its own, so the vector add
            // would be one more instruction.
            else if (lane is ConstantNode or AddOperation)
            {
                return null;
            }
            else
            {
                bases.Add(lane);
                offsets.Add(new ConstantNode(0));
            }
        }
        if (!offset)
        {
            return null;
        }
        bases.Add(mip);
        offsets.Add(new ConstantNode(0));
        bool baseLoaded = bases[0].Outputs.OfType<ResourceLoadNode>().Any(load =>
            load.Address.Count() == bases.Count
            && load.Address.Zip(bases).All(pair => NodeGrouper.AreNodesEquivalent(pair.First, pair.Second)));
        if (!baseLoaded && bases.SkipLast(1).All(lane => lane is RegisterInputNode))
        {
            return $"int{address.Count}({string.Join(", ", address.Select(lane => Compile([lane], 1)))})";
        }
        return $"{Compile(bases, bases.Count)} + {Compile(offsets, offsets.Count)}";
    }

    // Texel offsets change which texels are read, so they belong in the call.
    private static string CompileSampleOffsets(int[] sampleOffsets, ResourceDefinition texture)
    {
        if (sampleOffsets == null)
        {
            return "";
        }

        int dimension = texture.GetOffsetSize();
        string offsets = string.Join(", ", sampleOffsets.Take(dimension)
            .Select(o => o.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        return dimension > 1
            ? $", int{dimension}({offsets})"
            : $", {offsets}";
    }

    // A rerolled tap's offsets, its loop's counters: `int2(j, i)`.
    private string CompileOffsetCounters(HlslTreeNode[] counters, ResourceDefinition texture)
    {
        int dimension = texture.GetOffsetSize();
        string offsets = string.Join(", ", counters.Take(dimension).Select(counter => Compile([counter], 1)));
        return dimension > 1
            ? $", int{dimension}({offsets})"
            : $", {offsets}";
    }

    // The clamp and status come after the offset, so a call passing them writes a
    // zero offset where the instruction has none. Cubes and buffers take no offset.
    private static string ZeroOffsetBeforeStatus(ResourceDefinition texture)
    {
        return texture.Dimension is ResourceDimension.TextureCube or ResourceDimension.TextureCubeArray
            or ResourceDimension.Buffer
            ? ""
            : CompileSampleOffsets(new int[3], texture);
    }

    private bool _declaringTiledStatus;

    /// <summary>
    /// A tiled structured load spanning float and integer members, into the integer
    /// variable that holds them: lane by lane, the floats as their bits. A member
    /// run's own constructor would take one type for all.
    /// </summary>
    private string CompileMixedTiledAccess(List<HlslTreeNode> components)
    {
        List<TempAssignmentNode> lanes = [.. components.Cast<TempAssignmentNode>()
            .OrderBy(assignment => assignment.TempVariable.ComponentIndex)];
        if (lanes.Count < 2 || lanes[0].IsReassignment
            || !lanes.All(lane => lane.TempVariable.IsInteger && lane.TempVariable.IsBits)
            || !lanes.Any(lane => IsFloatValued(lane.Value)))
        {
            return null;
        }
        Compile([.. lanes.Select(lane => (HlslTreeNode)lane.TempVariable)]);
        string name = $"{_registers.TemporaryPrefix}{lanes[0].TempVariable.DeclarationIndex}";
        IEnumerable<string> parts = lanes.Select(lane =>
        {
            string value = Compile([lane.Value]);
            return IsFloatValued(lane.Value) ? $"asint({value})" : value;
        });
        return $"int{lanes.Count} {name} = int{lanes.Count}({string.Join(", ", parts)});";
    }

    // `, status`: a tiled-resource access's out argument, named by then.
    private string CompileStatusArgument(TiledStatusNode status)
    {
        if (status == null)
        {
            return "";
        }
        if (status.NamedAs == null)
        {
            throw new NotImplementedException(
                "A tiled-resource access was compiled before its status was named.");
        }
        return $", {CompileTiledStatusName(status)}";
    }

    // Numbered where its call declares it, so in writing order; a measurement
    // compiled before that reads a stand-in, its own, as two statuses' checks
    // are different values.
    private string CompileTiledStatusName(TiledStatusNode status)
    {
        return status.NamedAs.DeclarationIndex == null && !_declaringTiledStatus
            ? $"status{status.Number}"
            : Compile([status.NamedAs]);
    }

    // An array subscript is an integer.
    public string CompileIndexableTempIndex(HlslTreeNode index)
    {
        // `r0.z + 1`: the parser's add of a relative index and its immediate. The
        // index is no input of the load, so the add was never typed, and compiled
        // as float arithmetic it read the int variable through asfloat - its bits
        // as a tiny float, so element 0. Both sides are subscripts.
        if (index is AddOperation { Inputs: [var register, ConstantNode { IntegerValue: int offset }] })
        {
            // Bracketed unless a name: `(offset & 5) + 2`, not `offset & 5 + 2`.
            string subscript = CompileIndexableTempIndex(register);
            return $"{(subscript.Contains(' ') ? $"({subscript})" : subscript)} + {offset}";
        }
        bool wasAssigningToInteger = _assigningToInteger;
        bool wasReadingAsFloat = _readingAsFloat;
        _assigningToInteger = true;
        _readingAsFloat = false;
        try
        {
            return Compile(index);
        }
        finally
        {
            _assigningToInteger = wasAssigningToInteger;
            _readingAsFloat = wasReadingAsFloat;
        }
    }

    /// <summary>
    /// The assigned value, without a half cast where the variable is declared half.
    /// </summary>
    /// <summary>
    /// `t0 += x` for `t0 = t0 + x`, and `-=` for a subtraction from it: an
    /// accumulator reads as one. Each lane adds to its own old value; the operator
    /// and what it adds are returned. Not where the value is reinterpreted (an
    /// integer sum into a float variable), which the plain assignment casts.
    /// </summary>
    private (string Operator, List<HlslTreeNode> Operands)? CompoundAssignment(List<TempAssignmentNode> lanes)
    {
        TempVariableNode variable = lanes[0].TempVariable;
        if (variable.IsBool)
        {
            return null;
        }
        string op = null;
        var operands = new List<HlslTreeNode>();
        foreach (TempAssignmentNode lane in lanes)
        {
            HlslTreeNode value = AssignedValue(lane);
            bool IsOwn(HlslTreeNode node) => node is TempVariableNode read
                && read.DeclarationIndex == lane.TempVariable.DeclarationIndex
                && read.ComponentIndex == lane.TempVariable.ComponentIndex;
            (string laneOp, HlslTreeNode operand) = value switch
            {
                AddOperation add when IsOwn(add.Inputs[0]) && !IsOwn(add.Inputs[1]) => ("+", add.Inputs[1]),
                AddOperation add when IsOwn(add.Inputs[1]) && !IsOwn(add.Inputs[0]) => ("+", add.Inputs[0]),
                SubtractOperation subtract when IsOwn(subtract.Inputs[0]) && !IsOwn(subtract.Inputs[1]) => ("-", subtract.Inputs[1]),
                MultiplyOperation multiply when IsOwn(multiply.Inputs[0]) && !IsOwn(multiply.Inputs[1]) => ("*", multiply.Inputs[1]),
                MultiplyOperation multiply when IsOwn(multiply.Inputs[1]) && !IsOwn(multiply.Inputs[0]) => ("*", multiply.Inputs[0]),
                BitwiseOrOperation either when variable.IsInteger && IsOwn(either.Inputs[0]) && !IsOwn(either.Inputs[1]) => ("|", either.Inputs[1]),
                BitwiseOrOperation either when variable.IsInteger && IsOwn(either.Inputs[1]) && !IsOwn(either.Inputs[0]) => ("|", either.Inputs[0]),
                BitwiseAndOperation both when variable.IsInteger && IsOwn(both.Inputs[0]) && !IsOwn(both.Inputs[1]) => ("&", both.Inputs[1]),
                BitwiseAndOperation both when variable.IsInteger && IsOwn(both.Inputs[1]) && !IsOwn(both.Inputs[0]) => ("&", both.Inputs[0]),
                BitwiseXorOperation xor when variable.IsInteger && IsOwn(xor.Inputs[0]) && !IsOwn(xor.Inputs[1]) => ("^", xor.Inputs[1]),
                BitwiseXorOperation xor when variable.IsInteger && IsOwn(xor.Inputs[1]) && !IsOwn(xor.Inputs[0]) => ("^", xor.Inputs[0]),
                // ishl by a constant prints as a multiply, so `t *= 2` for `t <<= 1`.
                ShiftLeftOperation { Amount: ConstantNode { IntegerValue: int amount } } shift
                    when IsOwn(shift.Value) && IsWrittenAsMultiply([shift])
                    => ("*", new ConstantNode(1 << amount)),
                ShiftLeftOperation shift when IsOwn(shift.Value) && variable.IsInteger
                    && !IsWrittenAsMultiply([shift]) => ("<<", shift.Amount),
                // HLSL fills from the variable's type: only a shift of that kind.
                ShiftRightOperation shift when IsOwn(shift.Value) && variable.IsInteger
                    && variable.IsUnsigned == shift.IsUnsigned => (">>", shift.Amount),
                _ => (null, null),
            };
            // A double's sum reads as integer lanes; a double variable asks only
            // that it is a double.
            if (laneOp == null || op != null && op != laneOp
                || (variable.IsDouble
                    ? !IsDoubleValued(value)
                    : variable.IsInteger != IsIntegerValued(value) || variable.IsInteger && IsFloatValued(value)))
            {
                return null;
            }
            op = laneOp;
            operands.Add(operand);
        }
        // `t0 -= 0.5`, not `t0 += -0.5`.
        if (op == "+" && operands.All(operand => operand is ConstantNode { IntegerValue: null, Value: < 0 }))
        {
            return ("-", [.. operands.Select(operand => (HlslTreeNode)new ConstantNode(-((ConstantNode)operand).Value))]);
        }
        // `t0 -= x * c`, not `t0 += x * -c`: fxc's mad of a negated factor.
        if (op == "+" && operands.All(operand => Unnegated(operand) != null))
        {
            return ("-", [.. operands.Select(Unnegated)]);
        }
        return (op, operands);
    }

    /// <summary>
    /// `1 - a * b`, not `a * -b + 1`: fxc's mad of a negated operand, the other
    /// addend no product of a negation itself. Negation is exact. The product is
    /// compiled from its own nodes, its factor's negation skipped, so what the
    /// writer records of the text is the graph's.
    /// </summary>
    private string TryCompileNegatedProductAdd(List<HlslTreeNode> components)
    {
        if (ValueTypes.ComputesInIntegers((Operation)components[0]) == true)
        {
            return null;
        }
        for (int side = 0; side < 2; side++)
        {
            List<HlslTreeNode> products = [.. components.Select(c => c.Inputs[side])];
            List<HlslTreeNode> others = [.. components.Select(c => c.Inputs[1 - side])];
            List<HlslTreeNode> negations = [.. products.Select(NegatedFactor)];
            if (negations.Any(n => n == null) || others.Any(o => NegatedFactor(o) != null || o is NegateOperation))
            {
                continue;
            }
            string minuend = CompileArithmeticOperand(others, false);
            foreach (HlslTreeNode negation in negations)
            {
                _skippedNegations.Add(negation);
            }
            int recorded = Recording?.Count ?? 0;
            try
            {
                string product = CompileArithmeticOperand(products, false);
                return $"{minuend} - {product}";
            }
            finally
            {
                // Their text here lacks the sign: named by it, the sign would be lost.
                HashSet<HlslTreeNode> unsigned = new(ReferenceEqualityComparer.Instance);
                unsigned.UnionWith(products);
                unsigned.UnionWith(negations);
                if (Recording != null)
                {
                    for (int k = Recording.Count - 1; k >= recorded; k--)
                    {
                        if (Recording[k].Nodes.Any(unsigned.Contains))
                        {
                            Recording.RemoveAt(k);
                        }
                    }
                }
                foreach (HlslTreeNode negation in negations)
                {
                    _skippedNegations.Remove(negation);
                }
            }
        }
        return null;
    }

    // Negations compiled as their values: TryCompileNegatedProductAdd.
    private readonly HashSet<HlslTreeNode> _skippedNegations = new(ReferenceEqualityComparer.Instance);

    // The negated factor of `x * -c`, one factor only; else null.
    private static HlslTreeNode NegatedFactor(HlslTreeNode operand)
    {
        if (operand is MultiplyOperation multiply)
        {
            for (int i = 0; i < 2; i++)
            {
                if (multiply.Inputs[i] is NegateOperation factor && multiply.Inputs[1 - i] is not NegateOperation)
                {
                    return factor;
                }
            }
        }
        return null;
    }

    // `-c` as `c`, `x * -c` as `x * c`; else null.
    private static HlslTreeNode Unnegated(HlslTreeNode operand)
    {
        if (operand is NegateOperation negate)
        {
            return negate.Value;
        }
        if (operand is MultiplyOperation multiply)
        {
            for (int i = 0; i < 2; i++)
            {
                if (multiply.Inputs[i] is NegateOperation factor && multiply.Inputs[1 - i] is not NegateOperation)
                {
                    return i == 0
                        ? new MultiplyOperation(factor.Value, multiply.Inputs[1])
                        : new MultiplyOperation(multiply.Inputs[0], factor.Value);
                }
            }
            // A negative literal factor: `t2 -= 0.0625 * t1`, the step fxc folded.
            for (int i = 0; i < 2; i++)
            {
                if (multiply.Inputs[i] is ConstantNode { IntegerValue: null, Value: < 0 } constant
                    && multiply.Inputs[1 - i] is not ConstantNode)
                {
                    var positive = new ConstantNode(-constant.Value);
                    return i == 0
                        ? new MultiplyOperation(positive, multiply.Inputs[1])
                        : new MultiplyOperation(multiply.Inputs[0], positive);
                }
            }
        }
        return null;
    }

    private static HlslTreeNode AssignedValue(TempAssignmentNode assignment)
    {
        return assignment.TempVariable.IsHalf
            && assignment.Value is ConvertOperation { TargetType: "half" } cast
            ? cast.Value
            : assignment.Value;
    }

    /// <summary>
    /// An msad4 accumulator: always a uint4, with 0 in lanes nothing reads.
    /// </summary>
    private string CompileMsadAccumulator(Msad4Node[] lanes)
    {
        if (lanes.Length == 4 && lanes.Select((l, i) => l.ComponentIndex == i).All(b => b))
        {
            return CompileAsInteger(lanes.Select(l => l.Accumulator));
        }
        var parts = new List<string>();
        for (int lane = 0; lane < 4; lane++)
        {
            Msad4Node read = lanes.FirstOrDefault(l => l.ComponentIndex == lane);
            parts.Add(read == null ? "0" : CompileAsInteger([read.Accumulator]));
        }
        return $"uint4({string.Join(", ", parts)})";
    }

    /// <summary>
    /// Compiles a value where an integer is wanted, such as an index or an element
    /// of an integer buffer: constructors are integer, and nothing gets asfloat.
    /// </summary>
    // A grouped array's later elements are no parameters of their own, but still
    // declarations (`patch[i].edge[1]`).
    private RegisterDeclaration VertexInputDeclaration(D3D10RegisterKey vertexKey, int componentIndex)
    {
        return _registers.FindInputDeclaration(vertexKey, componentIndex)
            ?? (_registers.RegisterDeclarations.TryGetValue(vertexKey, out RegisterDeclaration element)
                ? element
                : null);
    }

    /// <summary>
    /// As <see cref="CompileAsInteger(IEnumerable{HlslTreeNode})"/>, into a
    /// destination of the given signedness: its constructors and literals are.
    /// </summary>
    public string CompileAsInteger(IEnumerable<HlslTreeNode> group, bool unsigned)
    {
        bool wasAssigningToUnsigned = _assigningToUnsigned;
        _assigningToUnsigned = unsigned;
        try
        {
            return CompileAsInteger(group);
        }
        finally
        {
            _assigningToUnsigned = wasAssigningToUnsigned;
        }
    }

    public string CompileAsInteger(IEnumerable<HlslTreeNode> group)
    {
        bool wasAssigningToInteger = _assigningToInteger;
        bool wasReadingAsFloat = _readingAsFloat;
        _assigningToInteger = true;
        _readingAsFloat = false;
        try
        {
            return Compile(group);
        }
        finally
        {
            _assigningToInteger = wasAssigningToInteger;
            _readingAsFloat = wasReadingAsFloat;
        }
    }

    /// <summary>
    /// Writes a rerolled loop's body for the terms its lanes add: the names it
    /// declares, then the term. Supplied by the writer, which names.
    /// </summary>
    public Func<RerolledLoop, IList<IList<HlslTreeNode>>, (IList<string> Lines, IList<string> Terms)> CompileLoopBody { get; set; }

    /// <summary>
    /// A sum fxc unrolled, as the loop it was: the values its variables start
    /// from, then the loop adding each its term, whose array reads are indexed by
    /// the counter. Sums sharing their iterations are one loop.
    /// </summary>
    private string CompileRerolledSum(List<TempAssignmentNode> assignments)
    {
        List<List<TempAssignmentNode>> variables = [.. assignments
            .GroupBy(a => a.TempVariable.DeclarationIndex)
            .OrderBy(variable => variable.Key)
            .Select(variable => variable.OrderBy(a => a.TempVariable.ComponentIndex).ToList())];
        foreach (List<TempAssignmentNode> lanes in variables)
        {
            Compile(lanes.Select(a => (HlslTreeNode)a.TempVariable));
        }
        RerolledLoop loop = ((RerolledSumNode)assignments[0].Value).Loop;
        (IList<string> lines, IList<string> terms) = CompileLoopBody(loop,
            [.. variables.Select(lanes => (IList<HlslTreeNode>)[.. lanes.Select(a => ((RerolledSumNode)a.Value).Term)])]);
        var text = new System.Text.StringBuilder();
        var names = new List<string>();
        foreach (List<TempAssignmentNode> lanes in variables)
        {
            TempVariableNode variable = lanes[0].TempVariable;
            string name = $"{_registers.TemporaryPrefix}{variable.DeclarationIndex}";
            string type = variable.Qualifier + variable.TypeName
                + (variable.VariableSize > 1 ? variable.VariableSize.ToString() : "");
            string initialValue = Compile(lanes.Select(a => ((RerolledSumNode)a.Value).InitialValue));
            text.Append($"{type} {name} = {initialValue};\r\n");
            names.Add(name);
        }
        string counter = loop.Counter;
        // fxc unrolled it, and would not every loop. One up to a uniform over an
        // array it unrolls to the array's length unasked.
        if (loop.Bound == null)
        {
            text.Append("[unroll]\r\n");
        }
        string bound = loop.Bound == null ? (loop.Start + loop.Count).ToString(System.Globalization.CultureInfo.InvariantCulture) : Compile(loop.Bound);
        string start = loop.Start.ToString(System.Globalization.CultureInfo.InvariantCulture);
        text.Append($"for (int {counter} = {start}; {counter} < {bound}; {counter}++) {{\r\n");
        // A grid's columns, inside its rows.
        string indent = "\t";
        if (loop.Inner is RerolledLoop inner)
        {
            text.Append("\t[unroll]\r\n");
            string innerStart = inner.Start.ToString(System.Globalization.CultureInfo.InvariantCulture);
            string innerEnd = (inner.Start + inner.Count).ToString(System.Globalization.CultureInfo.InvariantCulture);
            text.Append($"\tfor (int {inner.Counter} = {innerStart}; {inner.Counter} < {innerEnd}; {inner.Counter}++) {{\r\n");
            indent = "\t\t";
        }
        foreach (string line in lines.SelectMany(line => line.Split("\r\n")))
        {
            text.Append($"{indent}{line}\r\n");
        }
        for (int v = 0; v < variables.Count; v++)
        {
            var sum = (RerolledSumNode)variables[v][0].Value;
            if (sum.Fold == "*")
            {
                text.Append($"{indent}{names[v]} *= {terms[v]};\r\n");
                continue;
            }
            if (sum.Fold != null)
            {
                text.Append($"{indent}{names[v]} = {sum.Fold}({names[v]}, {terms[v]});\r\n");
                continue;
            }
            string update = sum.Subtracted ? "-=" : "+=";
            text.Append($"{indent}{names[v]} {update} {terms[v]};\r\n");
        }
        if (loop.Inner != null)
        {
            text.Append("\t}\r\n");
        }
        text.Append('}');
        return text.ToString();
    }

    private string CompileNodesWithComponents(List<HlslTreeNode> components, HlslTreeNode first, int promoteToVectorSize)
    {
        var componentsWithIndices = components.Cast<IHasComponentIndex>();

        if (first is LoopCounterNode counter)
        {
            return counter.Loop?.Counter ?? LoopVariableName
                ?? throw new InvalidOperationException("aL used outside a counted loop");
        }

        if (first is IndexableTempLoadNode indexableTempLoad)
        {
            string swizzle = GetAstSourceSwizzleName(componentsWithIndices,
                _registers.IndexableTemps[indexableTempLoad.Register].Components,
                promoteToVectorSize);
            return $"x{indexableTempLoad.Register}[{CompileIndexableTempIndex(indexableTempLoad.Index)}]{swizzle}";
        }

        if (first is RelativeAddressNode relativeAddress)
        {
            RegisterComponentKey arrayKey = relativeAddress.RegisterComponentKey;
            string swizzle = GetAstSourceSwizzleName(componentsWithIndices,
                _registers.GetRegisterMaskedLength(arrayKey.RegisterKey),
                promoteToVectorSize);
            // An integer converted to float only to index (a loop counter's twin
            // in pixel shader model 3) indexes as itself.
            HlslTreeNode indexValue = relativeAddress.Index is ConvertOperation { TargetType: "float" } converted
                && (converted.Value is LoopCounterNode || IsIntegerValued(converted.Value))
                ? converted.Value
                : relativeAddress.Index;
            string index = CompileColorIndex(indexValue, 1)
                ?? CompileAsInteger([indexValue]);

            // A def-defined array is named after its first register.
            if (_registers.FindConstantArray(arrayKey.RegisterKey) is ConstantArray literals)
            {
                int literalOffset = arrayKey.RegisterKey.Number - literals.BaseRegisterIndex;
                if (literalOffset != 0)
                {
                    index = RegisterState.OffsetIndex(index, literalOffset);
                }
                return $"{literals.Name}[{index}]{swizzle}";
            }
            // The immediate constant buffer packs several arrays; the immediate in
            // `icb[r0.x + 5]` picks which, and names it.
            if (arrayKey.RegisterKey is D3D10RegisterKey immediateKey
                && immediateKey.OperandType == OperandType.ImmediateConstantBuffer)
            {
                // A member of an array of structs: `icb[i].m1`, the index unscaled.
                if (_registers.GetImmediateConstantBufferStruct() is ImmediateConstantBufferStruct table
                    && InstructionParser.UnscaledIndex(relativeAddress.Index) is (HlslTreeNode element, int scale)
                    && scale == table.Members)
                {
                    int member = immediateKey.Number;
                    string memberSwizzle = table.Widths[member] == 1
                        ? ""
                        : GetAstSourceSwizzleName(componentsWithIndices, table.Widths[member], promoteToVectorSize);
                    return $"{_registers.ImmediateConstantBufferName(0)}[{CompileAsInteger([element])}]"
                        + $".{ImmediateConstantBufferStruct.MemberName(member)}{memberSwizzle}";
                }
                // A constant index (an unrolled fork instance's) names its row, which
                // may lie in a later array than the base's: fxc reads one table
                // through windows `icb[r0.x + 1]` .. `icb[r0.x + 8]`.
                if (relativeAddress.Index is ConstantNode { IntegerValue: int row }
                    && immediateKey.Number + row is int absolute
                    && absolute >= 0 && absolute < _registers.ImmediateConstantBuffer.Count)
                {
                    int rowStart = _registers.ImmediateConstantBufferArrayStart(absolute);
                    return $"{_registers.ImmediateConstantBufferName(rowStart)}[{absolute - rowStart}]{swizzle}";
                }
                int start = _registers.ImmediateConstantBufferReadStart(
                    immediateKey.Number, relativeAddress.IndexAddend);
                int rowOffset = immediateKey.Number - start;
                return $"{_registers.ImmediateConstantBufferName(start)}"
                    + $"[{(rowOffset == 0 ? index : RegisterState.OffsetIndex(index, rowOffset))}]{swizzle}";
            }

            // Named from the declaration; the base register need not be the first:
            // `floats[i + 2]` reads c2[a0.x] when floats starts at c0.
            string arrayName = _registers.GetRegisterName(arrayKey);
            if (arrayKey.RegisterKey is D3D10RegisterKey vertexKey
                && vertexKey.OperandType is OperandType.Input or OperandType.OutputControlPoint
                && vertexKey.GSVertex.HasValue
                && VertexInputDeclaration(vertexKey, arrayKey.ComponentIndex)
                    is RegisterDeclaration vertex)
            {
                // `vertices[i].semantic`; the member is found by component, since
                // semantics can share a register.
                string memberSwizzle = GetAstSourceSwizzleName(componentsWithIndices,
                    _registers.GetRegisterMaskedLength(arrayKey),
                    promoteToVectorSize,
                    _registers.GetInputComponentBase(arrayKey));
                string vertexArray = vertexKey.OperandType == OperandType.OutputControlPoint
                    ? RegisterState.OutputPatchName
                    : _registers.InputArrayName;
                string field;
                if (relativeAddress.FieldIndex != null && vertex.ArrayLength <= 1 && vertex.ArrayElementIndex == 0
                    && _registers.ControlPointFieldRangeEnd(vertexKey) is int rangeEnd)
                {
                    // Fields of different semantics: picked by the index, one by one.
                    string fieldIndex = CompileAsInteger([relativeAddress.FieldIndex]);
                    // An expression is tested whole: `(i < 4 ? 1 : 0) == 0`, not a
                    // ternary whose last branch is the test.
                    if (fieldIndex.Contains(' ') && !IsBracketed(fieldIndex) && !IsOneCall(fieldIndex))
                    {
                        fieldIndex = $"({fieldIndex})";
                    }
                    string select = null;
                    for (int register = rangeEnd; register >= vertexKey.Number; register--)
                    {
                        D3D10RegisterKey fieldKey = vertexKey.WithAttribute(register);
                        var fieldComponentKey = new RegisterComponentKey(fieldKey, arrayKey.ComponentIndex);
                        RegisterDeclaration fieldVertex = VertexInputDeclaration(fieldKey, arrayKey.ComponentIndex)
                            ?? throw new NotImplementedException("an indexed control point field with no declaration");
                        string fieldSwizzle = GetAstSourceSwizzleName(componentsWithIndices,
                            _registers.GetRegisterMaskedLength(fieldComponentKey),
                            promoteToVectorSize,
                            _registers.GetInputComponentBase(fieldComponentKey));
                        string read = $"{vertexArray}[{index}].{fieldVertex.Name}{fieldSwizzle}";
                        select = select == null
                            ? read
                            : $"{fieldIndex} == {register - vertexKey.Number} ? {read} : {select}";
                    }
                    return $"({select})";
                }
                if (relativeAddress.FieldIndex != null)
                {
                    field = RegisterState.DynamicFieldName(
                        vertex, CompileAsInteger([relativeAddress.FieldIndex]));
                }
                else if (vertex.ArrayLength > 1 && !vertex.Name.EndsWith("]"))
                {
                    // The first element of a grouped run, read at its own register.
                    field = vertex.Name + "[0]";
                }
                else
                {
                    field = vertex.Name;
                }
                return $"{vertexArray}[{index}].{field}{memberSwizzle}";
            }
            // Input registers made one array by dcl_indexrange.
            if (arrayKey.RegisterKey is D3D10RegisterKey inputArrayKey
                && inputArrayKey.OperandType == OperandType.Input
                && !inputArrayKey.GSVertex.HasValue)
            {
                // The array, not the first element its register names when read alone.
                string inputArray = arrayName.EndsWith("[0]") ? arrayName[..^3] : arrayName;
                return $"{inputArray}[{index}]{swizzle}";
            }
            // Patch constants made one array by dcl_indexrange: `constants.weights[i]`.
            if (arrayKey.RegisterKey is D3D10RegisterKey patchArrayKey
                && patchArrayKey.OperandType == OperandType.InputPatchConstant
                && _registers.PatchConstantArray(patchArrayKey) is (string patchArray, int patchOffset))
            {
                return $"{patchArray}[{(patchOffset == 0 ? index : RegisterState.OffsetIndex(index, patchOffset))}]{swizzle}";
            }
            if (arrayKey.RegisterKey is D3D10RegisterKey d3d10ArrayKey
                && _registers.FindConstant(d3d10ArrayKey, arrayKey.ComponentIndex)
                    is ConstantDeclaration constantBufferArray)
            {
                arrayName = constantBufferArray.Name;
                int elementOffset = _registers.GetConstantBufferElementOffset(
                    d3d10ArrayKey, constantBufferArray);
                if (constantBufferArray.TypeInfo.MemberInfo != null
                    && constantBufferArray.TypeInfo.NumElements > 1)
                {
                    // Array of structs: element = index / stride; the constant
                    // offset's remainder picks the member.
                    int stride = constantBufferArray.RegistersPerElement;
                    string element = CompileRegisterIndexAsElement(relativeAddress, stride);
                    if (elementOffset / stride != 0)
                    {
                        element = RegisterState.OffsetIndex(element, elementOffset / stride);
                    }
                    if (RegisterState.TryGetStructMemberAt(constantBufferArray, $"{arrayName}[{element}]",
                        elementOffset % stride, arrayKey.ComponentIndex, out StructMemberAccess member))
                    {
                        if (member.IsMatrix)
                        {
                            int row = (elementOffset % stride) - member.StartOffset / 4;
                            swizzle = GetAstSourceSwizzleName(
                                componentsWithIndices, member.MatrixRowWidth, promoteToVectorSize);
                            return $"{member.MatrixRow(row)}{swizzle}";
                        }
                        swizzle = GetAstSourceSwizzleName(
                            componentsWithIndices, member.Width, promoteToVectorSize, member.ComponentBase);
                        return $"{member.Name}{swizzle}";
                    }
                }
                // One struct holding an array (`rig.bones[b].m`): the index counts the
                // array member's registers.
                if (constantBufferArray.TypeInfo.MemberInfo != null
                    && constantBufferArray.TypeInfo.NumElements <= 1
                    && RegisterState.TryGetIndexedStructMember(constantBufferArray.TypeInfo, arrayName,
                        elementOffset, arrayKey.ComponentIndex,
                        stride => CompileRegisterIndexAsElement(relativeAddress, stride),
                        out StructMemberAccess indexedMember, out int registerInElement))
                {
                    if (indexedMember.IsMatrix)
                    {
                        int row = registerInElement - indexedMember.StartOffset / 4;
                        swizzle = GetAstSourceSwizzleName(
                            componentsWithIndices, indexedMember.MatrixRowWidth, promoteToVectorSize);
                        return $"{indexedMember.MatrixRow(row)}{swizzle}";
                    }
                    swizzle = GetAstSourceSwizzleName(componentsWithIndices, indexedMember.Width,
                        promoteToVectorSize, indexedMember.ComponentBase);
                    return $"{indexedMember.Name}{swizzle}";
                }
                // One matrix: the index picks its register, a row (or a column).
                if (constantBufferArray.TypeInfo.Rows > 1 && constantBufferArray.TypeInfo.NumElements <= 1)
                {
                    string register = index;
                    if (elementOffset != 0)
                    {
                        register = RegisterState.OffsetIndex(register, elementOffset);
                    }
                    int lane = swizzle.Length == 2 && swizzle[0] == '.' ? "xyzw".IndexOf(swizzle[1]) : -1;
                    return constantBufferArray.TypeInfo.ParameterClass == ParameterClass.MatrixRows
                        ? $"{arrayName}[{register}]{swizzle}"
                        : lane >= 0
                            ? $"{arrayName}[{lane}][{register}]"
                            : $"transpose({arrayName})[{register}]{swizzle}";
                }
                if (constantBufferArray.TypeInfo.Rows > 1)
                {
                    // Array of matrices: element = index / rows, then the row. An
                    // offset past an element is the next element's row: `cb0[r1.y + 6]`
                    // of float4x4s is row 2 of cas[t0 + 1], not row 6 of cas[t0].
                    int perElement = Math.Max(constantBufferArray.RegistersPerElement, 1);
                    string matrixElement = CompileRegisterIndexAsElement(relativeAddress, perElement);
                    if (elementOffset / perElement != 0)
                    {
                        matrixElement = RegisterState.OffsetIndex(matrixElement, elementOffset / perElement);
                    }
                    return RegisterState.MatrixRegisterComponents(
                        constantBufferArray.TypeInfo, $"{arrayName}[{matrixElement}]",
                        elementOffset % perElement, swizzle);
                }
                if (elementOffset != 0)
                {
                    index = RegisterState.OffsetIndex(index, elementOffset);
                }
                return $"{arrayName}[{index}]{swizzle}";
            }
            if (arrayKey.RegisterKey is D3D9RegisterKey d3d9ArrayKey
                && _registers.FindConstant(d3d9ArrayKey) is ConstantDeclaration array)
            {
                arrayName = array.Name;
                int registerOffset = d3d9ArrayKey.Number - array.RegisterIndex;
                if (array.TypeInfo.MemberInfo != null)
                {
                    // Array of structs: element = index / stride; the remainder
                    // register picks the member.
                    int stride = Math.Max(array.RegistersPerElement, 1);
                    string element = CompileRegisterIndexAsElement(relativeAddress, stride);
                    if (registerOffset / stride != 0)
                    {
                        element = RegisterState.OffsetIndex(element, registerOffset / stride);
                    }
                    if (RegisterState.TryGetStructMemberAtRegister(
                            array, $"{arrayName}[{element}]", registerOffset % stride,
                            out StructMemberAccess member))
                    {
                        // A matrix comes back whole; the register picks its row.
                        if (member.IsMatrix)
                        {
                            member = RegisterState.MatrixRowOf(member, registerOffset % stride);
                        }
                        string memberSwizzle = member.Width <= 1
                            ? ""
                            : GetAstSourceSwizzleName(
                                componentsWithIndices, member.Width, promoteToVectorSize);
                        return $"{member.Name}{memberSwizzle}";
                    }
                }
                if (array.TypeInfo.Rows > 1)
                {
                    // Array of matrices: element = index / rows, then the row; an
                    // offset past an element is the next element's row.
                    int perElement = Math.Max(array.RegistersPerElement, 1);
                    string element = CompileRegisterIndexAsElement(relativeAddress, perElement);
                    if (registerOffset / perElement != 0)
                    {
                        element = RegisterState.OffsetIndex(element, registerOffset / perElement);
                    }
                    return RegisterState.MatrixRegisterComponents(
                        array.TypeInfo, $"{arrayName}[{element}]", registerOffset % perElement, swizzle);
                }
                if (registerOffset != 0)
                {
                    index = RegisterState.OffsetIndex(index, registerOffset);
                }
            }
            return $"{arrayName}[{index}]{swizzle}";
        }

        if (first is RegisterInputNode shaderInput)
        {
            var registerKey = shaderInput.RegisterComponentKey.RegisterKey;

            string swizzle = "";
            if (!(registerKey is D3D9RegisterKey d3D9RegisterKey && d3D9RegisterKey.Type == RegisterType.Sampler)
                && !(registerKey is D3D10RegisterKey d3D10RegisterKey && d3D10RegisterKey.OperandType == OperandType.Immediate32))
            {
                // At most one of the two bases is non-zero for a register.
                int componentBase = _registers.GetConstantComponentBase(shaderInput.RegisterComponentKey)
                    + _registers.GetInputComponentBase(shaderInput.RegisterComponentKey);
                swizzle = GetAstSourceSwizzleName(componentsWithIndices,
                    _registers.GetRegisterMaskedLength(shaderInput.RegisterComponentKey),
                    promoteToVectorSize,
                    componentBase,
                    _registers.GetConstantComponentsPerElement(shaderInput.RegisterComponentKey));
            }

            // A struct member owns its register; the swizzle is over its components.
            if (_registers.TryGetConstantMember(shaderInput.RegisterComponentKey, out StructMemberAccess member))
            {
                if (member.Width <= 1)
                {
                    return IndexedConstantName(member.Name, shaderInput);
                }
                string memberSwizzle = GetAstSourceSwizzleName(
                    componentsWithIndices, member.Width, promoteToVectorSize);
                return IndexedConstantName($"{member.Name}{memberSwizzle}", shaderInput);
            }

            // Not a plain swizzle: a matrix column component is a subscripted element.
            return IndexedConstantName(
                _registers.GetRegisterComponents(shaderInput.RegisterComponentKey, swizzle), shaderInput);
        }

        if (first is ResourceLoadNode resourceLoad)
        {
            string loadSwizzle = GetAstSourceSwizzleName(
                componentsWithIndices, 4, promoteToVectorSize);
            if (TryCompileTextureBufferLoad(resourceLoad, loadSwizzle, out string textureBufferRead))
            {
                return textureBufferRead;
            }
            // A writable view is read by subscript rather than Load.
            bool isWritableView = resourceLoad.Resource.RegisterComponentKey.RegisterKey
                is D3D10RegisterKey { OperandType: OperandType.UnorderedAccessView };
            ResourceDefinition resourceDefinition = _registers.ResourceDefinitions
                .Where(d => d.ShaderInputType == (isWritableView
                    ? D3DShaderInputType.UavRWTyped
                    : D3DShaderInputType.Texture))
                .First(d => d.BindPoint == resourceLoad.Resource.RegisterComponentKey.RegisterKey.Number);
            // A view of fewer than four is read by its own width: `b[i]`, not `b[i].x`.
            if (resourceDefinition.ReturnComponents is int viewWidth and >= 1 and < 4
                && componentsWithIndices.All(c => c.ComponentIndex < viewWidth))
            {
                loadSwizzle = GetAstSourceSwizzleName(componentsWithIndices, viewWidth, promoteToVectorSize);
            }
            // Load addresses are integer texels: no float constructor, no asfloat.
            bool wasAssigningToInteger = _assigningToInteger;
            bool wasReadingAsFloat = _readingAsFloat;
            bool wasAssigningToUnsigned = _assigningToUnsigned;
            _assigningToInteger = true;
            _readingAsFloat = false;
            // Nor the texel's sign: `uint2 t = ta.Load(int4(...))`.
            _assigningToUnsigned = false;
            string address;
            try
            {
                address = CompileOffsetAddress(resourceLoad.Address.ToList())
                    ?? Compile(resourceLoad.Address, resourceLoad.Address.Count());
                // Equal constants compile to one literal, which a texel address
                // takes no more than a subscript does (`uav[0]` is X3120).
                if (resourceLoad.Address.Count() > 1 && resourceLoad.Address.All(a => a is ConstantNode)
                    && !address.Contains(','))
                {
                    address = $"int{resourceLoad.Address.Count()}("
                        + string.Join(", ", resourceLoad.Address.Cast<ConstantNode>().Select(constant =>
                            (constant.IntegerValue ?? (int)constant.Value).ToString(System.Globalization.CultureInfo.InvariantCulture)))
                        + ")";
                }
            }
            finally
            {
                _assigningToInteger = wasAssigningToInteger;
                _readingAsFloat = wasReadingAsFloat;
                _assigningToUnsigned = wasAssigningToUnsigned;
            }
            string loadOffsets = CompileSampleOffsets(resourceLoad.SampleOffsets, resourceDefinition);
            string sampleIndex = resourceLoad.HasSampleIndex
                ? $", {CompileAsInteger([resourceLoad.SampleIndex])}"
                : "";
            if (resourceLoad.Status != null && loadOffsets == "" && !isWritableView)
            {
                loadOffsets = ZeroOffsetBeforeStatus(resourceDefinition);
            }
            string loaded = resourceLoad.Status != null
                ? $"{ResourceName(resourceDefinition.Name, resourceLoad.Resource)}.Load({address}{sampleIndex}{loadOffsets}{CompileStatusArgument(resourceLoad.Status)}){loadSwizzle}"
                : isWritableView
                ? $"{ResourceName(resourceDefinition.Name, resourceLoad.Resource)}[{address}]{loadSwizzle}"
                : $"{ResourceName(resourceDefinition.Name, resourceLoad.Resource)}.Load({address}{sampleIndex}{loadOffsets}){loadSwizzle}";
            // An integer texel read as a float is reinterpreted (e.g. a packed depth).
            if (resourceDefinition.IsIntegerReturnType && !_readingAsBits && !_assigningToInteger
                && components.All(c => ValueTypes.ReadAsInteger(c) != true))
            {
                loaded = $"asfloat({loaded})";
            }
            return loaded;
        }

        if (first is RenderTargetSampleCountNode)
        {
            return "GetRenderTargetSampleCount()";
        }

        if (first is SamplePositionNode samplePosition)
        {
            // The swizzle comes from the resource operand.
            string positionSwizzle = GetAstSourceSwizzleName(
                components.Select(c => (IHasComponentIndex)((SamplePositionNode)c).Resource),
                2, promoteToVectorSize);
            string index = CompileAsInteger([samplePosition.SampleIndex]);
            if (samplePosition.Resource.RegisterComponentKey.RegisterKey
                is D3D10RegisterKey { OperandType: OperandType.Rasterizer })
            {
                return $"GetRenderTargetSamplePosition({index}){positionSwizzle}";
            }
            string sampled = _registers.GetRegisterName(
                samplePosition.Resource.RegisterComponentKey.RegisterKey);
            return $"{sampled}.GetSamplePosition({index}){positionSwizzle}";
        }

        if (first is TextureLoadOutputNode textureLoad)
        {
            // The channel comes from the resource operand's swizzle. Except for lod,
            // whose result is a scalar float that cannot be swizzled.
            string swizzle = textureLoad.Controls.HasFlag(TextureLoadControls.CalculateLod)
                ? ""
                : textureLoad.Texture != null
                    ? GetAstSourceSwizzleName(
                        components.Select(c => (IHasComponentIndex)((TextureLoadOutputNode)c).Texture),
                        4, promoteToVectorSize)
                    : GetAstSourceSwizzleName(componentsWithIndices, 4, promoteToVectorSize);

            var textureDefinition = _registers.ResourceDefinitions
                .Where(d => d.ShaderInputType == D3DShaderInputType.Texture)
                .FirstOrDefault(d => d.BindPoint == textureLoad.Texture.RegisterComponentKey.RegisterKey.Number);
            // A sample is as wide as its view, and a comparison one wide: `shadow.SampleCmp(...)`,
            // not `.x` after it. A gather returns four whatever the view.
            if (textureDefinition != null && textureLoad.Texture != null
                && !textureLoad.Controls.HasFlag(TextureLoadControls.CalculateLod)
                && !textureLoad.Controls.HasFlag(TextureLoadControls.Gather)
                && (textureLoad.Controls.HasFlag(TextureLoadControls.Compare) ? 1 : textureDefinition.ReturnComponents)
                    is int sampleWidth and >= 1 and < 4)
            {
                IHasComponentIndex[] lanes = [.. components.Select(c => (IHasComponentIndex)((TextureLoadOutputNode)c).Texture)];
                if (lanes.All(lane => lane.ComponentIndex < sampleWidth))
                {
                    swizzle = GetAstSourceSwizzleName(lanes, sampleWidth, promoteToVectorSize);
                }
            }
            if (textureDefinition != null)
            {
                var samplerDefinition = _registers.ResourceDefinitions
                    .Where(d => d.ShaderInputType == D3DShaderInputType.Sampler)
                    .FirstOrDefault(d => d.BindPoint == textureLoad.Sampler.RegisterComponentKey.RegisterKey.Number);
                string texcoords = Compile(textureLoad.TextureCoordinateInputs, textureDefinition.GetDimensionSize());
                string method = "Sample";
                string extraArguments = "";
                if (textureLoad.Controls.HasFlag(TextureLoadControls.CalculateLod))
                {
                    method = textureLoad.Controls.HasFlag(TextureLoadControls.Unclamped)
                        ? "CalculateLevelOfDetailUnclamped"
                        : "CalculateLevelOfDetail";
                }
                else if (textureLoad.Controls.HasFlag(TextureLoadControls.Gather))
                {
                    // The sampler swizzle picks the gathered channel (`s0.y` is green).
                    string channel = textureLoad.Sampler.RegisterComponentKey.ComponentIndex switch
                    {
                        1 => "Green",
                        2 => "Blue",
                        3 => "Alpha",
                        _ => "",
                    };
                    if (textureLoad.Controls.HasFlag(TextureLoadControls.Compare))
                    {
                        method = "GatherCmp" + channel;
                        extraArguments = $", {CompileFloatOperand(textureLoad.ScalarArgument)}";
                    }
                    else
                    {
                        method = "Gather" + channel;
                    }
                }
                else if (textureLoad.Controls.HasFlag(TextureLoadControls.Grad))
                {
                    method = "SampleGrad";
                    // An array's gradients leave out the slice: float2 for a
                    // Texture2DArray, whose coordinates are three.
                    int gradientLanes = textureDefinition.Dimension switch
                    {
                        ResourceDimension.Texture1DArray => 1,
                        ResourceDimension.Texture2DArray => 2,
                        ResourceDimension.TextureCubeArray => 3,
                        _ => int.MaxValue,
                    };
                    extraArguments = $", {Compile([.. textureLoad.DerivativeX.Take(gradientLanes)])}, {Compile([.. textureLoad.DerivativeY.Take(gradientLanes)])}";
                }
                else if (textureLoad.ScalarArgument != null)
                {
                    method = textureLoad.Controls switch
                    {
                        TextureLoadControls.Lod => "SampleLevel",
                        TextureLoadControls.Bias => "SampleBias",
                        TextureLoadControls.Compare => "SampleCmp",
                        _ => "SampleCmpLevelZero",
                    };
                    extraArguments = $", {CompileFloatOperand(textureLoad.ScalarArgument)}";
                }
                extraArguments += textureLoad.OffsetCounters != null
                    ? CompileOffsetCounters(textureLoad.OffsetCounters, textureDefinition)
                    : CompileSampleOffsets(textureLoad.SampleOffsets, textureDefinition);
                if (textureLoad.Controls.HasFlag(TextureLoadControls.ProgrammableOffset))
                {
                    // An immediate offset is integer bits (`l(-9, -8)`), not floats.
                    extraArguments += textureLoad.Offsets.All(offset => offset is ConstantNode)
                        ? $", {CompileIntegers([.. textureLoad.Offsets.Cast<ConstantNode>().Select(constant =>
                            constant.IntegerValue ?? BitConverter.SingleToInt32Bits(constant.Value))])}"
                        : $", {CompileAsInteger(textureLoad.Offsets.ToList())}";
                }
                if (textureLoad.Clamp != null || textureLoad.Status != null)
                {
                    if (textureLoad.SampleOffsets == null
                        && !textureLoad.Controls.HasFlag(TextureLoadControls.ProgrammableOffset))
                    {
                        extraArguments += ZeroOffsetBeforeStatus(textureDefinition);
                    }
                    if (textureLoad.Clamp != null)
                    {
                        extraArguments += $", {CompileAsFloat([textureLoad.Clamp])}";
                    }
                    extraArguments += CompileStatusArgument(textureLoad.Status);
                }
                return $"{ResourceName(textureDefinition.Name, textureLoad.Texture)}.{method}({ResourceName(samplerDefinition.Name, textureLoad.Sampler)}, {texcoords}{extraArguments}){swizzle}";
            }
            else
            {
                string sampler = Compile(new[] { textureLoad.Sampler });
                string texcoords = Compile(textureLoad.TextureCoordinateInputs);
                var samplerConstant = _registers.FindConstant(RegisterSet.Sampler,
                    textureLoad.Sampler.RegisterComponentKey.RegisterKey.Number);
                string samplerType = samplerConstant.TypeInfo.ParameterType == ParameterType.SamplerCube
                    ? "CUBE"
                    : (samplerConstant.GetSamplerDimension() + "D");
                string bias = textureLoad.Controls.HasFlag(TextureLoadControls.Bias) ? "bias" : "";
                string lod = textureLoad.Controls.HasFlag(TextureLoadControls.Lod) ? "lod" : "";
                string grad = textureLoad.Controls.HasFlag(TextureLoadControls.Grad) ? "grad" : "";
                string gradParams = textureLoad.Controls.HasFlag(TextureLoadControls.Grad)
                    ? (", " + Compile(textureLoad.DerivativeX) + ", " + Compile(textureLoad.DerivativeY))
                    : "";
                string proj = textureLoad.Controls.HasFlag(TextureLoadControls.Project) ? "proj" : "";
                return $"tex{samplerType}{bias}{lod}{grad}{proj}({sampler}, {texcoords}{gradParams}){swizzle}";
            }
        }

        if (first is Msad4Node msad)
        {
            // Reference and source are shared by all components; the accumulator is
            // gathered across them. Every msad4 parameter is a uint.
            bool wasAssigningToUnsigned = _assigningToUnsigned;
            _assigningToUnsigned = true;
            string reference;
            string sourceLow;
            string sourceHigh;
            string accumulator;
            try
            {
                reference = CompileAsInteger([msad.Reference]);
                sourceLow = CompileAsInteger([msad.SourceLow]);
                // Lane 0's window is the low word alone: a call of that lane only
                // reads no high word, which fxc's next round reads back as 0.
                sourceHigh = components.All(c => ((Msad4Node)c).ComponentIndex == 0)
                    ? "0"
                    : CompileAsInteger([msad.SourceHigh]);
                accumulator = CompileMsadAccumulator(components.Cast<Msad4Node>().ToArray());
            }
            finally
            {
                _assigningToUnsigned = wasAssigningToUnsigned;
            }
            string msadSwizzle = GetAstSourceSwizzleName(
                componentsWithIndices, 4, promoteToVectorSize);
            return $"msad4({reference}, uint2({sourceLow}, {sourceHigh}), {accumulator})"
                + msadSwizzle;
        }

        if (first is InterfaceCallNode call)
        {
            // One call, swizzled.
            MarkMatched(components);
            LinkageModel.InterfaceInfo iface =
                _registers.Linkage.InterfaceByNumber(call.InterfaceNumber);
            string arguments = string.Join(", ", call.ArgumentComponents
                .Select(argument => Compile(argument)));
            LinkageModel.MethodInfo method = iface.Methods[call.FunctionIndex];
            string callSwizzle = GetAstSourceSwizzleName(
                componentsWithIndices, method.ReturnComponents, promoteToVectorSize);
            // An instance picked at run time: `f[which]`, `f[which + 1]`.
            string instance = iface.InstanceExpression(call.InstanceIndex);
            if (call.HasIndex)
            {
                string index = CompileAsInteger([call.Index]);
                instance = call.InstanceIndex == 0
                    ? $"{iface.InstanceName}[{index}]"
                    : $"{iface.InstanceName}[{RegisterState.OffsetIndex(index, call.InstanceIndex)}]";
            }
            return $"{instance}.{method.Name}({arguments}){callSwizzle}";
        }

        if (first is LitOutputNode lit)
        {
            string nDotL = Compile(new[] { lit.NDotL });
            string nDotH = Compile(new[] { lit.NDotH });
            string specularPower = Compile(new[] { lit.SpecularPower });
            string litSwizzle = GetAstSourceSwizzleName(
                componentsWithIndices, 4, promoteToVectorSize);
            return $"lit({nDotL}, {nDotH}, {specularPower}){litSwizzle}";
        }

        // Lanes of a blend no multiplication took: the register, then the lanes.
        if (first is MatrixRowNode blendRow
            && components.All(c => c is MatrixRowNode lane
                && ReferenceEquals(lane.Blend, blendRow.Blend) && lane.Register == blendRow.Register))
        {
            string blended = Compile([blendRow.Blend]);
            string register = blendRow.MatrixType.ParameterClass == ParameterClass.MatrixRows
                ? (blended.Contains(' ') ? $"({blended})" : blended) + $"[{blendRow.Register}]"
                : $"transpose({blended})[{blendRow.Register}]";
            string laneSwizzle = GetAstSourceSwizzleName(componentsWithIndices,
                blendRow.MatrixType.ParameterClass == ParameterClass.MatrixRows
                    ? blendRow.MatrixType.Columns
                    : blendRow.MatrixType.Rows,
                promoteToVectorSize);
            return register + laneSwizzle;
        }
        // One component across registers: a column major matrix's row, a row
        // major one's column.
        if (first is MatrixRowNode crossRow
            && components.All(c => c is MatrixRowNode lane
                && ReferenceEquals(lane.Blend, crossRow.Blend) && lane.ComponentIndex == crossRow.ComponentIndex))
        {
            string blended = Compile([crossRow.Blend]);
            string vector = crossRow.MatrixType.ParameterClass == ParameterClass.MatrixRows
                ? $"transpose({blended})[{crossRow.ComponentIndex}]"
                : (blended.Contains(' ') ? $"({blended})" : blended) + $"[{crossRow.ComponentIndex}]";
            return vector + "." + string.Concat(components.Select(c => "xyzw"[((MatrixRowNode)c).Register]));
        }

        if (first is MatrixMultiplyOutputNode matrixComponent)
        {
            // Swizzle against the multiplication's width, not the register's.
            MarkMatched(components);
            string multiplied = _matrixMultiplicationCompiler.Compile(matrixComponent.Matrix);
            string matrixSwizzle = GetAstSourceSwizzleName(componentsWithIndices,
                matrixComponent.RowCount, promoteToVectorSize);
            return $"{multiplied}{matrixSwizzle}";
        }

        if (first is ReflectOutputNode reflectComponent)
        {
            // Swizzle against the vector's width, not the register's.
            MarkMatched(components);
            string incident = CompileAsFloat(reflectComponent.Incident.Inputs);
            string normal = CompileAsFloat(reflectComponent.Normal.Inputs);
            string reflectSwizzle = GetAstSourceSwizzleName(componentsWithIndices,
                reflectComponent.Incident.Inputs.Count, promoteToVectorSize);
            return $"reflect({incident}, {normal}){reflectSwizzle}";
        }

        if (first is NormalizeOutputNode)
        {
            // Swizzle against the vector's width, not the register's (nrm writes .xyz).
            MarkMatched(components);
            // All components permuted: `normalize(t1.yzx).zxy` is normalize(t1).
            if (components.Count == first.Inputs.Count && components.Count > 1
                && components.All(c => c is NormalizeOutputNode n && n.Inputs.SequenceEqual(first.Inputs))
                && components.Select(c => ((NormalizeOutputNode)c).ComponentIndex).Distinct().Count() == components.Count)
            {
                return $"normalize({CompileAsFloat(components.Select(c => first.Inputs[((NormalizeOutputNode)c).ComponentIndex]))})";
            }
            string input = CompileAsFloat(first.Inputs);
            string swizzle = GetAstSourceSwizzleName(componentsWithIndices, first.Inputs.Count,
                promoteToVectorSize);
            return $"normalize({input}){swizzle}";
        }

        if (first is TempAssignmentNode tempAssignment)
        {
            if (tempAssignment.Value is ResourceInfoNode)
            {
                return CompileResourceInfoCall(components.Cast<TempAssignmentNode>().ToList());
            }
            if (tempAssignment.Value is ConsumeNode)
            {
                return CompileConsumeCall(components.Cast<TempAssignmentNode>().ToList());
            }
            // A whole element written once is the struct; marked here, where the
            // variable is declared, its readers name its members.
            if (!tempAssignment.IsReassignment
                && tempAssignment.TempVariable.StructuredElementOf == null
                && components.Count == tempAssignment.TempVariable.VariableSize
                && components.All(a => ((TempAssignmentNode)a).TempVariable.WritingInstructions.Count == 1)
                && WholeStructuredElement([.. components.Cast<TempAssignmentNode>()
                    .OrderBy(a => a.TempVariable.ComponentIndex).Select(a => a.Value)]) is RegisterKey wholeBuffer)
            {
                // Each lane typed as its member, so readers convert as from the member.
                foreach (TempAssignmentNode lane in components.Cast<TempAssignmentNode>())
                {
                    TempVariableNode variable = lane.TempVariable;
                    variable.StructuredElementOf = wholeBuffer;
                    int address = variable.ComponentIndex * 4;
                    variable.IsInteger = _registers.IsIntegerStructuredMember(wholeBuffer, address) ?? variable.IsInteger;
                    variable.IsUnsigned = variable.IsInteger
                        && (_registers.IsUnsignedStructuredMember(wholeBuffer, address) ?? variable.IsUnsigned);
                    variable.IsBits = false;
                }
            }
            if (tempAssignment.TempVariable.StructuredElementOf is RegisterKey elementBuffer
                && !tempAssignment.IsReassignment
                && tempAssignment.Value is LoadStructuredNode elementLoad
                && components.Count == tempAssignment.TempVariable.VariableSize
                && _registers.FindStructuredBuffer(elementBuffer) is ResourceDefinition elementResource
                && StructuredElementTypeName?.Invoke(elementResource) is string elementType)
            {
                // A whole element is the struct: `P t0 = all[i];`.
                return $"{elementType} {_registers.TemporaryPrefix}{tempAssignment.TempVariable.DeclarationIndex}"
                    + $" = {ResourceName(_registers.GetRegisterName(elementBuffer), elementLoad.Inputs[2])}"
                    + $"[{CompileAsInteger([elementLoad.Address])}];";
            }
            if (tempAssignment.Value is DoubleBitsNode)
            {
                return CompileDoubleBitsCall(components.Cast<TempAssignmentNode>().ToList());
            }
            if (tempAssignment.Value is RerolledSumNode)
            {
                return CompileRerolledSum([.. components.Cast<TempAssignmentNode>()]);
            }
            // A tiled-resource access's out status is declared before the call.
            if (!_declaringTiledStatus
                && TiledStatusNode.Of(tempAssignment.Value) is { NamedAs: TempVariableNode status })
            {
                _declaringTiledStatus = true;
                try
                {
                    string declaration = $"uint {Compile([status])};";
                    return declaration + "\r\n" + (CompileMixedTiledAccess(components)
                        ?? CompileNodesWithComponents(components, first, promoteToVectorSize));
                }
                finally
                {
                    _declaringTiledStatus = false;
                }
            }

            string variableCompiled = Compile(components.Select(a => (a as TempAssignmentNode).TempVariable));

            string type;
            if (tempAssignment.IsReassignment)
            {
                type = string.Empty;
            }
            else
            {
                type = tempAssignment.TempVariable.Qualifier + tempAssignment.TempVariable.TypeName;
                if (tempAssignment.TempVariable.VariableSize > 1)
                {
                    type += tempAssignment.TempVariable.VariableSize;
                }
                type += " ";
                variableCompiled = $"{_registers.TemporaryPrefix}{tempAssignment.TempVariable.DeclarationIndex}";
                // Declared whole, so the value goes in lane order; a reader compiled
                // first may have numbered the lanes in its own order.
                components = [.. components.OrderBy(a => ((TempAssignmentNode)a).TempVariable.ComponentIndex)];
            }
            bool wasAssigningToInteger = _assigningToInteger;
            bool wasAssigningToUnsigned = _assigningToUnsigned;
            bool wasAssignedDirectly = _assignedDirectlyToInteger;
            bool wasAssigningToBool = _assigningToBool;
            _assigningToInteger = tempAssignment.TempVariable.IsInteger;
            _assigningToUnsigned = tempAssignment.TempVariable.IsUnsigned;
            _assignedDirectlyToInteger = tempAssignment.TempVariable.IsInteger;
            _assigningToBool = tempAssignment.TempVariable.IsBool;
            int wasTopDepth = _topDepth;
            _topDepth = _compileDepth + 1;
            HashSet<HlslTreeNode> wasAssignedVariables = _assignedVariables;
            _assignedVariables = HlslTreeNode.NewNodeSet();
            foreach (TempAssignmentNode assigned in components.Cast<TempAssignmentNode>())
            {
                _assignedVariables.Add(assigned.TempVariable);
            }
            string compiled;
            try
            {
                if (tempAssignment.IsReassignment
                    && CompoundAssignment(components.Cast<TempAssignmentNode>().ToList()) is var (op, operands))
                {
                    string operand = Compile(operands);
                    return operands.Count == 1 && operand == "1" && op is "+" or "-"
                        ? $"{variableCompiled}{op}{op};"
                        : $"{variableCompiled} {op}= {operand};";
                }
                compiled = Compile(components.Select(a => AssignedValue((TempAssignmentNode)a)));
            }
            finally
            {
                _assigningToInteger = wasAssigningToInteger;
                _assigningToUnsigned = wasAssigningToUnsigned;
                _assignedDirectlyToInteger = wasAssignedDirectly;
                _assigningToBool = wasAssigningToBool;
                _topDepth = wasTopDepth;
                _assignedVariables = wasAssignedVariables;
            }
            // A mask constant into a bool is the bool: `t = -1` is `t = true`.
            // A float into an integer variable is its bits (if every component is;
            // mixed vectors reinterpret per component in the constructor).
            if (tempAssignment.TempVariable.IsBool
                && components.Count == 1
                && AssignedValue(tempAssignment) is ConstantNode mask)
            {
                compiled = mask.Value == 0 && mask.IntegerValue is null or 0 ? "false" : "true";
            }
            // A condition into an integer or float variable is its mask, as fxc's
            // comparison makes it: a bool converts to 1, which a reader masking
            // bits with it would see, and asint and asfloat take no bool.
            else if (!tempAssignment.TempVariable.IsBool && !tempAssignment.TempVariable.IsDouble
                && components.All(a => IsBoolean(AssignedValue((TempAssignmentNode)a))))
            {
                string maskValue = CompileMaskValue([.. components.Select(a => AssignedValue((TempAssignmentNode)a))]);
                // The whole right-hand side needs no parentheses of its own.
                compiled = tempAssignment.TempVariable.IsInteger ? maskValue[1..^1] : $"asfloat{maskValue}";
            }
            else if (tempAssignment.TempVariable.IsInteger
                && components.All(a => IsFloatValued(((TempAssignmentNode)a).Value)))
            {
                compiled = $"asint({compiled})";
            }
            // A float immediate moved into an integer variable is its bits: the
            // variable is read back with asfloat, where 10 would be a denormal.
            else if (tempAssignment.TempVariable.IsInteger && !tempAssignment.TempVariable.IsDouble
                && components.All(a => AssignedValue((TempAssignmentNode)a) is ConstantNode { IntegerValue: null } constant
                    && float.IsNormal(constant.Value)))
            {
                compiled = CompileIntegers([.. components.Select(a =>
                    BitConverter.SingleToInt32Bits(((ConstantNode)AssignedValue((TempAssignmentNode)a)).Value))]);
            }
            // Integer constants into a float variable are fxc's untyped immediates:
            // the float their bits make (`1`, not 1065353216).
            // Beside float constants too (`float2(1, 1.0's bits)`).
            else if (!tempAssignment.TempVariable.IsInteger && !tempAssignment.TempVariable.IsDouble
                && components.Any(a => AssignedValue((TempAssignmentNode)a) is ConstantNode { IntegerValue: not null })
                && components.All(a => AssignedValue((TempAssignmentNode)a) is ConstantNode { IntegerValue: int bits }
                    && float.IsNormal(BitConverter.Int32BitsToSingle(bits))
                    || AssignedValue((TempAssignmentNode)a) is ConstantNode { IntegerValue: 0 }
                    || AssignedValue((TempAssignmentNode)a) is ConstantNode { IntegerValue: null }))
            {
                List<string> floats = [.. components.Select(a => (ConstantNode)AssignedValue((TempAssignmentNode)a))
                    .Select(constant => ConstantFormatter.Format(constant.IntegerValue is int bits
                        ? BitConverter.Int32BitsToSingle(bits)
                        : constant.Value))];
                compiled = floats.Distinct().Count() == 1 ? floats[0] : $"float{floats.Count}({string.Join(", ", floats)})";
            }
            // And integers into a float variable are its bits: raw buffer dwords, or
            // the integer arithmetic fxc left in the register.
            else if (!tempAssignment.TempVariable.IsInteger && !tempAssignment.TempVariable.IsDouble
                && components.All(a => ValueTypes.IsReinterpretedAsFloat(((TempAssignmentNode)a).Value)
                    || (((TempAssignmentNode)a).Value is not ConstantNode
                        // An integer texel load reinterprets itself where a float is wanted.
                        and not ResourceLoadNode { IsIntegerTexel: true }
                        && IsIntegerValued(((TempAssignmentNode)a).Value))))
            {
                compiled = $"asfloat({compiled})";
            }
            return $"{type}{variableCompiled} = {compiled};";
        }

        if (first is TempVariableNode tempVariable)
        {
            if (InlinedVariables != null
                && components.All(c => c is TempVariableNode v && InlinedVariables.ContainsKey(v)))
            {
                return Compile(components.Select(c => InlinedVariables[(TempVariableNode)c]), promoteToVectorSize);
            }
            if (tempVariable.DeclarationIndex == null)
            {
                int index = _tempAssignmentindexCounter;
                _tempAssignmentindexCounter++;
                // Number distinct variables, not positions: a broadcast repeats one.
                List<HlslTreeNode> variables = [.. components
                    .Distinct(ReferenceEqualityComparer.Instance)
                    .Cast<HlslTreeNode>()];
                if (tempVariable.Siblings != null)
                {
                    // A struct element's lanes are numbered whole, each at its dword.
                    foreach (TempVariableNode sibling in tempVariable.Siblings)
                    {
                        _measuredNumbering?.Add((sibling, sibling.ComponentIndex, sibling.VariableSize));
                        sibling.DeclarationIndex = index;
                    }
                    variables = [];
                }
                for (int i = 0; i < variables.Count; i++)
                {
                    var component = variables[i] as TempVariableNode;
                    _measuredNumbering?.Add(
                        (component, component.ComponentIndex, component.VariableSize));
                    component.DeclarationIndex = index;
                    component.ComponentIndex = i;
                    component.VariableSize = variables.Count;
                }
            }

            // No promoteToVectorSize: `t1 * color.xyz`, not `t1.xxx * color.xyz`.
            string variableName = $"{_registers.TemporaryPrefix}{tempVariable.DeclarationIndex}";
            if (tempVariable.StructuredElementOf != null
                && _registers.NameStructuredMembers(tempVariable.StructuredElementOf, variableName, 0,
                    [.. componentsWithIndices.Select(c => c.ComponentIndex)]) is string members)
            {
                return members;
            }
            string swizzle = GetAstSourceSwizzleName(componentsWithIndices, (int)tempVariable.VariableSize);
            return $"{variableName}{swizzle}";
        }

        if (first is ConsumeNode consume)
        {
            if (consume.NamedAs == null)
            {
                throw new NotImplementedException(
                    "A Consume result was compiled before its call was named.");
            }
            return Compile(components.Select(c => (HlslTreeNode)((ConsumeNode)c).NamedAs));
        }

        if (first is DoubleBitsNode doubleBits)
        {
            // As a root it is read from the variable its asuint was hoisted into.
            if (doubleBits.NamedAs == null)
            {
                throw new NotImplementedException(
                    "A word of a double was compiled before its asuint was named.");
            }
            return Compile(components.Select(c => (HlslTreeNode)((DoubleBitsNode)c).NamedAs));
        }

        if (first is ResourceInfoNode resourceInfo)
        {
            // As a root it is read from the variable its call was hoisted into.
            if (resourceInfo.NamedAs == null)
            {
                throw new NotImplementedException(
                    "A resinfo result was compiled before its GetDimensions call was named.");
            }
            return Compile(components.Select(c => (HlslTreeNode)((ResourceInfoNode)c).NamedAs));
        }

        throw new NotImplementedException();
    }

    private const int BytesPerConstantRegister = 4 * sizeof(float);

    /// <summary>
    /// A tbuffer read with ld names the variable at that register, like a cbuffer:
    /// `ld r0, l(1, 1, 1, 1), t0` over `tbuffer P { float4 a; float4 b; }` is b.
    /// </summary>
    private bool TryCompileTextureBufferLoad(
        ResourceLoadNode resourceLoad, string swizzle, out string compiled)
    {
        compiled = null;
        ResourceDefinition buffer = _registers.ResourceDefinitions
            .Where(d => d.ShaderInputType == D3DShaderInputType.TBuffer)
            .FirstOrDefault(d => d.BindPoint
                == resourceLoad.Resource.RegisterComponentKey.RegisterKey.Number);
        if (buffer == null)
        {
            return false;
        }
        if (resourceLoad.Address.FirstOrDefault() is not ConstantNode element)
        {
            // A computed index reads an element of the buffer's array.
            return TryCompileTextureBufferArrayLoad(resourceLoad, buffer, swizzle, out compiled);
        }
        int register = element.IntegerValue ?? (int)element.Value;
        if (_registers.TextureBufferRegisterName(buffer.Name, register) is not string variable)
        {
            return false;
        }
        compiled = $"{variable}{swizzle}";
        return true;
    }

    /// <summary>
    /// A tbuffer array subscripted by the load's register address, converted to an
    /// element index relative to the array's start.
    /// </summary>
    private bool TryCompileTextureBufferArrayLoad(ResourceLoadNode resourceLoad,
        ResourceDefinition buffer, string swizzle, out string compiled)
    {
        compiled = null;
        D3D10ConstantDeclaration array = _registers.ConstantDeclarations
            .OfType<D3D10ConstantDeclaration>()
            .Where(d => d.IsTextureBuffer && d.BufferName == buffer.Name)
            .FirstOrDefault(d => d.TypeInfo.NumElements > 1);
        if (array == null)
        {
            return false;
        }
        HlslTreeNode address = resourceLoad.Address.First();
        // An array of matrices: `ld` at 3 * b + k is register (column or row) k of
        // element b, as a cbuffer's relative read is.
        if (array.TypeInfo.Rows > 1 && array.VariableOffset == 0)
        {
            int registerOffset = 0;
            if (address is AddOperation { Addend2: ConstantNode { IntegerValue: int offset } } add
                && offset >= 0 && offset < array.RegistersPerElement)
            {
                (address, registerOffset) = (add.Addend1, offset);
            }
            else if (address is AddOperation { Addend1: ConstantNode { IntegerValue: int first } } addFirst
                && first >= 0 && first < array.RegistersPerElement)
            {
                (address, registerOffset) = (addFirst.Addend2, first);
            }
            // fxc writes b * 4 + k as bfi(30, 2, b, k): b's bits above k's.
            else if (address is BitFieldInsertOperation
                {
                    Width: ConstantNode { IntegerValue: int width },
                    Offset: ConstantNode { IntegerValue: int shift },
                    Value: ConstantNode { IntegerValue: int low },
                } insert
                && shift is > 0 and < 31 && width + shift >= 32
                && 1 << shift == array.RegistersPerElement
                && low >= 0 && low < array.RegistersPerElement)
            {
                address = new MultiplyOperation(insert.Insert, new ConstantNode(array.RegistersPerElement));
                registerOffset = low;
            }
            string matrixElement = CompileRegisterIndexAsElement(address, array.RegistersPerElement);
            compiled = RegisterState.MatrixRegisterComponents(
                array.TypeInfo, $"{array.Name}[{matrixElement}]", registerOffset, swizzle);
            return true;
        }
        string index = array.RegistersPerElement > 1
            ? CompileRegisterIndexAsElement(address, array.RegistersPerElement)
            : CompileAsInteger([address]);
        int baseRegister = array.VariableOffset / BytesPerConstantRegister;
        if (baseRegister != 0)
        {
            index = $"{index} - {baseRegister / array.RegistersPerElement}";
        }
        compiled = $"{array.Name}[{index}]{swizzle}";
        return true;
    }

    /// <summary>
    /// The buffer whose struct element the nodes load whole, dword by dword in
    /// order from one address, or null. Named so, the variable is the struct:
    /// `P t0 = all[i];`, read as `t0.pos`, appended as `t0`.
    /// </summary>
    internal RegisterKey WholeStructuredElement(IList<HlslTreeNode> nodes)
    {
        if (nodes.Count == 0 || nodes[0] is not LoadStructuredNode
            { IsRaw: false, IsGroupShared: false, Inputs: [var address, _, RegisterInputNode resource] })
        {
            return null;
        }
        RegisterKey key = resource.RegisterComponentKey.RegisterKey;
        if (_registers.GetStructuredElementWords(key) != nodes.Count
            || _registers.FindStructuredBuffer(key)?.ElementType?.MemberInfo is not { Count: > 0 }
            || _registers.FindStructuredMemberRuns(key, "t", 0, [0]) == null)
        {
            return null;
        }
        for (int i = 0; i < nodes.Count; i++)
        {
            if (nodes[i] is not LoadStructuredNode
                {
                    IsRaw: false, IsGroupShared: false, IsDoubleElement: false, Status: null,
                    ByteOffset: ConstantNode or null,
                    Inputs: [var laneAddress, _, RegisterInputNode laneResource],
                } load
                || !laneResource.RegisterComponentKey.RegisterKey.Equals(key)
                || !NodeGrouper.SameResourceIndex(laneResource, resource)
                || !NodeGrouper.AreNodesEquivalent(laneAddress, address)
                || load.ElementByteOffset / 4 + laneResource.RegisterComponentKey.ComponentIndex != i)
            {
                return null;
            }
        }
        return key;
    }

    /// <summary>
    /// `float4 t0 = input.Consume();` as one declaring statement.
    /// </summary>
    private string CompileConsumeCall(List<TempAssignmentNode> assignments)
    {
        var consume = (ConsumeNode)assignments[0].Value;
        TempVariableNode variable = assignments[0].TempVariable;
        ResourceDefinition buffer = _registers.ResourceDefinitions
            .First(d => d.BindPoint == consume.Buffer.RegisterComponentKey.RegisterKey.Number
                && d.ShaderInputType == D3DShaderInputType.UavConsumeStructured);
        string width = variable.VariableSize == 1 ? "" : variable.VariableSize.ToString();
        // Declared as the element type: the struct, else the scalar type, else float.
        if (variable.StructuredElementOf != null && StructuredElementTypeName?.Invoke(buffer) is string structName)
        {
            return $"{structName} {_registers.TemporaryPrefix}{variable.DeclarationIndex} = {ResourceName(buffer.Name, consume.Buffer)}.Consume();";
        }
        string scalar = buffer.ElementType is { MemberInfo: null or { Count: 0 } }
            ? buffer.ElementType.ParameterType.ToString().ToLowerInvariant()
            : "float";
        return $"{scalar}{width} {_registers.TemporaryPrefix}{variable.DeclarationIndex} = {ResourceName(buffer.Name, consume.Buffer)}.Consume();";
    }

    /// <summary>
    /// A hoisted asuint over a double: declaration, then the call filling out
    /// parameters. Two statements.
    /// </summary>
    private string CompileDoubleBitsCall(List<TempAssignmentNode> assignments)
    {
        var bits = (DoubleBitsNode)assignments[0].Value;
        TempVariableNode variable = assignments[0].TempVariable;
        string name = $"{_registers.TemporaryPrefix}{variable.DeclarationIndex}";
        return $"uint2 {name};" + "\r\n"
            + $"asuint({Compile(bits.Value)}, {name}.x, {name}.y);";
    }

    /// <summary>
    /// A hoisted resinfo: declaration, then GetDimensions filling out parameters.
    /// Two statements.
    /// </summary>
    /// <summary>
    /// A resource's name, or an array's element picked at run time: `cascades[0]`
    /// read through an index is `cascades[layer]`, `cascades[layer + 2]` past the
    /// first element.
    /// </summary>
    /// <summary>
    /// A constant of a buffer array's element picked at run time, named as the
    /// first element's, `materials[0].color`: `materials[pick].color`.
    /// </summary>
    internal string IndexedConstantName(string compiled, RegisterInputNode input)
    {
        if (input is not IndexedResourceNode
            || input.RegisterComponentKey.RegisterKey is not D3D10RegisterKey { OperandType: OperandType.ConstantBuffer } key
            || _registers.FindConstant(key, input.RegisterComponentKey.ComponentIndex) is not
                D3D10ConstantDeclaration { ArrayName: not null, BufferName: string element }
            || RegisterState.ElementNamed(compiled, element) is not int at)
        {
            return compiled;
        }
        return compiled[..at] + ResourceName(element, input) + compiled[(at + element.Length)..];
    }

    public string ResourceName(string name, HlslTreeNode resource)
    {
        if (resource is not IndexedResourceNode indexed)
        {
            return name;
        }
        var element = System.Text.RegularExpressions.Regex.Match(name, @"^(.*)\[(\d+)\]$");
        if (!element.Success)
        {
            throw new NotSupportedException($"{name} is read by a computed index, but is not an array's element.");
        }
        bool wasAssigningToInteger = _assigningToInteger;
        bool wasReadingAsFloat = _readingAsFloat;
        _assigningToInteger = true;
        _readingAsFloat = false;
        string index;
        try
        {
            index = CompileAsInteger([indexed.Index]);
            if (indexed.IsNonUniform)
            {
                index = $"NonUniformResourceIndex({index})";
            }
        }
        finally
        {
            _assigningToInteger = wasAssigningToInteger;
            _readingAsFloat = wasReadingAsFloat;
        }
        string first = element.Groups[2].Value;
        return first == "0"
            ? $"{element.Groups[1].Value}[{index}]"
            : $"{element.Groups[1].Value}[{index} + {first}]";
    }

    private string CompileResourceInfoCall(List<TempAssignmentNode> assignments)
    {
        var info = (ResourceInfoNode)assignments[0].Value;
        TempVariableNode variable = assignments[0].TempVariable;
        RegisterKey resourceKey = info.Resource.RegisterComponentKey.RegisterKey;
        ResourceDefinition resource = info.IsBuffer
            ? _registers.GetBufferDefinition(resourceKey)
            : _registers.GetTextureDefinition(resourceKey);

        string type = info.ReturnType == D3D10ResInfoReturnType.Uint ? "uint" : "float";
        string name = $"{_registers.TemporaryPrefix}{variable.DeclarationIndex}";
        string width = variable.VariableSize == 1 ? "" : variable.VariableSize.ToString();
        string declaration = $"{type}{width} {name};";

        // A structured buffer reports count and stride; a byte address buffer its size.
        if (info.IsBuffer)
        {
            return declaration + "\r\n" + (info.ReportsStride
                ? $"{ResourceName(resource.Name, info.Resource)}.GetDimensions({name}.x, {name}.y);"
                : $"{ResourceName(resource.Name, info.Resource)}.GetDimensions({name});");
        }
        // From the resource too: a declared sample count is folded to a constant,
        // leaving no sampleinfo to go by. MS textures have no mip-level overload.
        bool isMultisampled = assignments.Any(a => ((ResourceInfoNode)a.Value).IsSampleCount)
            || resource.Dimension is ResourceDimension.Texture2Dms
                or ResourceDimension.Texture2DmsArray;
        if (isMultisampled)
        {
            // Width, height, [elements,] samples.
            return declaration + "\r\n" + (variable.VariableSize == 4
                ? $"{ResourceName(resource.Name, info.Resource)}.GetDimensions({name}.x, {name}.y, {name}.z, {name}.w);"
                : $"{ResourceName(resource.Name, info.Resource)}.GetDimensions({name}.x, {name}.y, {name}.z);");
        }
        // Mip count is always in w; depth or array size in z. The mip form is used
        // when the level is not constant 0 or a component past the no-mip form's
        // outputs is read.
        ResourceDimension? dimension = resource.Dimension;
        bool hasDepth = dimension is ResourceDimension.Texture2DArray
            or ResourceDimension.TextureCubeArray or ResourceDimension.Texture3D;
        bool is1D = dimension == ResourceDimension.Texture1D;
        int noMipComponents = is1D ? 1 : hasDepth ? 3 : 2;
        bool mipForm = !(info.MipLevel is ConstantNode zero && zero.Value == 0)
            || assignments.Any(a => ((ResourceInfoNode)a.Value).InfoComponent >= noMipComponents);
        // The mip count after the sizes, where the variable holds only those.
        bool levelsFollow = mipForm && !hasDepth && variable.VariableSize == noMipComponents + 1;
        string dimensions = !mipForm && is1D ? name
            : !mipForm && hasDepth ? $"{name}.x, {name}.y, {name}.z"
            : !mipForm ? $"{name}.x, {name}.y"
            : levelsFollow && is1D ? $"{name}.x, {name}.y"
            : levelsFollow ? $"{name}.x, {name}.y, {name}.z"
            : is1D ? $"{name}.x, {name}.w"
            : hasDepth ? $"{name}.x, {name}.y, {name}.z, {name}.w"
            : $"{name}.x, {name}.y, {name}.w";
        string call = mipForm
            ? $"{ResourceName(resource.Name, info.Resource)}.GetDimensions({Compile(info.MipLevel)}, {dimensions});"
            : $"{ResourceName(resource.Name, info.Resource)}.GetDimensions({dimensions});";
        return declaration + "\r\n" + call;
    }

    /// <summary>
    /// Recovers any()/all() from a tree of ors/ands over a vector comparison's lanes.
    /// </summary>
    private bool TryCompileAnyAll(Operation root, out string compiled)
    {
        compiled = null;
        var leaves = new List<HlslTreeNode>();
        var pending = new Stack<HlslTreeNode>();
        pending.Push(root);
        while (pending.Count != 0)
        {
            HlslTreeNode node = pending.Pop();
            if (node.GetType() == root.GetType())
            {
                pending.Push(node.Inputs[0]);
                pending.Push(node.Inputs[1]);
            }
            // A ge is a comparison too: the second round of `any(a >= b)` reads
            // the lanes of a `ge` (any_not_all).
            else if (node is ComparisonNode or GreaterEqualOperation)
            {
                leaves.Add(node);
            }
            else
            {
                return false;
            }
        }
        if (leaves.Count < 2)
        {
            return false;
        }
        // Lane order doesn't matter; component order lets the swizzle drop.
        leaves.Sort((a, b) => ComparedLaneOf(a).CompareTo(ComparedLaneOf(b)));
        for (int i = 1; i < leaves.Count; i++)
        {
            if (!_nodeGrouper.CanGroupComponents(leaves[0], leaves[i]))
            {
                return false;
            }
        }
        string intrinsic = root is LogicalAndOperation ? "all" : "any";
        compiled = $"{intrinsic}({Compile(leaves)})";
        return true;
    }

    /// <summary>
    /// What fxc tests against zero for any() and all() of a float vector:
    /// `dot(a, a)`, which is zero only if every lane is, and the product of the
    /// lanes, which is zero if any one is. `any(a)` and `all(a)`, or null.
    /// </summary>
    private string TryCompileLaneTest(HlslTreeNode tested)
    {
        if (tested is DotProductOperation dot
            && dot.X.Inputs.Count >= 2
            && NodeGrouper.AreNodesEquivalent(dot.X, dot.Y))
        {
            MarkGrouped([dot], dot.X.Inputs);
            return $"any({CompileAsFloat(dot.X.Inputs)})";
        }
        if (ProductLanes(tested) is not List<HlslTreeNode> lanes)
        {
            return null;
        }
        MarkGrouped([tested], lanes);
        return $"all({CompileAsFloat(lanes)})";
    }

    /// <summary>
    /// The lanes of one float vector a tree of multiplies takes the product of,
    /// each once, in lane order; or null.
    /// </summary>
    private List<HlslTreeNode> ProductLanes(HlslTreeNode product)
    {
        if (product is not MultiplyOperation)
        {
            return null;
        }
        var lanes = new List<HlslTreeNode>();
        var pending = new Stack<HlslTreeNode>([product]);
        while (pending.Count != 0)
        {
            HlslTreeNode node = pending.Pop();
            if (node is MultiplyOperation multiply)
            {
                pending.Push(multiply.Factor1);
                pending.Push(multiply.Factor2);
            }
            else if (node is not ConstantNode && !IsIntegerValued(node))
            {
                lanes.Add(node);
            }
            else
            {
                return null;
            }
        }
        // A lane of an operation (saturate(c).x) says its component through its
        // operand, as the grouper reads it.
        int LaneIndex(HlslTreeNode lane) => lane is IHasComponentIndex indexed ? indexed.ComponentIndex
            : lane.Inputs.FirstOrDefault(i => i is IHasComponentIndex) is IHasComponentIndex inner ? inner.ComponentIndex
            : -1;
        if (lanes.Count < 2 || lanes.Any(lane => LaneIndex(lane) < 0))
        {
            return null;
        }
        lanes.Sort((a, b) => LaneIndex(a).CompareTo(LaneIndex(b)));
        if (lanes.Select(LaneIndex).Distinct().Count() != lanes.Count
            || lanes.Skip(1).Any(lane => !_nodeGrouper.CanGroupComponents(lanes[0], lane)))
        {
            return null;
        }
        return lanes;
    }

    /// <summary>A value that cannot be negative: saturate, abs, max(x, 0).</summary>
    private static bool IsNonNegative(HlslTreeNode node)
    {
        return node is SaturateOperation or AbsoluteOperation
            || (node is MaximumOperation maximum
                && (maximum.Value1 is ConstantNode { Value: 0 } || maximum.Value2 is ConstantNode { Value: 0 }));
    }

    /// <summary>
    /// ps_3_0 cmp v, 1, 0 is `v >= 0 ? 1 : 0`, which is step(0, v). A cmp printed
    /// as a predicate never gets here: CompilePredicate writes its test.
    /// A tested difference is its two sides, `step(b, a)` for `a - b`: fxc
    /// compiles a step at full precision whatever its operands, but a written
    /// `a - b` of halves as an add_pp (see <see cref="HalfDifferenceCondition"/>).
    /// </summary>
    private string TryCompileStep(List<HlslTreeNode> components)
    {
        if (!components.All(c => c is CompareOperation select
            && ConstantMatcher.IsOne(select.GreaterEqualValue)
            && ConstantMatcher.IsZero(select.LessValue)))
        {
            return null;
        }
        List<HlslTreeNode> tested = [.. components.Select(c => c.Inputs[0])];
        if (tested.All(t => t is SubtractOperation))
        {
            string edge = Compile(tested.Select(t => ((SubtractOperation)t).Subtrahend), components.Count);
            string value = Compile(tested.Select(t => ((SubtractOperation)t).Minuend), components.Count);
            return $"step({Unbracketed(edge)}, {Unbracketed(value)})";
        }
        return $"step(0, {Unbracketed(Compile(tested))})";
    }

    // An argument among commas needs no brackets of its own.
    private static string Unbracketed(string text) => IsBracketed(text) ? text[1..^1] : text;

    /// <summary>
    /// any() and all() as shader model 3 selects on them, with cmp, which tests
    /// `-dot(v, v) >= 0`, that v is all zero. For any(a), v is a; for all(a) it is
    /// the lanes of a that are zero, `-a * a >= 0 ? 1 : 0`, so the test is that
    /// none is: `all(a) ? x : y`, where any(a) swaps the branches.
    /// </summary>
    private string TryCompileLaneSelect(List<HlslTreeNode> components)
    {
        // Lanes that cannot be negative have a product that is zero exactly where
        // it is not positive, and fxc tests all() of them as `-product >= 0`.
        if (components[0] is CompareOperation { Value: NegateOperation { Value: MultiplyOperation product } }
            && components.All(c => c is CompareOperation { Value: NegateOperation { Value: var laneProduct } }
                && ReferenceEquals(laneProduct, product))
            && ProductLanes(product) is List<HlslTreeNode> nonNegative
            && nonNegative.All(IsNonNegative))
        {
            MarkGrouped([.. components.Select(c => c.Inputs[0])], nonNegative);
            string allSet = $"all({CompileAsFloat(nonNegative)})";
            return $"{allSet} ? {Compile(components.Select(c => c.Inputs[2]), components.Count)} : "
                + Compile(components.Select(c => c.Inputs[1]), components.Count);
        }
        if (components[0] is not CompareOperation first
            || first.Value is not NegateOperation { Value: DotProductOperation dot }
            || dot.X.Inputs.Count < 2
            || !NodeGrouper.AreNodesEquivalent(dot.X, dot.Y)
            || !components.All(c => c is CompareOperation select
                && select.Value is NegateOperation { Value: DotProductOperation laneDot }
                && ReferenceEquals(laneDot, dot)))
        {
            return null;
        }
        List<HlslTreeNode> zeroOf = [.. dot.X.Inputs.Select(ZeroTestedLane)];
        bool isAll = zeroOf.All(lane => lane != null);
        List<HlslTreeNode> tested = isAll ? zeroOf : [.. dot.X.Inputs];
        MarkGrouped([.. components.Select(c => c.Inputs[0])], tested);
        string test = $"{(isAll ? "all" : "any")}({CompileAsFloat(tested)})";
        var whenAll = Compile(components.Select(c => c.Inputs[isAll ? 1 : 2]), components.Count);
        var otherwise = Compile(components.Select(c => c.Inputs[isAll ? 2 : 1]), components.Count);
        return $"{test} ? {whenAll} : {otherwise}";
    }

    /// <summary>x, if the node is `-x * x >= 0 ? 1 : 0`, 1 where x is zero.</summary>
    private static HlslTreeNode ZeroTestedLane(HlslTreeNode node)
    {
        if (node is not CompareOperation
            {
                GreaterEqualValue: ConstantNode { Value: 1 },
                LessValue: ConstantNode { Value: 0 },
            } select)
        {
            return null;
        }
        (HlslTreeNode a, HlslTreeNode b) = select.Value switch
        {
            NegateOperation { Value: MultiplyOperation square } => (square.Factor1, square.Factor2),
            MultiplyOperation { Factor1: NegateOperation negated } square => (negated.Value, square.Factor2),
            MultiplyOperation { Factor2: NegateOperation negated } square => (square.Factor1, negated.Value),
            _ => (null, null),
        };
        return a != null && NodeGrouper.AreNodesEquivalent(a, b) ? a : null;
    }

    // The lane of a comparison: of its first operand reading one, else its second.
    private static int ComparedLaneOf(HlslTreeNode comparison)
    {
        return comparison.Inputs[0] is IHasComponentIndex left ? left.ComponentIndex
            : comparison.Inputs[1] is IHasComponentIndex right ? right.ComponentIndex
            : 0;
    }

    private static bool IsBoolSide(HlslTreeNode node) => node
        is ComparisonNode
        or TempVariableNode { IsBool: true }
        or TempAssignmentNode { TempVariable.IsBool: true };

    private string CompileComparison(List<HlslTreeNode> components, ComparisonNode first)
    {
        // A bool tested against zero is the bool itself: `flag != 0` costs a movc.
        if (components.Count == 1
            && first.Comparison is IfComparison.NE or IfComparison.EQ
            && first.Right is ConstantNode { Value: 0 }
            && (first.Left is TempVariableNode { IsBool: true }
                || (first.Left is RegisterInputNode register
                    && (_registers.GetDeclaredType(register.RegisterComponentKey) == DeclaredType.Bool
                        || _registers.IsBoolInput(register.RegisterComponentKey)))))
        {
            string flag = Compile(first.Left);
            return first.Comparison == IfComparison.NE ? flag : $"!{flag}";
        }
        // fxc's any() and all() of a float vector, tested against zero; one test,
        // though a select reads it once per lane.
        if (components.All(c => ReferenceEquals(c, first))
            && first.Comparison is IfComparison.NE or IfComparison.EQ
            && !first.IsInteger && !first.IsBitsTest
            && first.Right is ConstantNode { Value: 0 }
            && TryCompileLaneTest(first.Left) is string laneTest)
        {
            return first.Comparison == IfComparison.NE ? laneTest : $"!{laneTest}";
        }
        // Two masks compared for equality compare as bools: `(a == b) == (c < d)`.
        // Only when both sides are comparisons, or one is a bool holding one: an
        // int holds true as 1, not the mask's -1.
        if (first.Comparison is IfComparison.EQ or IfComparison.NE
            && components.Cast<ComparisonNode>().All(
                c => IsBoolSide(c.Left) && IsBoolSide(c.Right))
            && components.Cast<ComparisonNode>().All(
                c => c.Left is ComparisonNode || c.Right is ComparisonNode))
        {
            string leftBool = Compile(components.Cast<ComparisonNode>().Select(c => c.Left));
            string rightBool = Compile(components.Cast<ComparisonNode>().Select(c => c.Right));
            if (first.Left is ComparisonNode)
            {
                leftBool = $"({leftBool})";
            }
            if (first.Right is ComparisonNode)
            {
                rightBool = $"({rightBool})";
            }
            // In canonical order, as numbers compared for equality are.
            if (CanReorder(components.Select(c => c.Inputs[0]), components.Select(c => c.Inputs[1]), products: true)
                && SortsAfter(first.Left, leftBool, first.Right, rightBool))
            {
                (leftBool, rightBool) = (rightBool, leftBool);
            }
            return $"{leftBool} {first.Comparison.ToHlslString()} {rightBool}";
        }
        // CompileOperand brackets bitwise operands: == binds tighter than &.
        // Constants in an unsigned comparison are uint, avoiding a mismatch warning.
        bool wasAssigningToUnsigned = _assigningToUnsigned;
        _assigningToUnsigned = first.IsUnsigned;
        string left;
        string right;
        try
        {
            left = CompileOperand(components.Cast<ComparisonNode>().Select(c => c.Left));
            right = CompileOperand(components.Cast<ComparisonNode>().Select(c => c.Right));
        }
        finally
        {
            _assigningToUnsigned = wasAssigningToUnsigned;
        }
        // A negative literal tested against a uint is the uint it converts to:
        // `t2 == 0xffffffff`, not `t2 == -1`.
        if (first.IsInteger && components.Count == 1)
        {
            if (IsUnsignedAlready(first.Left) && UnsignedLiteral(first.Right) is string rightLiteral)
            {
                right = rightLiteral;
            }
            else if (IsUnsignedAlready(first.Right) && UnsignedLiteral(first.Left) is string leftLiteral)
            {
                left = leftLiteral;
            }
        }
        // A float comparison of an integer variable reads its bits, as float
        // arithmetic does: `asfloat(cur) >= x`, not a conversion.
        if (!first.IsInteger && !first.IsBitsTest)
        {
            if (components.Cast<ComparisonNode>().All(c => IsIntegerVariableReadAsFloat(c.Left) || IsIntegerGroupSharedLoad(c.Left)))
            {
                left = $"asfloat({left})";
            }
            if (components.Cast<ComparisonNode>().All(c => IsIntegerVariableReadAsFloat(c.Right) || IsIntegerGroupSharedLoad(c.Right)))
            {
                right = $"asfloat({right})";
            }
        }
        // HLSL takes signedness from the operands; one unsigned side suffices. The
        // cast goes on a non-constant side (`(uint)0 <= x` draws a warning) and is
        // as wide as the comparison (X3014).
        // Neither side negative (a phase's instance), they compare alike signed.
        if (first.IsUnsigned
            && !IsUnsignedAlready(first.Left)
            && !IsUnsignedAlready(first.Right)
            && !components.Cast<ComparisonNode>().All(c => CountsUp(c.Left) && CountsUp(c.Right)))
        {
            string size = components.Count > 1 ? components.Count.ToString() : "";
            if (first.Left is not ConstantNode)
            {
                left = $"(uint{size}){left}";
            }
            else if (first.Right is not ConstantNode)
            {
                right = $"(uint{size}){right}";
            }
        }
        // And a signed one casts a uint side to int: `x < n` with n uint is ult.
        else if (first.IsInteger && !first.IsUnsigned
            && first.Comparison is not (IfComparison.EQ or IfComparison.NE))
        {
            left = SignedOperand(components.Cast<ComparisonNode>().Select(c => c.Left), left);
            right = SignedOperand(components.Cast<ComparisonNode>().Select(c => c.Right), right);
        }
        // Equality operands go in canonical order.
        if (first.Comparison is IfComparison.EQ or IfComparison.NE
            && CanReorder(components.Select(c => c.Inputs[0]), components.Select(c => c.Inputs[1]), products: true)
            && SortsAfter(first.Left, left, first.Right, right))
        {
            (left, right) = (right, left);
        }
        return $"{left} {first.Comparison.ToHlslString()} {right}";
    }

    /// <summary>
    /// Whether HLSL already reads a value as unsigned, directly or by promotion.
    /// </summary>
    /// <summary>
    /// Whether a value compiles to an int: an int variable or cast, or arithmetic
    /// over one with no uint operand (int + uint is uint).
    /// </summary>
    private bool IsSignedAlready(HlslTreeNode node)
    {
        return node switch
        {
            TempVariableNode variable => variable.IsInteger && !variable.IsUnsigned && !variable.IsBool && !variable.IsBits,
            TempAssignmentNode assignment => IsSignedAlready(assignment.TempVariable),
            ConvertOperation { TargetType: "int" } => true,
            IndexableTempLoadNode { IsIntegerElement: true } => true,
            RelativeAddressNode relative => DeclaredTypeOfVertexRead(relative) == DeclaredType.Int,
            AddOperation or SubtractOperation or MultiplyOperation
                or BitwiseAndOperation or BitwiseOrOperation or BitwiseXorOperation or ShiftLeftOperation
                => !node.Inputs.Any(IsUnsignedAlready) && node.Inputs.Any(IsSignedAlready),
            _ => false,
        };
    }

    // An operand of a signed / or % that HLSL types uint, cast to int: one uint
    // operand makes the whole operation unsigned, which reads a negative
    // dividend as a huge one.
    private string SignedOperand(IEnumerable<HlslTreeNode> operand, string compiled)
    {
        // Lanes of both kinds are joined in an int constructor: `t0 + int2(t3 %
        // 18, t4)` with t3 a uint and t4 an int is an int2 already. Assigning to
        // a uint, the constructor is a uint's.
        if (_assigningToUnsigned ? !IsUnsignedAlready(operand.First()) : !operand.All(IsUnsignedAlready))
        {
            return compiled;
        }
        int width = operand.Count();
        string value = IsBracketed(compiled) || IsPlainName(compiled) || IsCall(compiled) ? compiled : $"({compiled})";
        return $"(int{(width == 1 ? "" : width.ToString())}){value}";
    }

    /// <summary>
    /// udiv divides unsigned: with both operands typed int, HLSL would divide
    /// signed, which differs for a negative value (`(uint)mode % 3`). One uint
    /// operand makes the other one uint too, so one cast is enough: the first
    /// that is not a literal.
    /// </summary>
    private (string Dividend, string Divisor) UnsignedOperands(
        IEnumerable<HlslTreeNode> dividend, string compiledDividend,
        IEnumerable<HlslTreeNode> divisor, string compiledDivisor)
    {
        if (IsUnsignedAlready(dividend.First()) || IsUnsignedAlready(divisor.First()))
        {
            return (compiledDividend, compiledDivisor);
        }
        // Neither negative, signed and unsigned divide alike: `(i + 1) % 3` of a
        // phase's instance.
        if (dividend.All(CountsUp) && divisor.All(CountsUp))
        {
            return (compiledDividend, compiledDivisor);
        }
        if (dividend.First() is not ConstantNode)
        {
            return (UnsignedCast(dividend, compiledDividend), compiledDivisor);
        }
        if (divisor.First() is not ConstantNode)
        {
            return (compiledDividend, UnsignedCast(divisor, compiledDivisor));
        }
        return (compiledDividend, compiledDivisor);
    }

    // A phase's instance, a literal not below zero, or a sum of them.
    private static bool CountsUp(HlslTreeNode node)
    {
        return node switch
        {
            LoopCounterNode { CountsInstances: true } => true,
            ConstantNode constant => (constant.IntegerValue ?? constant.Value) >= 0,
            AddOperation add => CountsUp(add.Inputs[0]) && CountsUp(add.Inputs[1]),
            MoveOperation move => CountsUp(move.Inputs[0]),
            _ => false,
        };
    }

    private static string UnsignedCast(IEnumerable<HlslTreeNode> operand, string compiled)
    {
        int width = operand.Count();
        string value = IsBracketed(compiled) || IsPlainName(compiled) ? compiled : $"({compiled})";
        return $"(uint{(width == 1 ? "" : width.ToString())}){value}";
    }

    // `n`, `t2.xy`, `s[i + 1].x`: nothing a cast in front could split.
    private static bool IsPlainName(string text)
    {
        return System.Text.RegularExpressions.Regex.IsMatch(text, @"^[A-Za-z_]\w*(\.\w+|\[[^\[\]]*\])*$");
    }

    // Whether the value's text is uint without a cast: `id.x & 255` of a uint input.
    public bool IsUnsignedText(HlslTreeNode node) => IsUnsignedAlready(node);

    private bool IsUnsignedAlready(HlslTreeNode node)
    {
        switch (node)
        {
            case ConvertOperation { TargetType: "uint" }:
            case ShiftRightOperation { IsUnsigned: true }:
            case MinimumOperation { IsUnsigned: true }:
            case MaximumOperation { IsUnsigned: true }:
            case ClampOperation { IsUnsigned: true }:
            case TempVariableNode { IsUnsigned: true }:
            case TempAssignmentNode { TempVariable.IsUnsigned: true }:
                return true;
            case RegisterInputNode register:
                return IsUnsignedRegister(register);
            // `visible[i][j]` of a uint4 array: no `(uint)` before it.
            case RelativeAddressNode relative:
                return _registers.GetDeclaredType(relative.RegisterComponentKey) == DeclaredType.Uint;
            case VectorComponentNode select:
                return select.Vector.Inputs.All(IsUnsignedAlready);
            // HLSL's bit functions return a uint, firstbithigh its argument's type:
            // `int lo = firstbitlow(m)` converts by itof, `(float)(int)firstbitlow(m)`,
            // or no bit found is 4294967296, not -1.
            case BitCountOperation or ReverseBitsOperation or FirstBitLowOperation:
                return true;
            case FirstBitHighOperation high:
                return IsUnsignedAlready(high.Inputs[0]);
            // A uint buffer element: `x / (int)s[i]` is signed only through the cast.
            // A read of groupshared memory declared uint.
            case LoadStructuredNode { Inputs: [_, _, RegisterInputNode
                {
                    RegisterComponentKey.RegisterKey: D3D10RegisterKey { OperandType: OperandType.ThreadGroupSharedMemory } shared,
                }, ..] }
                when _registers.ThreadGroupSharedTypes.TryGetValue(shared.Number, out string sharedType)
                    && sharedType == "uint":
                return true;
            case LoadStructuredNode { IsUnsignedElement: true }:
            case ConsumeNode { IsUnsignedElement: true }:
            case ResourceLoadNode { IsUnsignedTexel: true }:
                return true;
            // udiv's halves are compiled with a uint operand (UnsignedOperands casts
            // one where neither is), so `i % 18` is a uint: `base.x + i % 18` adds
            // unsigned, and a signed clamp of it needs its cast.
            case ModuloOperation { IsSigned: false } or DivisionOperation { IsSigned: false, ConsumesInteger: true }:
                return node.Inputs.Any(input => input is not ConstantNode);
            // The branches, not the condition.
            case MoveConditionalOperation select:
                return IsUnsignedAlready(select.Inputs[1]) || IsUnsignedAlready(select.Inputs[2]);
            // Written as shifts, masks and an or of the field and the value.
            case BitFieldInsertOperation insert:
                return IsUnsignedAlready(insert.Insert) || IsUnsignedAlready(insert.Inputs[3]);
            // Operations that promote to unsigned.
            case AddOperation or SubtractOperation or MultiplyOperation
                or ShiftLeftOperation or MinimumOperation or MaximumOperation or ClampOperation
                or BitwiseAndOperation or BitwiseOrOperation or BitwiseXorOperation
                or BitwiseNotOperation or MoveOperation:
                return node.Inputs.Any(IsUnsignedAlready);
            default:
                return false;
        }
    }

    private bool IsUnsignedRegister(RegisterInputNode register)
    {
        return _registers.GetDeclaredType(register.RegisterComponentKey) == DeclaredType.Uint;
    }

    /// <param name="componentBase">
    /// The register component the variable starts at: a float3 at .yzw is eyePos.xyz.
    /// </param>
    private static string GetAstSourceSwizzleName(IEnumerable<IHasComponentIndex> inputs,
        int registerSize, 
        int promoteToVectorSize = PromoteToAnyVectorSize,
        int componentBase = 0,
        int componentsPerElement = 1)
    {
        if (registerSize == 1 || registerSize > 4)
        {
            // A scalar can still be spread to the requested width: `sigma.xx`.
            return promoteToVectorSize is > 1 and <= 4 && registerSize == 1
                ? "." + new string('x', promoteToVectorSize)
                : "";
        }

        string swizzleName = "";
        foreach (int swizzle in inputs.Select(
            i => (i.ComponentIndex - componentBase) / componentsPerElement))
        {
            swizzleName += "xyzw"[swizzle];
        }
        if (promoteToVectorSize != PromoteToAnyVectorSize)
        {
            swizzleName = swizzleName.Substring(0, promoteToVectorSize);
        }

        if (swizzleName.Equals("xyzw".Substring(0, registerSize)))
        {
            return "";
        }

        if (promoteToVectorSize == PromoteToAnyVectorSize && swizzleName.Distinct().Count() == 1)
        {
            return "." + swizzleName.First();
        }

        return "." + swizzleName;
    }
}
