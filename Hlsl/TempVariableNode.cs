using HlslDecompiler.DirectXShaderModel;

namespace HlslDecompiler.Hlsl;

public class TempVariableNode : HlslTreeNode, IHasComponentIndex
{
    public int? DeclarationIndex { get; set; }
    public int ComponentIndex { get; set; }
    public int? VariableSize { get; set; }

    public bool IsInteger { get; set; }

    // The instructions whose values are assigned to it (0 for none's), so a
    // register's lanes written apart can be told from one instruction's.
    public System.Collections.Generic.HashSet<int> WritingInstructions { get; } = [];

    // HLSL takes signedness of `<` and `>>` from the operand type, so values used
    // only unsigned are declared uint.
    public bool IsUnsigned { get; set; }

    public string IntegerTypeName => IsUnsigned ? "uint" : "int";

    // A float's bits: float readers reinterpret rather than convert.
    public bool IsBits { get; set; }

    public bool IsDouble { get; set; }

    // Every write is a D3D9 `_pp` result.
    public bool IsHalf { get; set; }

    // Holds only comparisons read only by conditions. An int would normalise the
    // mask to 0 or 1, an extra `and`. Affects only the declaration; IsInteger still
    // decides the casts.
    public bool IsBool { get; set; }

    // A D3D9 loop counter: whole numbers in a float register, declared int as the
    // source had it. Affects only the declaration; readers convert implicitly.
    public bool IsCounter { get; set; }

    // Assigned by [precise] instructions: declared precise, so fxc keeps the
    // operations as they are (no mul/add fused into a mad).
    public bool IsPrecise { get; set; }

    public string Qualifier => IsPrecise ? "precise " : "";

    // Holds a whole struct element, as Consume() returns one.
    public RegisterKey StructuredElementOf { get; set; }

    // A struct element's lanes, by dword, numbered as one variable when the first
    // is compiled: the element can span registers the finalizer named apart.
    public TempVariableNode[] Siblings { get; set; }

    // Holds a blend of matrices: declared as the matrix type, `float4x3`.
    public string MatrixTypeName { get; set; }

    // Declared at the minimum precision its writes had (as HlslTreeNode.MinPrecision),
    // zero for full.
    public int DeclaredMinPrecision { get; set; }

    public string TypeName => MatrixTypeName ?? (IsBool
        ? "bool"
        : IsInteger
        ? MinPrecisionIntegerTypeName ?? IntegerTypeName
        : IsCounter ? "int"
        : IsDouble ? "double" : IsHalf ? "half" : MinPrecisionFloatTypeName ?? "float");

    private string MinPrecisionFloatTypeName => DeclaredMinPrecision switch
    {
        1 => "min16float",
        2 => "min10float",
        _ => null,
    };

    private string MinPrecisionIntegerTypeName => DeclaredMinPrecision switch
    {
        4 or 5 => IsUnsigned ? "min16uint" : "min16int",
        _ => null,
    };

    public override string ToString()
    {
        string index = DeclarationIndex?.ToString() ?? string.Empty;
        return $"t{index}.{"xyzw"[ComponentIndex]}";
    }
}
