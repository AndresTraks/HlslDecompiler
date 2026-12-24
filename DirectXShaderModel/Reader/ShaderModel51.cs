using System;
using System.Collections.Generic;
using System.Linq;

namespace HlslDecompiler.DirectXShaderModel;

/// <summary>
/// Shader model 5.1 names a resource by a range: an ID and the registers it binds,
/// `dcl_resource_texture2d T0[3:3], space=0`, read as `T0[3]`, the ID first and the
/// absolute register after it. The ID is dropped, from declarations the upper bound
/// and the space too (the binding records keep the space), and the rest reads the
/// shader as 5.0's. A range of several registers is declared once per register, as
/// 5.0 declares an array's elements; element is which one. A range read by a
/// computed index is an array 5.0 has no form for. An unbounded range,
/// `T0[0:*]`, is declared through the elements read at a fixed index.
/// </summary>
internal sealed class ShaderModel51
{
    // A binding's range: register class (b, t, s, u), ID, space and registers.
    public sealed record Range(char Class, int Id, int Space, int BindPoint, int BindCount);

    // Shifts of a range's registers, by class and ID.
    private readonly Dictionary<(char, int), int> _shifts;

    public ShaderModel51(Dictionary<(char, int), int> shifts,
        Dictionary<(char, int), int> unboundedLengths = null)
    {
        _shifts = shifts;
        _unboundedLengths = unboundedLengths ?? [];
    }

    /// <summary>
    /// An unbounded range, `Texture2D maps[] : register(t0, space1)`, has no last
    /// register to declare it through: it is declared through the last element the
    /// shader reads at a fixed index, at least the first. Those are known only once
    /// the shader is read, so a shader reading such elements is read again.
    /// </summary>
    private readonly Dictionary<(char, int), int> _unboundedLengths;

    // Each unbounded range's first register, by class and ID, as declared.
    private readonly Dictionary<(char, int), uint> _unboundedLower = [];

    // The elements read so far, by class and ID: through the last one read at a
    // fixed index.
    public Dictionary<(char, int), int> UnboundedLengthsRead { get; } = [];

    // The unbounded ranges read, by class and their first register as the
    // decompiler knows it: how many elements are declared.
    public Dictionary<(char, int), int> UnboundedElements { get; } = [];

    // The registers an unbounded range is given when ranges are moved apart.
    public const int UnboundedSpan = 1 << 16;

    private static int Span(Range range) => range.BindCount == 0 ? UnboundedSpan : range.BindCount;

    public static char RegisterClass(D3DShaderInputType type) => type switch
    {
        D3DShaderInputType.CBuffer => 'b',
        D3DShaderInputType.Sampler => 's',
        D3DShaderInputType.TBuffer or D3DShaderInputType.Texture
            or D3DShaderInputType.Structured or D3DShaderInputType.ByteAddress => 't',
        _ => 'u',
    };

    private static char RegisterClass(OperandType type) => type switch
    {
        OperandType.ConstantBuffer => 'b',
        OperandType.Sampler => 's',
        OperandType.Resource => 't',
        _ => 'u',
    };

    /// <summary>
    /// The decompiler knows a resource by its register. Ranges of two spaces on one
    /// register are moved apart: space 0's, then each other in order, keep their
    /// registers unless an earlier one holds them; one that would overlap is moved
    /// above every register of its class.
    /// </summary>
    public static Dictionary<(char, int), int> SeparateSpaces(IList<Range> ranges)
    {
        var shifts = new Dictionary<(char, int), int>();
        foreach (var byClass in ranges.Where(r => r.BindCount <= MaxRangeLength)
            .GroupBy(r => r.Class))
        {
            int free = byClass.Max(r => r.BindPoint + Span(r));
            var placed = new List<(int Start, int End)>();
            foreach (Range range in byClass.OrderBy(r => r.Space).ThenBy(r => r.BindPoint))
            {
                int start = range.BindPoint;
                int end = start + Span(range);
                if (placed.Any(p => p.Start < end && start < p.End))
                {
                    shifts[(range.Class, range.Id)] = free - start;
                    start = free;
                    end = free + Span(range);
                    free = end;
                }
                placed.Add((start, end));
            }
        }
        return shifts;
    }

    // The most registers a bounded range is declared over.
    private const int MaxRangeLength = 128;

    public uint[] Downlevel(D3D10Opcode opcode, uint[] tokens, int element, out int rangeLength)
    {
        rangeLength = 1;
        switch (opcode)
        {
            // The operand, then: the size and the space.
            case D3D10Opcode.DclConstantBuffer:
                return Declaration(tokens, trailing: 1, sizeIndex: true, element, out rangeLength);
            // The operand, then a return type or a stride, and the space.
            case D3D10Opcode.DclResource:
            case D3D10Opcode.DclResourceStructured:
            case D3D10Opcode.DclUnorderedAccessViewTyped:
            case D3D10Opcode.DclUnorderedAccessViewStructured:
                return Declaration(tokens, trailing: 1, sizeIndex: false, element, out rangeLength);
            // The operand, then the space.
            case D3D10Opcode.DclSampler:
            case D3D10Opcode.DclResourceRaw:
            case D3D10Opcode.DclUnorderedAccessViewRaw:
                return Declaration(tokens, trailing: 0, sizeIndex: false, element, out rangeLength);
        }
        if (opcode.IsDeclaration())
        {
            return tokens;
        }
        var output = new List<uint>(tokens.Length);
        int i = 0;
        while (i < tokens.Length)
        {
            i = CopyOperand(tokens, i, output);
        }
        return [.. output];
    }

    private static bool IsResource(OperandType type) =>
        type is OperandType.ConstantBuffer or OperandType.Resource or OperandType.Sampler
            or OperandType.UnorderedAccessView;

    // `CB0[2:2][4]`, then the size dword and the space: `cb2[4]`, the size made the
    // second index, as 5.0 writes it. Others: `T0[3:3]` to `t3`, keeping what
    // follows the operand but the space.
    private uint[] Declaration(uint[] tokens, int trailing, bool sizeIndex,
        int element, out int rangeLength)
    {
        uint token = tokens[0];
        int i = 1;
        uint? extended = null;
        if ((token & 0x80000000) != 0)
        {
            extended = tokens[i++];
        }
        if (!IsResource((OperandType)((token >> 12) & 0xFF)) || ((token >> 20) & 3) != 3
            || ((token >> 22) & 0x1FF) != 0)
        {
            throw new NotSupportedException("A shader model 5.1 resource declaration of an unexpected form.");
        }
        uint id = tokens[i];
        uint lower = tokens[i + 1];
        uint upper = tokens[i + 2];
        char registerClass = RegisterClass((OperandType)((token >> 12) & 0xFF));
        int shift = _shifts.GetValueOrDefault((registerClass, (int)id));
        i += 3;
        // A buffer array, ConstantBuffer<T> b[n], is declared per buffer as the
        // others; one without a length is not.
        if (sizeIndex && upper == uint.MaxValue)
        {
            throw new NotSupportedException("Unbounded shader model 5.1 constant buffer arrays are not supported.");
        }
        if (upper == uint.MaxValue)
        {
            _unboundedLower[(registerClass, (int)id)] = lower;
            rangeLength = _unboundedLengths.GetValueOrDefault((registerClass, (int)id), 1);
            UnboundedElements[(registerClass, (int)(lower + shift))] = rangeLength;
        }
        else if (upper < lower || upper - lower >= MaxRangeLength)
        {
            throw new NotSupportedException("Shader model 5.1 resource arrays this long are not supported.");
        }
        else
        {
            rangeLength = (int)(upper - lower + 1);
        }
        var output = new List<uint>();
        // One index, or two for a buffer's register and size; immediate either way.
        uint dimension = sizeIndex ? 2u : 1u;
        output.Add((token & ~(0x7FFu << 20)) | (dimension << 20));
        if (extended is uint ext)
        {
            output.Add(ext);
        }
        output.Add((uint)(lower + element + shift));
        if (sizeIndex)
        {
            output.Add(tokens[i++]);
        }
        for (int k = 0; k < trailing; k++)
        {
            output.Add(tokens[i++]);
        }
        // The space, last.
        return [.. output];
    }

    // Copies the operand at i, its resource ID dropped, and returns the index past it.
    private int CopyOperand(uint[] tokens, int i, List<uint> output)
    {
        uint token = tokens[i++];
        int tokenAt = output.Count;
        output.Add(token);
        if ((token & 0x80000000) != 0)
        {
            output.Add(tokens[i++]);
        }
        var type = (OperandType)((token >> 12) & 0xFF);
        if (type == OperandType.Immediate32)
        {
            var components = (D3D10OperandNumComponents)(token & 3);
            int count = components == D3D10OperandNumComponents.Operand1Component ? 1
                : components == D3D10OperandNumComponents.Operand4Component ? 4 : 0;
            for (int k = 0; k < count; k++)
            {
                output.Add(tokens[i++]);
            }
        }
        else if (type == OperandType.Immediate64
            && (D3D10OperandNumComponents)(token & 3) == D3D10OperandNumComponents.Operand4Component)
        {
            for (int k = 0; k < 4; k++)
            {
                output.Add(tokens[i++]);
            }
        }
        int dimension = (int)((token >> 20) & 3);
        bool dropFirst = IsResource(type) && dimension >= 2;
        int shift = 0;
        (char, int) rangeKey = default;
        uint representations = (token >> 22) & 0x1FF;
        for (int r = 0; r < dimension; r++)
        {
            var representation = (D3D10OperandIndexRepresentation)((token >> (22 + r * 3)) & 7);
            if (dropFirst && r == 0)
            {
                if (representation != D3D10OperandIndexRepresentation.Immediate32)
                {
                    throw new NotSupportedException("A shader model 5.1 resource ID of an unexpected form.");
                }
                rangeKey = (RegisterClass(type), (int)tokens[i]);
                shift = _shifts.GetValueOrDefault(rangeKey);
                i++;
                continue;
            }
            // An array read by a computed index, `T1[r2.x + 5]`: 5.0's operand
            // form, `t[r2.x + 5]`, which 5.0 itself never writes. Its register
            // moves with the range. `T1[r2.y + 0]` is the register alone, given
            // the immediate too: one form for the rest to read.
            if (dropFirst && r == 1 && representation == D3D10OperandIndexRepresentation.Relative)
            {
                representation = D3D10OperandIndexRepresentation.Immediate32PlusRelative;
                representations = (representations & ~(7u << 3)) | ((uint)representation << 3);
                output.Add((uint)shift);
                i = CopyOperand(tokens, i, output);
                continue;
            }
            switch (representation)
            {
                case D3D10OperandIndexRepresentation.Immediate32:
                    if (dropFirst && r == 1 && _unboundedLower.TryGetValue(rangeKey, out uint lower))
                    {
                        UnboundedLengthsRead[rangeKey] = Math.Max(
                            UnboundedLengthsRead.GetValueOrDefault(rangeKey, 1), (int)(tokens[i] - lower) + 1);
                    }
                    output.Add(dropFirst && r == 1 ? (uint)(tokens[i++] + shift) : tokens[i++]);
                    break;
                case D3D10OperandIndexRepresentation.Immediate64:
                    output.Add(tokens[i++]);
                    output.Add(tokens[i++]);
                    break;
                case D3D10OperandIndexRepresentation.Relative:
                    i = CopyOperand(tokens, i, output);
                    break;
                case D3D10OperandIndexRepresentation.Immediate32PlusRelative:
                    output.Add(dropFirst && r == 1 ? (uint)(tokens[i++] + shift) : tokens[i++]);
                    i = CopyOperand(tokens, i, output);
                    break;
                case D3D10OperandIndexRepresentation.Immediate64PlusRelative:
                    output.Add(tokens[i++]);
                    output.Add(tokens[i++]);
                    i = CopyOperand(tokens, i, output);
                    break;
                default:
                    throw new NotImplementedException(representation.ToString());
            }
        }
        if (dropFirst)
        {
            // One index fewer, the representations moved down a place.
            uint shifted = representations >> 3;
            output[tokenAt] = (token & ~(0x7FFu << 20)) | ((uint)(dimension - 1) << 20) | (shifted << 22);
        }
        return i;
    }
}
