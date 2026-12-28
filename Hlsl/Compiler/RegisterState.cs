using HlslDecompiler.DirectXShaderModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace HlslDecompiler.Hlsl;

public sealed class RegisterState
{

    public ICollection<ConstantRegister> ConstantDefinitions = [];
    public IList<ConstantRegister> ImmediateConstantBuffer { get; } = [];

    // Base row -> read count. fxc lays literal arrays end to end, so `icb[r0.x + 3]`
    // reads the array starting at row 3. Counted because reads can be undeclared.
    private readonly SortedDictionary<int, int> _immediateConstantBufferBases = [];

    // (Base row, column): the columns the bytecode's reads at a base take. Kept
    // when a read is taken apart: the instruction writer still reads the rows.
    private readonly HashSet<(int Base, int Column)> _immediateConstantBufferColumns = [];

    public void DeclareImmediateConstantBufferRead(int baseRow, int column)
    {
        _immediateConstantBufferBases.TryGetValue(baseRow, out int reads);
        _immediateConstantBufferBases[baseRow] = reads + 1;
        _immediateConstantBufferColumns.Add((baseRow, column));
    }

    /// <summary>For a read rewritten into something that no longer names the buffer.</summary>
    public void UndeclareImmediateConstantBufferRead(int baseRow)
    {
        if (_immediateConstantBufferBases.TryGetValue(baseRow, out int reads) && reads > 1)
        {
            _immediateConstantBufferBases[baseRow] = reads - 1;
        }
        else
        {
            _immediateConstantBufferBases.Remove(baseRow);
        }
    }

    public bool IsImmediateConstantBufferRead => _immediateConstantBufferBases.Count != 0;

    /// <summary>Whether a struct table is declared as one; off, its rows are read.</summary>
    public bool DeclaresImmediateConstantBufferStruct { get; set; } = true;

    // What each relative read's index scales by; null for an unscaled one.
    private readonly List<int?> _immediateConstantBufferStrides = [];

    public void RecordImmediateConstantBufferStride(int? stride)
    {
        _immediateConstantBufferStrides.Add(stride);
    }

    /// <summary>
    /// The immediate constant buffer as an array of structs, where fxc laid one out:
    /// a member per row from .x, an element every Members rows, and every read
    /// `icb[i * Members + k]`, member k of element i. A member is as wide as the
    /// widest of its rows or reads, and an integer where any of its values would be
    /// a denormal or no finite float. Null where the buffer is no such table.
    /// </summary>
    public ImmediateConstantBufferStruct GetImmediateConstantBufferStruct()
    {
        if (!DeclaresImmediateConstantBufferStruct
            || _immediateConstantBufferStrides.Count == 0
            || _immediateConstantBufferStrides.Any(stride => stride == null)
            || _immediateConstantBufferStrides.Distinct().Count() != 1)
        {
            return null;
        }
        int members = _immediateConstantBufferStrides[0].Value;
        int rows = ImmediateConstantBuffer.Count;
        if (members < 2 || rows % members != 0 || rows == members
            || _immediateConstantBufferBases.Keys.Any(row => row < 0 || row >= members))
        {
            return null;
        }
        int[] widths = new int[members];
        bool[] integers = new bool[members];
        for (int member = 0; member < members; member++)
        {
            int width = _immediateConstantBufferColumns
                .Where(read => read.Base == member)
                .Select(read => read.Column + 1)
                .DefaultIfEmpty(1)
                .Max();
            for (int row = member; row < rows; row += members)
            {
                float[] value = ImmediateConstantBuffer[row].Value;
                for (int lane = 0; lane < 4; lane++)
                {
                    if (value[lane] != 0 || float.IsNegative(value[lane]))
                    {
                        width = Math.Max(width, lane + 1);
                    }
                }
            }
            widths[member] = width;
            for (int row = member; row < rows; row += members)
            {
                integers[member] |= ImmediateConstantBuffer[row].Value.Take(width)
                    .Any(value => float.IsSubnormal(value) || !float.IsFinite(value));
            }
        }
        return new ImmediateConstantBufferStruct(members, rows / members, widths, integers);
    }

    /// <summary>
    /// A hull shader's phases share one immediate constant buffer, declared once
    /// from one phase: each takes the other's reads, so both split it into the same
    /// arrays and name them alike.
    /// </summary>
    public static void ShareImmediateConstantBufferReads(RegisterState a, RegisterState b)
    {
        foreach ((RegisterState to, RegisterState from) in new[] { (a, b), (b, a) })
        {
            foreach ((int baseRow, int reads) in from._immediateConstantBufferBases.ToList())
            {
                to._immediateConstantBufferBases.TryGetValue(baseRow, out int own);
                to._immediateConstantBufferBases[baseRow] = Math.Max(own, reads);
            }
            to._immediateConstantBufferColumns.UnionWith(from._immediateConstantBufferColumns);
            to._isImmediateConstantBufferStrided |= from._isImmediateConstantBufferStrided;
            to._immediateConstantBufferStrides.AddRange(from._immediateConstantBufferStrides);
        }
    }

    /// <summary>
    /// An integer table: small integers are denormal floats, which fxc flushes in a
    /// float literal (so does NaN or infinity have no literal). Declared int4 then:
    /// signed, as negative entries need, and a utof says (uint). Per array.
    /// </summary>
    public bool ImmediateConstantBufferHoldsBits(int row)
    {
        // The array starting last at or before the row: an earlier one may run on
        // over it (see RunsToEnd).
        foreach ((_, int start, int length) in ImmediateConstantBufferArrays().Reverse())
        {
            if (row >= start && row < start + length)
            {
                return ImmediateConstantBuffer.Skip(start).Take(length)
                    .Any(r => r.Value.Any(value => float.IsSubnormal(value) || !float.IsFinite(value)));
            }
        }
        return false;
    }

    public bool IsImmediateConstantBufferIdentity(int baseRow, int width)
    {
        if (baseRow < 0 || baseRow + width > ImmediateConstantBuffer.Count)
        {
            return false;
        }
        for (int row = 0; row < width; row++)
        {
            for (int component = 0; component < width; component++)
            {
                if (ImmediateConstantBuffer[baseRow + row][component] != (row == component ? 1 : 0))
                {
                    return false;
                }
            }
        }
        return true;
    }

    /// <summary>
    /// Whether the table at the base row is what fxc makes of `v[i]` over a vector
    /// of the width: identity rows in those lanes, and any rows after them zero
    /// there. Identity rows with others after them are a table of weights, which an
    /// index past the identity reads, so `dot(v, t[i])` is not `v[i]`.
    /// </summary>
    public bool IsImmediateConstantBufferSubscriptTable(int baseRow, int width)
    {
        int length = ImmediateConstantBufferArrays()
            .Where(array => array.Start == baseRow).Select(array => array.Length).DefaultIfEmpty(0).First();
        if (!IsImmediateConstantBufferIdentity(baseRow, width) || length < width)
        {
            return false;
        }
        for (int row = width; row < length; row++)
        {
            for (int component = 0; component < width; component++)
            {
                if (ImmediateConstantBuffer[baseRow + row][component] != 0)
                {
                    return false;
                }
            }
        }
        return true;
    }

    /// <summary>One literal array per base row, each running to the next.</summary>
    public IEnumerable<(string Name, int Start, int Length)> ImmediateConstantBufferArrays()
    {
        List<int> bases = ImmediateConstantBufferStarts();
        for (int i = 0; i < bases.Count; i++)
        {
            int end = i + 1 < bases.Count && !RunsToEnd(bases, i) ? bases[i + 1] : ImmediateConstantBuffer.Count;
            yield return (ImmediateConstantBufferName(bases[i]), bases[i], end - bases[i]);
        }
    }

    // A read whose index is scaled (`icb[r0.x * 4 + 1]`) strides over rows: the
    // immediates are fields of one array of structs, not separate arrays.
    private bool _isImmediateConstantBufferStrided;

    public void MarkImmediateConstantBufferStrided()
    {
        _isImmediateConstantBufferStrided = true;
    }

    /// <summary>The row the array read at this base starts at.</summary>
    public int ImmediateConstantBufferArrayStart(int baseRow)
    {
        return ImmediateConstantBufferStarts().LastOrDefault(start => start <= baseRow);
    }

    /// <summary>
    /// The start of the array a read at this base reads, its index adding
    /// <paramref name="addend"/>: the array that far on where one starts there
    /// (`icb[r0.y + 0]`, r0.y = i + 64, reads the array at 64), else the one the
    /// base lies in.
    /// </summary>
    public int ImmediateConstantBufferReadStart(int baseRow, int addend)
    {
        int start = ImmediateConstantBufferArrayStart(baseRow);
        return addend > 0 && baseRow + addend != start
            && ImmediateConstantBufferStarts().Contains(baseRow + addend)
            ? baseRow + addend
            : start;
    }

    public string ImmediateConstantBufferName(int baseRow)
    {
        List<int> bases = ImmediateConstantBufferStarts();
        string name = LocalNamePrefix + "icb";
        return bases.Count <= 1 ? name : name + Math.Max(bases.IndexOf(baseRow), 0);
    }

    private List<int> ImmediateConstantBufferStarts()
    {
        List<int> bases = _isImmediateConstantBufferStrided
            ? []
            : [.. _immediateConstantBufferBases.Keys.Where(b => b >= 0 && b < ImmediateConstantBuffer.Count)];
        // Reads at neighbouring rows make no one-row arrays, which nothing indexes:
        // they are windows into one table (`icb[r0.x + 1]` .. `icb[r0.x + 8]`, an
        // unrolled `table[i + k]`), read at an offset.
        if (bases.Zip(bases.Skip(1)).Any(pair => pair.Second - pair.First == 1))
        {
            bases = [];
        }
        // Rows before the first read are still declared, keeping later bases in place.
        if (bases.Count == 0 || bases[0] != 0)
        {
            bases.Insert(0, 0);
        }
        return bases;
    }

    /// <summary>
    /// fxc packs tables side by side in columns as well as end to end: one in .zw
    /// of rows 0-127 beside another in .x from row 64. Data from a start on in a
    /// column no read from there on takes belongs to an earlier table, which runs
    /// past that start: the array before it is declared to the buffer's end,
    /// overlapping the next, so the reads keep their constant offsets.
    /// </summary>
    private bool RunsToEnd(List<int> bases, int index)
    {
        if (index + 1 >= bases.Count)
        {
            return false;
        }
        int start = bases[index + 1];
        var laterColumns = new HashSet<int>(_immediateConstantBufferColumns
            .Where(k => k.Base >= start)
            .Select(k => k.Column));
        // Only a column an earlier read takes: a float4(r, g, b, 1) read as .xyz
        // leaves its w unread, and it belongs to no one.
        var earlierColumns = new HashSet<int>(_immediateConstantBufferColumns
            .Where(k => k.Base < start)
            .Select(k => k.Column));
        return Enumerable.Range(start, ImmediateConstantBuffer.Count - start)
            .Any(row => Enumerable.Range(0, 4).Any(column => !laterColumns.Contains(column)
                && earlierColumns.Contains(column)
                && BitConverter.SingleToInt32Bits(ImmediateConstantBuffer[row][column]) != 0));
    }
    private readonly HashSet<int> _indexedConstants = [];
    private List<ConstantArray> _constantArrays;

    private string _localNamePrefix = "";

    /// <summary>
    /// Prefix for made-up global names (icb, c4, g0), so two functions of one effect
    /// do not redefine each other's.
    /// </summary>
    public string LocalNamePrefix
    {
        get => _localNamePrefix;
        set
        {
            _localNamePrefix = value;
            _constantArrays = null;
        }
    }
    public ICollection<ConstantIntRegister> ConstantIntDefinitions = [];
    public ICollection<ConstantDeclaration> ConstantDeclarations { get; } = [];
    public ICollection<ResourceDefinition> ResourceDefinitions { get; } = [];

    /// <summary>
    /// Typed UAVs written by interlocked ops; their element is a scalar whatever
    /// the declaration says.
    /// </summary>
    private readonly HashSet<ResourceDefinition> _atomicViews = [];

    public ResourceDefinition FindStructuredBuffer(RegisterKey resourceKey)
    {
        // Match the register kind too: groupshared g0 and structured t0 share a number.
        D3DShaderInputType[] inputTypes = (resourceKey as D3D10RegisterKey)?.OperandType switch
        {
            OperandType.Resource => [D3DShaderInputType.Structured],
            OperandType.UnorderedAccessView =>
            [
                D3DShaderInputType.UavRWStructured,
                D3DShaderInputType.UavRWStucturedWithCounter,
                D3DShaderInputType.UavAppendStructured,
                D3DShaderInputType.UavConsumeStructured,
            ],
            _ => [],
        };
        return ResourceDefinitions.FirstOrDefault(r =>
            inputTypes.Contains(r.ShaderInputType) && r.BindPoint == resourceKey.Number);
    }

    /// <summary>
    /// A (RW)ByteAddressBuffer. Atomics don't encode this in the opcode, unlike stores.
    /// </summary>
    public bool IsRawResource(RegisterKey resourceKey)
    {
        D3DShaderInputType rawType = (resourceKey as D3D10RegisterKey)?.OperandType switch
        {
            OperandType.Resource => D3DShaderInputType.ByteAddress,
            OperandType.UnorderedAccessView => D3DShaderInputType.UavRWByteAddress,
            _ => (D3DShaderInputType)(-1),
        };
        return ResourceDefinitions.Any(r =>
            r.ShaderInputType == rawType && r.BindPoint == resourceKey.Number);
    }

    /// <summary>Only a structured buffer's GetDimensions also reports a stride.</summary>
    public bool IsStructuredResource(RegisterKey resourceKey)
    {
        bool isUav = resourceKey is D3D10RegisterKey { OperandType: OperandType.UnorderedAccessView };
        return ResourceDefinitions.Any(r => r.BindPoint == resourceKey.Number
            && (isUav
                ? r.ShaderInputType is D3DShaderInputType.UavRWStructured
                    or D3DShaderInputType.UavRWStucturedWithCounter
                    or D3DShaderInputType.UavAppendStructured
                    or D3DShaderInputType.UavConsumeStructured
                : r.ShaderInputType is D3DShaderInputType.Structured));
    }

    /// <summary>A typed buffer binds as a texture, so Texture is included.</summary>
    public ResourceDefinition GetBufferDefinition(RegisterKey registerKey)
    {
        bool isUav = registerKey is D3D10RegisterKey { OperandType: OperandType.UnorderedAccessView };
        return ResourceDefinitions.FirstOrDefault(d => d.BindPoint == registerKey.Number
            && (isUav
                ? d.ShaderInputType is D3DShaderInputType.UavRWTyped
                    or D3DShaderInputType.UavRWStructured
                    or D3DShaderInputType.UavRWByteAddress
                    or D3DShaderInputType.UavRWStucturedWithCounter
                    or D3DShaderInputType.UavAppendStructured
                    or D3DShaderInputType.UavConsumeStructured
                : d.ShaderInputType is D3DShaderInputType.Texture
                    or D3DShaderInputType.Structured
                    or D3DShaderInputType.ByteAddress));
    }

    /// <summary>
    /// Names the struct members a load or store reaches; one load can span several,
    /// giving a constructor. Null where the element is not a struct.
    /// </summary>
    public string NameStructuredMembers(
        RegisterKey resourceKey, string element, int byteOffset, IList<int> components)
    {
        IList<ShaderStructMemberInfo> members = FindStructuredBuffer(resourceKey)?.ElementType?.MemberInfo;
        if (members == null || members.Count == 0 || components.Count == 0)
        {
            return null;
        }

        IList<(string Name, int[] Values)> runs =
            FindStructuredMemberRuns(resourceKey, element, byteOffset, components);
        if (runs == null)
        {
            return null;
        }
        List<string> named = [.. runs.Select(r => r.Name)];
        // A float constructor would round double members, and convert integer ones.
        List<int> addresses = [.. components.Select(c => byteOffset + c * 4)];
        // Double only for double members: an element holding a double elsewhere
        // still has float and integer members.
        string constructor = GetStructuredComponentsPerElement(resourceKey) == 2
                && addresses.All(a => FindStructuredTypeAt(resourceKey, a) is var (type, _)
                    && type.ParameterType == ParameterType.Double)
            ? "double"
            : addresses.All(a => IsIntegerStructuredMember(resourceKey, a) == true)
                ? addresses.All(a => IsUnsignedStructuredMember(resourceKey, a) == true) ? "uint" : "int"
                : "float";
        return named.Count == 1
            ? named[0]
            : $"{constructor}{components.Count}({string.Join(", ", named)})";
    }

    /// <summary>
    /// A groupshared store reaching more than one of its element's members
    /// (`store_structured g0.xyz, i, l(12)` into m0.w and m4.xy); null otherwise.
    /// </summary>
    private IList<(string Name, int[] Values)> ThreadGroupSharedMemberRuns(
        RegisterKey resourceKey, string element, int byteOffset, IList<int> components)
    {
        if (resourceKey is not D3D10RegisterKey { OperandType: OperandType.ThreadGroupSharedMemory }
            || RawThreadGroupSharedMemory.Contains(resourceKey.Number)
            || DwordAddressedThreadGroupSharedMemory.Contains(resourceKey.Number)
            || !ThreadGroupSharedMemory.TryGetValue(resourceKey.Number, out (int Stride, int Elements) shared)
            || shared.Stride <= 16
            || components.Count == 0)
        {
            return null;
        }
        var runs = new List<(string Member, int Width, List<int> Lanes, List<int> Values)>();
        for (int i = 0; i < components.Count; i++)
        {
            if (ThreadGroupSharedMemberAt(shared.Stride, byteOffset + components[i] * 4)
                is not var (name, width, lane))
            {
                return null;
            }
            if (runs.Count != 0 && runs[^1].Member == name)
            {
                runs[^1].Lanes.Add(lane);
                runs[^1].Values.Add(i);
            }
            else
            {
                runs.Add((name, width, [lane], [i]));
            }
        }
        if (runs.Count == 1)
        {
            return null;
        }
        return [.. runs.Select(run => (
            run.Lanes.SequenceEqual(Enumerable.Range(0, run.Width))
                ? $"{element}.{run.Member}"
                : $"{element}.{run.Member}." + string.Concat(run.Lanes.Select(lane => "xyzw"[lane])),
            run.Values.ToArray()))];
    }

    /// <summary>
    /// One run per member register reached, named with its swizzle, plus the indices
    /// of the components that go there. Null where the element is not a struct.
    /// </summary>
    /// <param name="forStore">Names to assign to: `transpose(m)[1]` is no l-value,
    /// so a column of a column major matrix is its elements, `m._m01_m11`.</param>
    public IList<(string Name, int[] Values)> FindStructuredMemberRuns(
        RegisterKey resourceKey, string element, int byteOffset, IList<int> components,
        bool forStore = false)
    {
        if (ThreadGroupSharedMemberRuns(resourceKey, element, byteOffset, components) is { } sharedRuns)
        {
            return sharedRuns;
        }
        IList<ShaderStructMemberInfo> members = FindStructuredBuffer(resourceKey)?.ElementType?.MemberInfo;
        if (members == null || members.Count == 0 || components.Count == 0)
        {
            return null;
        }

        var runs = new List<(ShaderStructMemberInfo Member, string Path, int Register,
            List<int> InRegister, List<int> Values)>();
        for (int i = 0; i < components.Count; i++)
        {
            var found = FindStructuredMember(members, byteOffset + components[i] * 4, 0);
            if (found == null)
            {
                return null;
            }
            (ShaderStructMemberInfo member, string path, int memberOffset) = found.Value;
            // In values: a double takes two dwords, so d[2] is 16 bytes in.
            int bytesPerValue = member.TypeInfo.ParameterType == ParameterType.Double ? 8 : 4;
            int inMember = (byteOffset + components[i] * 4 - memberOffset) / bytesPerValue;
            // Matrix and array members span registers: split into register and
            // component (float 7 of a float4x4 is row 1's w).
            int stride = GetRegisterFloatCount(member.TypeInfo);
            int register = inMember / stride;
            int inRegister = inMember % stride;
            if (runs.Count != 0 && ReferenceEquals(runs[^1].Member, member)
                && runs[^1].Register == register)
            {
                runs[^1].InRegister.Add(inRegister);
                runs[^1].Values.Add(i);
            }
            else
            {
                runs.Add((member, path, register, [inRegister], [i]));
            }
        }

        return [.. runs.Select(run =>
        {
            ShaderTypeInfo typeInfo = run.Member.TypeInfo;
            bool isMatrix = typeInfo.Rows > 1;
            // The stored row's width, not the padded register's, so a whole row
            // gets no swizzle.
            int width = isMatrix
                ? (typeInfo.ParameterClass == ParameterClass.MatrixRows
                    ? typeInfo.Columns
                    : typeInfo.Rows)
                : typeInfo.Columns;
            // Full path here: a matrix row wraps it, `transpose(bones[i].skin)[0]`.
            string member = $"{element}.{run.Path}";
            int perElement = GetMemberRegisterCount(typeInfo);
            string one = typeInfo.NumElements > 1
                ? $"{member}[{run.Register / perElement}]"
                : member;
            if (forStore && isMatrix && typeInfo.ParameterClass != ParameterClass.MatrixRows)
            {
                int column = run.Register % perElement;
                return ($"{one}.{string.Concat(run.InRegister.Select(row => $"_m{row}{column}"))}",
                    run.Values.ToArray());
            }
            string name = isMatrix
                ? MatrixRegisterName(typeInfo, one, run.Register % perElement)
                : one;
            string swizzle = width > 1 && !(run.InRegister.Count == width
                    && run.InRegister.SequenceEqual(Enumerable.Range(0, width)))
                ? "." + string.Concat(run.InRegister.Select(c => "xyzw"[c]))
                : "";
            return (name + swizzle, run.Values.ToArray());
        })];
    }

    /// <summary>Null where the member is not an integer or nothing says.</summary>
    public bool? IsUnsignedStructuredMember(RegisterKey resourceKey, int byteAddress)
    {
        if (FindStructuredTypeAt(resourceKey, byteAddress) is not var (type, _))
        {
            return null;
        }
        return type.ParameterType.FullPrecision() switch
        {
            ParameterType.Uint or ParameterType.Bool => true,
            ParameterType.Int => false,
            _ => null,
        };
    }

    /// <summary>The dwords a structured element takes, struct padding included; 0 if unknown.</summary>
    /// <summary>A structured buffer of a scalar or vector, not of a struct or a matrix.</summary>
    public bool HasVectorStructuredElement(RegisterKey resourceKey)
    {
        return FindStructuredElementType(resourceKey) is ShaderTypeInfo type
            && (type.MemberInfo == null || type.MemberInfo.Count == 0)
            && type.ParameterClass is ParameterClass.Scalar or ParameterClass.Vector
            && type.NumElements <= 1;
    }

    public int GetStructuredElementWords(RegisterKey resourceKey)
    {
        return FindStructuredElementType(resourceKey) is ShaderTypeInfo type
            ? GetElementByteSize(type) / 4
            : 0;
    }

    /// <summary>
    /// Element type for any structured kind, including counter buffers. Matches the
    /// register kind too: groupshared g0 shares t0's number but has no reflection.
    /// </summary>
    private ShaderTypeInfo FindStructuredElementType(RegisterKey resourceKey)
    {
        D3DShaderInputType[] inputTypes = (resourceKey as D3D10RegisterKey)?.OperandType switch
        {
            OperandType.Resource => [D3DShaderInputType.Structured],
            OperandType.UnorderedAccessView =>
            [
                D3DShaderInputType.UavRWStructured,
                D3DShaderInputType.UavRWStucturedWithCounter,
                D3DShaderInputType.UavAppendStructured,
                D3DShaderInputType.UavConsumeStructured,
            ],
            _ => [],
        };
        return ResourceDefinitions.FirstOrDefault(d => inputTypes.Contains(d.ShaderInputType)
            && d.BindPoint == resourceKey.Number)?.ElementType;
    }

    /// <summary>
    /// Asked per member: a struct element's own type says nothing. Null where
    /// reflection does not say (e.g. groupshared memory).
    /// </summary>
    public bool? IsIntegerStructuredMember(RegisterKey resourceKey, int byteAddress)
    {
        if (FindStructuredTypeAt(resourceKey, byteAddress) is not var (type, _))
        {
            return null;
        }
        return type.ParameterType.FullPrecision() switch
        {
            ParameterType.Int or ParameterType.Uint or ParameterType.Bool => true,
            ParameterType.Float => false,
            _ => null,
        };
    }

    /// <summary>
    /// The array member a byte offset falls in, for an index computed at run time:
    /// its path, bytes per element (packed tight), and where the offset lands.
    /// Arrays of scalars and vectors only; null otherwise.
    /// </summary>
    public (string Path, int ElementBytes, int Index, int Component, int Components, int WordsPerValue)?
        FindStructuredArrayMember(RegisterKey resourceKey, int byteOffset)
    {
        if (FindStructuredElementType(resourceKey)?.MemberInfo is not { Count: > 0 } members
            || FindStructuredMember(members, byteOffset, 0) is not var (member, path, offset)
            || member.TypeInfo.NumElements <= 1
            || member.TypeInfo.Rows > 1
            || member.TypeInfo.MemberInfo is { Count: > 0 })
        {
            return null;
        }
        // Component and Components count dwords: a double takes two.
        int wordsPerValue = member.TypeInfo.ParameterType == ParameterType.Double ? 2 : 1;
        int components = Math.Max(member.TypeInfo.Columns, 1) * wordsPerValue;
        int bytes = components * 4;
        int inMember = byteOffset - offset;
        return (path, bytes, inMember / bytes, inMember % bytes / 4, components, wordsPerValue);
    }

    /// <summary>
    /// The vector a structured float dword is a lane of: its member's path, and
    /// for a matrix the register (a column, or a row if row major). Null in an
    /// array, a double, or with no reflection.
    /// </summary>
    public (string Path, int Register)? FindStructuredMemberLine(RegisterKey resourceKey, int byteOffset)
    {
        ShaderTypeInfo element = FindStructuredElementType(resourceKey);
        if (element == null)
        {
            return null;
        }
        (ShaderTypeInfo type, string path, int offset) = (element, "", 0);
        if (element.MemberInfo is { Count: > 0 } members)
        {
            if (FindStructuredMember(members, byteOffset, 0) is not var (member, memberPath, memberOffset))
            {
                return null;
            }
            (type, path, offset) = (member.TypeInfo, memberPath, memberOffset);
        }
        if (type.NumElements > 1 || type.MemberInfo is { Count: > 0 }
            || type.ParameterType is not (ParameterType.Float or ParameterType.Int or ParameterType.Uint))
        {
            return null;
        }
        return (path, (byteOffset - offset) / 4 / GetRegisterFloatCount(type));
    }

    /// <summary>
    /// The matrix member (or matrix element) a structured dword falls in, packed
    /// tight: its path, type, the register (a column, or a row if row major) and
    /// the component in it. Null outside a matrix.
    /// </summary>
    public (string Path, ShaderTypeInfo Type, int Register, int Component)?
        FindStructuredMatrixLane(RegisterKey resourceKey, int byteOffset)
    {
        ShaderTypeInfo element = FindStructuredElementType(resourceKey);
        if (element == null)
        {
            return null;
        }
        (ShaderTypeInfo type, string path, int offset) = (element, "", 0);
        if (element.MemberInfo is { Count: > 0 } members)
        {
            if (FindStructuredMember(members, byteOffset, 0) is not var (member, memberPath, memberOffset))
            {
                return null;
            }
            (type, path, offset) = (member.TypeInfo, $".{memberPath}", memberOffset);
        }
        if (type.Rows <= 1 || type.NumElements > 1 || type.ParameterType != ParameterType.Float)
        {
            return null;
        }
        int stride = GetRegisterFloatCount(type);
        int inMember = (byteOffset - offset) / 4;
        if (inMember < 0 || inMember >= stride * GetMemberRegisterCount(type))
        {
            return null;
        }
        return (path, type, inMember / stride, inMember % stride);
    }

    /// <summary>
    /// Where a structured access's member is looked up: the immediate, or a computed
    /// offset's constant part, which lands in the array member (`(j << 4) + 16`).
    /// </summary>
    public static int MemberByteOffset(HlslTreeNode byteOffset) => SplitByteOffset(byteOffset).Constant;

    /// <summary>
    /// A byte offset as constant plus or minus a variable part: `(j << 2) + 16`, or
    /// `20 - (j << 2)` for an index counting down. The variable is null for an
    /// immediate.
    /// </summary>
    public static (HlslTreeNode Variable, int Constant, bool Subtracted) SplitByteOffset(
        HlslTreeNode byteOffset)
    {
        switch (byteOffset)
        {
            case null:
                return (null, 0, false);
            case ConstantNode { IntegerValue: int immediate }:
                return (null, immediate, false);
            // Nested, as a double's second dword is: `(16 - (j << 4)) + 8`.
            case AddOperation add
                when add.Inputs.FirstOrDefault(i => i is ConstantNode { IntegerValue: not null })
                    is ConstantNode { IntegerValue: int addend } constant:
                {
                    var inner = SplitByteOffset(
                        ReferenceEquals(add.Inputs[0], constant) ? add.Inputs[1] : add.Inputs[0]);
                    return (inner.Variable, inner.Constant + addend, inner.Subtracted);
                }
            case SubtractOperation { Minuend: ConstantNode { IntegerValue: int minuend } } subtract:
                {
                    var inner = SplitByteOffset(subtract.Subtrahend);
                    return (inner.Variable, minuend - inner.Constant, !inner.Subtracted);
                }
            case SubtractOperation { Subtrahend: ConstantNode { IntegerValue: int subtrahend } } subtract:
                {
                    var inner = SplitByteOffset(subtract.Minuend);
                    return (inner.Variable, inner.Constant - subtrahend, inner.Subtracted);
                }
            default:
                return (byteOffset, 0, false);
        }
    }

    /// <summary>The type at a byte address in the element, and its member's offset.</summary>
    private (ShaderTypeInfo Type, int ByteOffset)? FindStructuredTypeAt(
        RegisterKey resourceKey, int byteAddress)
    {
        ShaderTypeInfo elementType = FindStructuredElementType(resourceKey);
        if (elementType == null)
        {
            return null;
        }
        if (elementType.MemberInfo is not { Count: > 0 } members)
        {
            return (elementType, 0);
        }
        var found = FindStructuredMember(members, byteAddress, 0);
        return found == null
            ? null
            : (found.Value.Member.TypeInfo, found.Value.ByteOffset);
    }

    /// <summary>
    /// Loads count in 4 bytes, so every other component of a double is its upper half.
    /// </summary>
    public bool IsDoubleStructuredMemberUpperHalf(RegisterKey resourceKey, int byteAddress)
    {
        return FindStructuredTypeAt(resourceKey, byteAddress) is var (type, memberOffset)
            && type.ParameterType == ParameterType.Double
            && (byteAddress - memberOffset) % 8 != 0;
    }

    public bool IsDoubleStructuredMember(RegisterKey resourceKey, int byteAddress)
    {
        return FindStructuredTypeAt(resourceKey, byteAddress) is var (type, _)
            && type.ParameterType == ParameterType.Double;
    }

    /// <summary>Register components per value: 2 for doubles, else 1.</summary>
    public int GetStructuredComponentsPerElement(RegisterKey resourceKey)
    {
        return HasDoubleStructuredMember(resourceKey) ? 2 : 1;
    }

    public bool HasDoubleStructuredMember(RegisterKey resourceKey)
    {
        ShaderTypeInfo elementType = FindStructuredBuffer(resourceKey)?.ElementType;
        return elementType != null && HasDoubleMember(elementType);
    }

    // Recursive: nested structs hold doubles too.
    private static bool HasDoubleMember(ShaderTypeInfo typeInfo)
    {
        if (typeInfo.MemberInfo is { Count: > 0 } members)
        {
            return members.Any(m => HasDoubleMember(m.TypeInfo));
        }
        return typeInfo.ParameterType == ParameterType.Double;
    }

    /// <summary>
    /// The leaf member at a byte address, its path (`i.a`, descending into nested
    /// structs), and its start offset.
    /// </summary>
    internal static (ShaderStructMemberInfo Member, string Path, int ByteOffset)? FindStructuredMember(
        IList<ShaderStructMemberInfo> members, int byteAddress, int baseOffset)
    {
        foreach (ShaderStructMemberInfo member in members)
        {
            int offset = baseOffset + member.ByteOffset;
            if (byteAddress < offset || byteAddress >= offset + GetMemberByteSize(member.TypeInfo))
            {
                continue;
            }
            if (member.TypeInfo.MemberInfo is { Count: > 0 } nested)
            {
                int stride = GetElementByteSize(member.TypeInfo);
                int index = (byteAddress - offset) / stride;
                var inner = FindStructuredMember(nested, byteAddress, offset + index * stride);
                string name = member.TypeInfo.NumElements > 1
                    ? $"{member.Name}[{index}]"
                    : member.Name;
                return inner == null
                    ? null
                    : (inner.Value.Member, IsBaseMember(member) ? inner.Value.Path : $"{name}.{inner.Value.Path}",
                        inner.Value.ByteOffset);
            }
            return (member, member.Name, offset);
        }
        return null;
    }

    // Floats per matrix row. Buffer elements are packed tight: a float3x3's rows
    // are 12 bytes apart, not 16.
    private static int GetRegisterFloatCount(ShaderTypeInfo typeInfo)
    {
        if (typeInfo.Rows > 1)
        {
            return typeInfo.ParameterClass == ParameterClass.MatrixRows
                ? typeInfo.Columns
                : typeInfo.Rows;
        }
        return Math.Max(typeInfo.Columns, 1);
    }

    private static int GetMemberRegisterCount(ShaderTypeInfo typeInfo)
    {
        if (typeInfo.Rows <= 1)
        {
            return 1;
        }
        return typeInfo.ParameterClass == ParameterClass.MatrixRows
            ? typeInfo.Rows
            : typeInfo.Columns;
    }

    /// <summary>
    /// 8 for a double, else 4; a struct takes its largest member's. Gives the tail
    /// padding of a struct: { double; float; } is 16 bytes long, not 12.
    /// </summary>
    private static int GetTypeAlignment(ShaderTypeInfo typeInfo)
    {
        if (typeInfo.MemberInfo is { Count: > 0 } members)
        {
            return members.Max(m => GetTypeAlignment(m.TypeInfo));
        }
        return typeInfo.ParameterType == ParameterType.Double ? 8 : 4;
    }

    private static int GetElementByteSize(ShaderTypeInfo typeInfo)
    {
        if (typeInfo.MemberInfo is { Count: > 0 } members)
        {
            // End of the last member, rounded up to the struct's alignment.
            int end = members.Max(m => m.ByteOffset + GetMemberByteSize(m.TypeInfo));
            int alignment = GetTypeAlignment(typeInfo);
            return (end + alignment - 1) / alignment * alignment;
        }
        // Packed tight, not a register per row: a float3x3 is 36 bytes.
        int componentSize = typeInfo.ParameterType == ParameterType.Double ? 8 : 4;
        return typeInfo.Rows > 1
            ? typeInfo.Rows * typeInfo.Columns * componentSize
            : typeInfo.Columns * componentSize;
    }

    private static int GetMemberByteSize(ShaderTypeInfo typeInfo)
    {
        return GetElementByteSize(typeInfo) * Math.Max(typeInfo.NumElements, 1);
    }

    /// <summary>
    /// The matrix starting at a byte offset in the element, with its path ("" or
    /// `.world`). Null unless the offset is a matrix's first row.
    /// </summary>
    public (string MemberPath, ShaderTypeInfo TypeInfo)? FindStructuredMatrixAt(
        RegisterKey resourceKey, int byteOffset)
    {
        ShaderTypeInfo element = FindStructuredBuffer(resourceKey)?.ElementType;
        if (element == null)
        {
            return null;
        }
        if (element.MemberInfo == null || element.MemberInfo.Count == 0)
        {
            return element.Rows > 1 && byteOffset == 0 ? ("", element) : null;
        }
        foreach (ShaderStructMemberInfo member in element.MemberInfo)
        {
            if (member.ByteOffset == byteOffset && member.TypeInfo.Rows > 1
                && member.TypeInfo.NumElements <= 1)
            {
                return ($".{member.Name}", member.TypeInfo);
            }
        }
        return null;
    }

    /// <param name="components">The dwords read past the offset, in the order the
    /// load's swizzle takes them (`t0.yxz` reads the row's second dword first);
    /// null for the row alone, which the caller swizzles.</param>
    public string ApplyStructuredElementRow(RegisterKey resourceKey, string element, int byteOffset,
        IList<int> components = null)
    {
        ResourceDefinition resource = FindStructuredBuffer(resourceKey);
        if (resource?.ElementType == null || resource.ElementType.Rows <= 1)
        {
            return element;
        }
        // Rows are packed tight (12 bytes for a float3x3), not a register apart.
        int floatsPerRow = GetRegisterFloatCount(resource.ElementType);
        // Stored a column at a time, read as transpose's rows; a row_major element
        // is stored by its own rows.
        string matrix = IsRowMajorStructuredMatrix(resourceKey) ? element : $"transpose({element})";
        if (components == null)
        {
            return $"{matrix}[{byteOffset / (floatsPerRow * 4)}]";
        }
        List<(int Row, int Lane)> reached = [.. components.Select(c =>
            ((byteOffset / 4 + c) / floatsPerRow, (byteOffset / 4 + c) % floatsPerRow))];
        if (reached.Any(r => r.Row != reached[0].Row))
        {
            // Elements of a matrix the element is, one swizzle across its rows
            // or columns: `pairs[i]._m00_m10_m01`.
            if (StructuredMatrixElementType(resourceKey) is ShaderTypeInfo matrixType && reached.Count <= 4)
            {
                return $"{element}." + string.Concat(components.Select(c => MatrixElementName(matrixType, byteOffset / 4 + c)));
            }
            // The element's own scalar type: a float constructor would convert a uint matrix.
            string scalar = resource.ElementType.ParameterType.ToString().ToLowerInvariant();
            return $"{scalar}{reached.Count}({string.Join(", ", reached.Select(r => $"{matrix}[{r.Row}].{"xyzw"[r.Lane]}"))})";
        }
        bool wholeRow = reached.Select(r => r.Lane).SequenceEqual(Enumerable.Range(0, floatsPerRow));
        return $"{matrix}[{reached[0].Row}]"
            + (wholeRow ? "" : "." + string.Concat(reached.Select(r => "xyzw"[r.Lane])));
    }

    /// <summary>
    /// The one matrix element (`m._m11`) at a byte offset of a structured buffer
    /// whose element is a matrix: an atomic's target, which transpose() cannot be.
    /// Null for any other element.
    /// </summary>
    public string StructuredMatrixElement(RegisterKey resourceKey, string element, int byteOffset)
    {
        ShaderTypeInfo type = StructuredMatrixElementType(resourceKey);
        if (type == null || byteOffset % 4 != 0)
        {
            return null;
        }
        return $"{element}.{MatrixElementName(type, byteOffset / 4)}";
    }

    // A structured buffer's element where it is a matrix itself, not a struct.
    private ShaderTypeInfo StructuredMatrixElementType(RegisterKey resourceKey)
    {
        ShaderTypeInfo type = FindStructuredBuffer(resourceKey)?.ElementType;
        return type is { Rows: > 1, MemberInfo: null or { Count: 0 }, NumElements: <= 1 }
            && type.ParameterType != ParameterType.Double
            ? type
            : null;
    }

    // `_m12`: the matrix element at a dword. Stored a row at a time if row_major,
    // else a column at a time.
    private static string MatrixElementName(ShaderTypeInfo type, int dword)
    {
        int perStored = GetRegisterFloatCount(type);
        int stored = dword / perStored;
        int lane = dword % perStored;
        return type.ParameterClass == ParameterClass.MatrixRows
            ? $"_m{stored}{lane}"
            : $"_m{lane}{stored}";
    }

    /// <summary>
    /// The dwords of a matrix element as a matrix swizzle, `_m00_m10_m01`: what a
    /// store into it writes. Null where the element is not a matrix.
    /// </summary>
    public string StructuredMatrixSwizzle(RegisterKey resourceKey, int byteOffset, IList<int> components)
    {
        ShaderTypeInfo type = StructuredMatrixElementType(resourceKey);
        if (type == null || byteOffset % 4 != 0)
        {
            return null;
        }
        return "." + string.Concat(components.Select(c => MatrixElementName(type, byteOffset / 4 + c)));
    }

    /// <summary>
    /// How a structured buffer's matrix element is stored: the floats stored
    /// together (a column if column_major, else a row) and whether it is
    /// row_major. Null for any other element.
    /// </summary>
    public (int PerStored, bool RowMajor)? StructuredMatrixLayout(RegisterKey resourceKey)
    {
        ShaderTypeInfo type = StructuredMatrixElementType(resourceKey);
        return type == null
            ? null
            : (GetRegisterFloatCount(type), type.ParameterClass == ParameterClass.MatrixRows);
    }

    public bool IsRowMajorStructuredMatrix(RegisterKey resourceKey)
    {
        return StructuredMatrixElementType(resourceKey)?.ParameterClass == ParameterClass.MatrixRows;
    }

    public IDictionary<RegisterKey, RegisterInputNode> Samplers { get; } = new Dictionary<RegisterKey, RegisterInputNode>();

    public IDictionary<RegisterKey, RegisterDeclaration> RegisterDeclarations { get; } = new Dictionary<RegisterKey, RegisterDeclaration>();

    // A list, not keyed by register: TEXCOORD0 at v2.xy and TEXCOORD1 at v2.z share one.
    public IList<RegisterDeclaration> MethodInputRegisters { get; } = [];

    public string InputArrayName =>
        _shaderModel.Type is ShaderType.Domain or ShaderType.Hull ? "patch" : InputVariableName;

    /// <summary>
    /// Control point outputs (`vocp[1][0].w`) read back by the hull shader's patch
    /// constant phase through an OutputPatch parameter.
    /// </summary>
    public IList<RegisterDeclaration> ControlPointOutputRegisters { get; } = [];

    public const string OutputPatchName = "opatch";

    private IList<RegisterDeclaration> InputListOf(D3D10RegisterKey registerKey) =>
        registerKey.OperandType == OperandType.OutputControlPoint
            ? ControlPointOutputRegisters
            : MethodInputRegisters;
    public IList<RegisterDeclaration> MethodOutputRegisters = [];

    public RegisterDeclaration PrimitiveIdDeclaration { get; set; }

    public RegisterDeclaration GSInstanceIdDeclaration { get; set; }

    /// <summary>Geometry shader output streams in declaration order (SM5: up to 4).</summary>
    public IList<int> Streams { get; } = [];

    public void DeclareStream(int stream)
    {
        if (!Streams.Contains(stream))
        {
            Streams.Add(stream);
        }
    }

    public int? GSInstanceCount { get; set; }
    public int? MaxOutputVertexCount { get; set; }

    public int? InputControlPointCount { get; set; }

    // Only the patch constants actually read; the signature chunk lists them all.
    public IList<RegisterDeclaration> PatchConstantRegisters { get; } = [];
    public int? OutputControlPointCount { get; set; }

    /// <summary>From dcl_hs_max_tessfactor, or null.</summary>
    public float? MaxTessFactor { get; set; }

    public D3D10TessellatorDomain TessellatorDomain { get; set; }

    /// <summary>Hull shader only; a domain shader declares neither.</summary>
    public D3D10TessellatorPartitioning TessellatorPartitioning { get; set; }
    public D3D10TessellatorOutputPrimitive TessellatorOutputPrimitive { get; set; }
    /// <summary>[earlydepthstencil]: changes when a discard takes effect.</summary>
    public bool ForceEarlyDepthStencil { get; set; }

    public int[] NumThreads { get; set; }
    public D3D10Primitive? InputPrimitive { get; set; }
    public D3D10PrimitiveTopology? PrimitiveTopology { get; set; }

    // Streams may declare different topologies.
    public IDictionary<int, D3D10PrimitiveTopology> TopologyByStream { get; }
        = new Dictionary<int, D3D10PrimitiveTopology>();

    public bool HasSeveralStreams => Streams.Count > 1;

    public string StreamStructureName(int? stream) =>
        HasSeveralStreams ? $"GS_OUT{stream ?? 0}" : "GS_OUT";

    public string StreamVariableName(int? stream) =>
        HasSeveralStreams ? $"{OutputVariableName}{stream ?? 0}" : OutputVariableName;

    public string StreamParameterName(int? stream) =>
        HasSeveralStreams ? $"stream{stream ?? 0}" : "stream";

    // x# registers.
    public IDictionary<int, (int Elements, int Components)> IndexableTemps { get; } =
        new Dictionary<int, (int Elements, int Components)>();

    // g# registers; Stride is in bytes.
    public IDictionary<int, (int Stride, int Elements)> ThreadGroupSharedMemory { get; } =
        new Dictionary<int, (int Stride, int Elements)>();

    // fxc gives raw storage to a non-array groupshared variable, structured to an array.
    public ISet<int> RawThreadGroupSharedMemory { get; } = new HashSet<int>();

    // Structured groupshared memory some access reaches at a computed byte offset (a
    // two-dimensional array): declared as dwords, `g0[element][dword]`.
    public ISet<int> DwordAddressedThreadGroupSharedMemory { get; } = new HashSet<int>();

    /// <summary>
    /// Of those, the ones whose every access is a lane of a vector, by the vector's
    /// size in bytes: declared `float4 g0[rows][stride / 16]` (GroupSharedVectors).
    /// </summary>
    public IDictionary<int, int> VectorLaneThreadGroupSharedMemory { get; } = new Dictionary<int, int>();

    // The scalar type each groupshared variable is declared with.
    public IDictionary<int, string> ThreadGroupSharedTypes { get; } = new Dictionary<int, string>();

    public LinkageModel Linkage { get; set; }

    /// <summary>
    /// Set while writing a linkage method: the inputs it reads are its parameters,
    /// named without main's input struct.
    /// </summary>
    public bool NamesInputsAsParameters { get; set; }

    private ShaderModel _shaderModel;

    /// <summary>D3D9 bytecode, whose HLSL older compilers must read too.</summary>
    public bool IsShaderModel3OrEarlier => _shaderModel.MajorVersion <= 3;

    /// <summary>See <see cref="ShaderModel.IsTranslated"/>.</summary>
    public bool IsTranslated => _shaderModel.IsTranslated;

    public RegisterState(ShaderModel shaderModel)
    {
        _shaderModel = shaderModel;
    }

    // The width of the declaration or member covering the component, not of the
    // whole (packed) register.
    public int GetRegisterMaskedLength(RegisterComponentKey registerComponentKey)
    {
        if (registerComponentKey.RegisterKey.IsOutput
            && IsPackedOutputComponent(registerComponentKey))
        {
            return GetOutputDeclaration(registerComponentKey).MaskedLength;
        }
        if (registerComponentKey.RegisterKey is D3D10RegisterKey d3d10RegisterKey)
        {
            ConstantDeclaration declaration = FindConstant(
                d3d10RegisterKey, registerComponentKey.ComponentIndex);
            if (declaration != null && TryGetStructMember(
                declaration, d3d10RegisterKey, registerComponentKey.ComponentIndex,
                out _, out int memberWidth, out _))
            {
                return memberWidth;
            }
            // A column major matrix register holds a column, as long as the rows.
            if (declaration != null && declaration.TypeInfo.ParameterClass == ParameterClass.MatrixColumns)
            {
                return declaration.TypeInfo.Rows;
            }
            if (declaration != null && declaration.TypeInfo.Columns >= 1
                && declaration.TypeInfo.Columns <= 4)
            {
                return declaration.TypeInfo.Columns;
            }
            if (d3d10RegisterKey.OperandType is OperandType.Input or OperandType.OutputControlPoint)
            {
                RegisterDeclaration inputDeclaration = FindInputDeclaration(
                    d3d10RegisterKey, registerComponentKey.ComponentIndex);
                if (inputDeclaration != null)
                {
                    return inputDeclaration.MaskedLength;
                }
            }
            if (d3d10RegisterKey.OperandType == OperandType.InputPatchConstant
                && RegisterDeclarations.TryGetValue(d3d10RegisterKey, out RegisterDeclaration patchConstant))
            {
                return patchConstant.MaskedLength;
            }
        }
        return GetRegisterMaskedLength(registerComponentKey.RegisterKey);
    }

    // The declaration of a packed input register covering this component.
    public RegisterDeclaration FindInputDeclaration(D3D10RegisterKey registerKey, int componentIndex)
    {
        // GS reads name the vertex too; all vertices share one declaration.
        D3D10RegisterKey baseKey = registerKey.GetGSBaseKey();
        // An array's later elements are not fields, but share their registers
        // with other fields' lanes (c[1] at .x, d[1] at .y).
        return InputListOf(registerKey).Concat(_inputArrayElements).FirstOrDefault(d =>
            d.RegisterKey.Equals(baseKey) && (d.WriteMask & (1 << componentIndex)) != 0);
    }

    private readonly List<RegisterDeclaration> _inputArrayElements = [];

    // Array elements after the first leave MethodOutputRegisters (they are not
    // fields), but still share their registers with other fields' lanes.
    private readonly List<RegisterDeclaration> _outputArrayElements = [];

    private IEnumerable<RegisterDeclaration> OutputDeclarations =>
        MethodOutputRegisters.Concat(_outputArrayElements);

    private RegisterDeclaration FindOutputDeclaration(RegisterKey registerKey, int componentIndex)
    {
        return OutputDeclarations.FirstOrDefault(d =>
            d.RegisterKey.Equals(registerKey) && (d.WriteMask & (1 << componentIndex)) != 0);
    }

    public bool IsPackedOutputComponent(RegisterComponentKey registerComponentKey)
    {
        return registerComponentKey.RegisterKey.IsOutput
            && OutputDeclarations.Count(d => d.RegisterKey.Equals(registerComponentKey.RegisterKey)) > 1;
    }

    /// <summary>Where a packed output starts, for rebasing its swizzle.</summary>
    public int GetOutputComponentBase(RegisterComponentKey registerComponentKey)
    {
        RegisterDeclaration declaration = !registerComponentKey.RegisterKey.IsOutput
            ? null
            : FindOutputDeclaration(registerComponentKey.RegisterKey, registerComponentKey.ComponentIndex);
        if (declaration == null)
        {
            return 0;
        }
        for (int i = 0; i < 4; i++)
        {
            if ((declaration.WriteMask & (1 << i)) != 0)
            {
                return i;
            }
        }
        return 0;
    }

    /// <summary>
    /// An output only a bool consume buffer's loads write is a bool: fxc moves a
    /// consumed bool's bits straight into a bool output, where a uint output
    /// takes `and 1` (and a bool read from anything else is compared, ine). A
    /// lane may go through a temp first (`mov o0.x, r0.y` of a bool2).
    /// </summary>
    public void TypeOutputsConsumedAsBool()
    {
        var consumed = new HashSet<RegisterDeclaration>();
        var otherwise = new HashSet<RegisterDeclaration>();
        // Temp lanes a bool consume load wrote last, in instruction order.
        var consumedTemps = new HashSet<RegisterComponentKey>();
        foreach (D3D10Instruction instruction in _shaderModel.Instructions.OfType<D3D10Instruction>())
        {
            if (instruction.Opcode.IsDeclaration()
                || !instruction.HasDestination
                || instruction.GetDestinationParamIndex() is not int destination
                || instruction.GetOperandType(destination) is not (OperandType.Output or OperandType.Temp))
            {
                continue;
            }
            // An output written at a computed index may be any of them.
            if (instruction.GetOperandType(destination) == OperandType.Output
                && instruction.OperandTokens.GetOperandIndices(destination).Any(index => index.IsRelative))
            {
                return;
            }
            RegisterKey written = instruction.GetParamRegisterKey(destination);
            int mask = instruction.GetDestinationWriteMask();
            bool loadsBool = instruction.Opcode == D3D10Opcode.LdStructured
                && ResourceDefinitions.FirstOrDefault(d =>
                    d.ShaderInputType == D3DShaderInputType.UavConsumeStructured
                    && d.BindPoint == instruction.GetParamRegisterKey(3).Number)?.ElementType
                    is { ParameterType: ParameterType.Bool, MemberInfo: null or { Count: 0 } };
            bool movesConsumed = instruction.Opcode == D3D10Opcode.Mov
                && !instruction.Saturate
                && instruction.GetOperandType(1) == OperandType.Temp
                && instruction.GetOperandModifier(1) == D3D10OperandModifier.None;
            for (int component = 0; component < 4; component++)
            {
                if ((mask & (1 << component)) == 0)
                {
                    continue;
                }
                bool fromBoolConsume = loadsBool || (movesConsumed && consumedTemps.Contains(
                    new RegisterComponentKey(instruction.GetParamRegisterKey(1),
                        instruction.GetSourceSwizzleComponents(1)[component])));
                var key = new RegisterComponentKey(written, component);
                if (instruction.GetOperandType(destination) == OperandType.Temp)
                {
                    if (fromBoolConsume) consumedTemps.Add(key); else consumedTemps.Remove(key);
                    continue;
                }
                (fromBoolConsume ? consumed : otherwise).Add(GetOutputDeclaration(key));
            }
        }
        foreach (RegisterDeclaration declaration in consumed.Except(otherwise))
        {
            declaration.IsBool = true;
        }
    }

    /// <summary>
    /// The front-face input is a bool in HLSL, its signature's uint all ones for
    /// true; declared so where only tested (if, movc, discard), its test reads
    /// `!front` rather than `front == 0`, and compiles alike.
    /// </summary>
    public void TypeFrontFaceTestedAsBool()
    {
        RegisterDeclaration frontFace = RegisterDeclarations.Values.FirstOrDefault(d =>
            d.RegisterKey is D3D10RegisterKey { OperandType: OperandType.Input }
            && string.Equals(d.Semantic, "SV_IsFrontFace", StringComparison.OrdinalIgnoreCase)
            && d.ComponentType == 1 && d.MaskedLength == 1);
        if (frontFace == null)
        {
            return;
        }
        int lane = BitOperations.TrailingZeroCount(frontFace.WriteMask);
        bool read = false;
        foreach (D3D10Instruction instruction in _shaderModel.Instructions.OfType<D3D10Instruction>())
        {
            if (instruction.Opcode.IsDeclaration())
            {
                continue;
            }
            for (int operand = 0; operand < instruction.OperandTokens.OperandCount; operand++)
            {
                if (instruction.GetOperandType(operand) != OperandType.Input
                    || !frontFace.RegisterKey.Equals(instruction.GetParamRegisterKey(operand))
                    || !instruction.GetSourceSwizzleComponents(operand).Contains((byte)lane))
                {
                    continue;
                }
                bool tested = operand == 0 && instruction.Opcode is D3D10Opcode.If
                        or D3D10Opcode.BreakC or D3D10Opcode.ContinueC or D3D10Opcode.RetC
                        or D3D10Opcode.Discard
                    || operand == 1 && instruction.Opcode == D3D10Opcode.MovC;
                if (!tested || instruction.GetOperandModifier(operand) != D3D10OperandModifier.None)
                {
                    return;
                }
                read = true;
            }
        }
        frontFace.IsBool = read;
    }

    public RegisterDeclaration GetOutputDeclaration(RegisterComponentKey registerComponentKey)
    {
        return FindOutputDeclaration(registerComponentKey.RegisterKey, registerComponentKey.ComponentIndex)
            ?? RegisterDeclarations[registerComponentKey.RegisterKey];
    }

    // Not the same as being a scalar: SV_VertexID is a scalar alone in its register.
    public bool IsPackedInputComponent(RegisterComponentKey registerComponentKey)
    {
        if (registerComponentKey.RegisterKey is not D3D10RegisterKey registerKey
            || registerKey.OperandType != OperandType.Input)
        {
            return false;
        }
        return MethodInputRegisters
            .Select(d => d.RegisterKey)
            .Distinct()
            .Count(k => k.Equals(registerKey.GetGSBaseKey())) > 1;
    }

    private static int CountSetBits(int mask)
    {
        int count = 0;
        for (int i = 0; i < 4; i++)
        {
            if ((mask & (1 << i)) != 0)
            {
                count++;
            }
        }
        return count;
    }

    /// <summary>
    /// Where a packed input starts (TEXCOORD1 at v2.z: 2), for rebasing its swizzle.
    /// </summary>
    public int GetInputComponentBase(RegisterComponentKey registerComponentKey)
    {
        if (registerComponentKey.RegisterKey is not D3D10RegisterKey registerKey
            || registerKey.OperandType is not OperandType.Input
                and not OperandType.InputPatchConstant and not OperandType.OutputControlPoint)
        {
            return 0;
        }

        RegisterDeclaration declaration = registerKey.OperandType == OperandType.InputPatchConstant
            ? (RegisterDeclarations.TryGetValue(registerKey, out RegisterDeclaration patchConstant)
                ? patchConstant : null)
            : FindInputDeclaration(registerKey, registerComponentKey.ComponentIndex);
        if (declaration == null)
        {
            return 0;
        }
        for (int i = 0; i < 4; i++)
        {
            if ((declaration.WriteMask & (1 << i)) != 0)
            {
                return i;
            }
        }
        return 0;
    }

    /// <summary>
    /// The patch constant array a dynamic vpc read reaches: the signature's field
    /// without its element subscript, and how far the base register sits from the
    /// array's first element. Null when the base is not an array element.
    /// </summary>
    public (string Name, int Offset)? PatchConstantArray(D3D10RegisterKey registerKey)
    {
        if (!RegisterDeclarations.TryGetValue(registerKey, out RegisterDeclaration declaration)
            || declaration.PatchConstantSignature == null)
        {
            return null;
        }
        RegisterSignature signature = declaration.PatchConstantSignature;
        string reference = PatchConstants.Reference(signature, _shaderModel.PatchConstantSignatures);
        if (!reference.EndsWith("]"))
        {
            return null;
        }
        string name = reference[..reference.IndexOf('[')];
        string holder = _shaderModel.Type == ShaderType.Hull
            ? OutputVariableName
            : PatchConstants.ParameterName;
        return ($"{holder}.{name}", signature.Index);
    }

    /// <summary>
    /// TEXCOORD0's x and y are; TEXCOORD0's y and TEXCOORD1's z are not. Patch
    /// constants are never packed together, so need no check.
    /// </summary>
    public bool IsSameInputVariable(D3D10RegisterKey registerKey, int component1, int component2)
    {
        RegisterDeclaration first = FindInputDeclaration(registerKey, component1);
        RegisterDeclaration second = FindInputDeclaration(registerKey, component2);
        return first == null || second == null || ReferenceEquals(first, second);
    }

    public int GetRegisterMaskedLength(RegisterKey registerKey)
    {
        // As wide as declared: `int count` fills an i# register but is one component.
        if (registerKey is D3D9RegisterKey d3D9RegisterKey
            && (d3D9RegisterKey.Type == RegisterType.Const
                || d3D9RegisterKey.Type == RegisterType.ConstInt
                || d3D9RegisterKey.Type == RegisterType.ConstBool))
        {
            var constant = FindConstant(registerKey);
            if (constant != null)
            {
                // Column major: a register holds a column, as wide as the matrix is tall.
                return constant.TypeInfo.Rows > 1
                    ? constant.TypeInfo.Rows
                    : constant.TypeInfo.Columns;
            }

            // An indexed def is always a full float4.
            if (FindConstantArray(registerKey) != null)
            {
                return 4;
            }
        }

        if (registerKey is D3D10RegisterKey immediateKey
            && immediateKey.OperandType == OperandType.ImmediateConstantBuffer)
        {
            return 4;
        }

        if (RegisterDeclarations.TryGetValue(registerKey, out RegisterDeclaration registerDeclaration))
        {
            return RegisterDeclarations[registerKey].MaskedLength;
        }
        if (LinkageTempParameters.TryGetValue(registerKey, out int parameterWidth))
        {
            return parameterWidth;
        }
        if (registerKey is D3D10RegisterKey d3D10RegisterKey)
        {
            if (d3D10RegisterKey.OperandType == OperandType.Resource
                && ResourceDefinitions.Any(r => r.ShaderInputType is D3DShaderInputType.Structured or D3DShaderInputType.ByteAddress
                && r.BindPoint == registerKey.Number))
            {
                return GetStructuredBufferComponents(registerKey);
            }
            if (d3D10RegisterKey.OperandType == OperandType.UnorderedAccessView
                && ResourceDefinitions.Any(r => r.ShaderInputType is D3DShaderInputType.UavRWStructured
                    or D3DShaderInputType.UavRWByteAddress
                    or D3DShaderInputType.UavRWStucturedWithCounter
                && r.BindPoint == registerKey.Number))
            {
                return GetStructuredBufferComponents(registerKey);
            }
            if (d3D10RegisterKey.OperandType == OperandType.IndexableTemp)
            {
                return IndexableTemps[registerKey.Number].Components;
            }
            if (d3D10RegisterKey.OperandType == OperandType.ThreadGroupSharedMemory)
            {
                return GetStructuredBufferComponents(registerKey);
            }
        }
        throw new NotImplementedException();
    }

    // SM3 gives every struct member its own register(s), so the register within the
    // element names the member and its swizzle needs no rebasing.
    public bool TryGetConstantMember(
        RegisterComponentKey registerComponentKey, out StructMemberAccess member)
    {
        member = null;
        if (registerComponentKey.RegisterKey is not D3D9RegisterKey d3d9RegisterKey
            || d3d9RegisterKey.Type != RegisterType.Const)
        {
            return false;
        }

        ConstantDeclaration declaration = FindConstant(d3d9RegisterKey);
        if (declaration?.TypeInfo.MemberInfo == null)
        {
            return false;
        }

        int registerOffset = d3d9RegisterKey.Number - declaration.RegisterIndex;
        int registersPerElement = Math.Max(declaration.RegistersPerElement, 1);
        string variable = declaration.TypeInfo.NumElements > 1
            ? $"{declaration.Name}[{registerOffset / registersPerElement}]"
            : declaration.Name;
        int registerWithinElement = registerOffset % registersPerElement;
        if (!TryGetStructMemberAtRegister(declaration, variable, registerWithinElement, out member))
        {
            return false;
        }
        // The walk returns a matrix whole; narrow to the register's row or column.
        if (member.IsMatrix)
        {
            member = MatrixRowOf(member, registerWithinElement);
        }
        return true;
    }

    /// <summary>The row or column one register of a matrix member holds, as a vector member.</summary>
    public static StructMemberAccess MatrixRowOf(
        StructMemberAccess matrix, int registerWithinElement)
    {
        int row = registerWithinElement - matrix.StartOffset / 4;
        var rowType = new ShaderTypeInfo(
            ParameterClass.Vector, matrix.TypeInfo.ParameterType, 1, matrix.MatrixRowWidth, 1, null);
        return new StructMemberAccess(matrix.MatrixRow(row), rowType, registerWithinElement * 4);
    }

    /// <summary>
    /// For an element picked at run time: `lights[i]` read as c[aL.x + 4], where 4
    /// is the register within the element.
    /// </summary>
    public static bool TryGetStructMemberAtRegister(
        ConstantDeclaration declaration,
        string element,
        int registerWithinElement,
        out StructMemberAccess member)
    {
        member = null;
        if (declaration.TypeInfo.MemberInfo == null)
        {
            return false;
        }
        return TryGetD3D9MemberAtRegister(declaration.TypeInfo, element, registerWithinElement, out member);
    }

    // The register alone picks the member, since each owns its registers.
    private static bool TryGetD3D9MemberAtRegister(
        ShaderTypeInfo typeInfo, string name, int register, out StructMemberAccess member)
    {
        member = null;
        int offset = 0;
        foreach (ShaderStructMemberInfo info in typeInfo.MemberInfo)
        {
            int registers = GetD3D9MemberRegisterCount(info.TypeInfo);
            if (register < offset + registers)
            {
                string memberName = MemberPath(name, info);
                int within = register - offset;
                if (info.TypeInfo.MemberInfo != null)
                {
                    // Array of structs: pick the element, then descend on the remainder.
                    int perElement = registers / Math.Max(info.TypeInfo.NumElements, 1);
                    if (info.TypeInfo.NumElements > 1)
                    {
                        memberName += $"[{within / perElement}]";
                    }
                    return TryGetD3D9MemberAtRegister(
                        info.TypeInfo, memberName, within % perElement, out member);
                }
                // Returned whole: the grouper needs the matrix and where it starts;
                // writers narrow it to a row themselves.
                if (info.TypeInfo.Rows > 1)
                {
                    int perMatrix = MatrixRegisterCount(info.TypeInfo);
                    if (within >= registers)
                    {
                        return false;
                    }
                    if (info.TypeInfo.NumElements > 1)
                    {
                        memberName += $"[{within / perMatrix}]";
                    }
                    member = new StructMemberAccess(
                        memberName, info.TypeInfo, (offset + within / perMatrix * perMatrix) * 4);
                    return true;
                }
                if (info.TypeInfo.NumElements > 1)
                {
                    memberName += $"[{within}]";
                }
                member = new StructMemberAccess(memberName, info.TypeInfo, (offset + within) * 4);
                return true;
            }
            offset += registers;
        }
        return false;
    }

    /// <summary>
    /// The struct's matrix member at a register (`.world` of `instances[id].world`)
    /// and the element index.
    /// </summary>
    public bool TryGetStructMatrixAt(
        RegisterComponentKey key,
        ConstantDeclaration declaration,
        out StructMemberAccess member,
        out int elementIndex)
    {
        member = null;
        elementIndex = 0;
        if (declaration?.TypeInfo.MemberInfo == null)
        {
            return false;
        }
        int stride = Math.Max(declaration.RegistersPerElement, 1);
        int registerOffset = key.RegisterKey switch
        {
            D3D10RegisterKey d3d10Key => GetConstantBufferElementOffset(d3d10Key, declaration),
            D3D9RegisterKey d3d9Key => d3d9Key.Number - declaration.RegisterIndex,
            _ => -1,
        };
        if (registerOffset < 0)
        {
            return false;
        }
        elementIndex = registerOffset / stride;
        bool found = key.RegisterKey is D3D10RegisterKey
            ? TryGetStructMemberAt(
                declaration, "", registerOffset % stride, key.ComponentIndex, out member)
            : TryGetStructMemberAtRegister(
                declaration, "", registerOffset % stride, out member);
        return found && member.IsMatrix;
    }

    // A float1x3 is a matrix too, though one row: `m.x` does not reach it.
    private static bool IsMatrix(ShaderTypeInfo typeInfo) =>
        typeInfo.Rows > 1 || typeInfo.ParameterClass is ParameterClass.MatrixRows or ParameterClass.MatrixColumns;

    /// <summary>One register per column, or per row if row major.</summary>
    public static int MatrixRegisterCount(ShaderTypeInfo typeInfo)
    {
        return typeInfo.ParameterClass == ParameterClass.MatrixRows
            ? typeInfo.Rows
            : typeInfo.Columns;
    }

    /// <summary>
    /// The matrix row a run of components is, whole and in order; in a column major
    /// matrix it spans registers, one component each (as preshaders read rows).
    /// </summary>
    public (string Matrix, int Row)? TryGetMatrixRow(IList<HlslTreeNode> components)
    {
        if (components.Count < 2)
        {
            return null;
        }
        string matrix = null;
        int row = -1;
        int columns = 0;
        for (int i = 0; i < components.Count; i++)
        {
            if (components[i] is not RegisterInputNode input
                || TryGetMatrixRegister(input.RegisterComponentKey.RegisterKey) is not (ShaderTypeInfo type, string name, int register))
            {
                return null;
            }
            int component = input.RegisterComponentKey.ComponentIndex;
            (int elementRow, int elementColumn) = type.ParameterClass == ParameterClass.MatrixRows
                ? (register, component)
                : (component, register);
            if (elementColumn != i)
            {
                return null;
            }
            if (i == 0)
            {
                (matrix, row, columns) = (name, elementRow, type.Columns);
            }
            else if (name != matrix || elementRow != row)
            {
                return null;
            }
        }
        return components.Count == columns ? (matrix, row) : null;
    }

    /// <summary>
    /// The matrix and column whose every row the components read in order, from
    /// the one register a column major matrix keeps that column in; null
    /// otherwise.
    /// </summary>
    public (string Matrix, int Column)? TryGetMatrixColumn(IList<HlslTreeNode> components)
    {
        if (components.Count < 2
            || components[0] is not RegisterInputNode first
            || TryGetMatrixRegister(first.RegisterComponentKey.RegisterKey) is not (ShaderTypeInfo type, string name, int register)
            || type.ParameterClass == ParameterClass.MatrixRows
            || type.Rows != components.Count)
        {
            return null;
        }
        for (int i = 0; i < components.Count; i++)
        {
            if (components[i] is not RegisterInputNode input
                || !input.RegisterComponentKey.RegisterKey.Equals(first.RegisterComponentKey.RegisterKey)
                || input.RegisterComponentKey.ComponentIndex != i)
            {
                return null;
            }
        }
        return (name, register);
    }

    /// <summary>
    /// HLSL subscripts by row, so a column register is reached through transpose;
    /// a row major register must not be.
    /// </summary>
    public static string MatrixRegisterName(ShaderTypeInfo typeInfo, string name, int register)
    {
        return typeInfo.ParameterClass == ParameterClass.MatrixRows
            ? $"{name}[{register}]"
            : $"transpose({name})[{register}]";
    }

    /// <summary>Name plus swizzle, except matrix registers (see MatrixRegisterComponents).</summary>
    public string GetRegisterComponents(RegisterComponentKey key, string swizzle)
    {
        // By the component's own declaration: a scalar packed after an int3x3's
        // rows (cb0[2].w) is in the matrix's register but not the matrix.
        if (key.RegisterKey is D3D10RegisterKey { OperandType: OperandType.ConstantBuffer }
            && FindConstantOfComponent(key) is { } component && !IsMatrix(component.TypeInfo))
        {
            return GetRegisterName(key) + swizzle;
        }
        return TryGetMatrixRegister(key.RegisterKey, key.ComponentIndex) is (ShaderTypeInfo typeInfo, string name, int register)
            ? MatrixRegisterComponents(typeInfo, name, register, swizzle)
            : GetRegisterName(key) + swizzle;
    }

    /// <summary>
    /// The matrix (with element subscript), register and lane a node reads, if it
    /// is a register input of a matrix constant.
    /// </summary>
    public (string Matrix, ShaderTypeInfo TypeInfo, int Register, int Lane)? TryGetMatrixRegisterLane(HlslTreeNode node)
    {
        if (node is not RegisterInputNode input)
        {
            return null;
        }
        RegisterComponentKey key = input.RegisterComponentKey;
        // As GetRegisterComponents asks: a scalar packed after a matrix's rows is
        // in its register but not the matrix.
        if (key.RegisterKey is D3D10RegisterKey { OperandType: OperandType.ConstantBuffer }
            && FindConstantOfComponent(key) is { } component && !IsMatrix(component.TypeInfo))
        {
            return null;
        }
        return TryGetMatrixRegister(key.RegisterKey, key.ComponentIndex) is (ShaderTypeInfo type, string name, int register)
            ? (name, type, register, key.ComponentIndex)
            : null;
    }

    /// <summary>
    /// The matrix (with element subscript) a constant register belongs to and which
    /// of its registers it is. For a cbuffer, RegisterIndex is the buffer, so the
    /// offset comes from VariableOffset.
    /// </summary>
    /// <param name="componentIndex">The component read, for a one-register matrix
    /// packed after a scalar (`float x; float2x1 m;` puts m at c0.yz).</param>
    private (ShaderTypeInfo TypeInfo, string Name, int Register)? TryGetMatrixRegister(
        RegisterKey registerKey, int? componentIndex = null)
    {
        int registerOffset;
        ConstantDeclaration declaration;
        if (registerKey is D3D9RegisterKey
            {
                Type: RegisterType.Const or RegisterType.ConstInt or RegisterType.ConstBool
            })
        {
            declaration = FindConstant(registerKey);
            if (declaration == null || !IsMatrix(declaration.TypeInfo))
            {
                return null;
            }
            registerOffset = registerKey.Number - declaration.RegisterIndex;
        }
        else if (registerKey is D3D10RegisterKey
            {
                OperandType: OperandType.ConstantBuffer
            } d3d10RegisterKey)
        {
            declaration = (componentIndex is int component ? FindConstant(d3d10RegisterKey, component) : null)
                ?? FindConstant(registerKey);
            if (declaration == null || !IsMatrix(declaration.TypeInfo)
                || d3d10RegisterKey.ConstantBufferOffset == null)
            {
                return null;
            }
            int variableRegister = declaration is D3D10ConstantDeclaration d3d10Declaration
                ? d3d10Declaration.VariableOffset / ConstantRegisterSizeInBytes
                : declaration.RegisterIndex;
            registerOffset = d3d10RegisterKey.ConstantBufferOffset.Value - variableRegister;
        }
        else
        {
            return null;
        }

        string name = declaration.Name;
        if (declaration.TypeInfo.NumElements > 1)
        {
            int registersPerElement = MatrixRegisterCount(declaration.TypeInfo);
            name += $"[{registerOffset / registersPerElement}]";
            registerOffset %= registersPerElement;
        }
        return (declaration.TypeInfo, name, registerOffset);
    }

    /// <summary>
    /// One component of a column major register is written `m[0][1]` rather than
    /// `transpose(m)[1].x`. Several components, or a row major register, keep the
    /// swizzle form.
    /// </summary>
    public static string MatrixRegisterComponents(
        ShaderTypeInfo typeInfo, string name, int register, string swizzle)
    {
        int component = swizzle.Length == 2 && swizzle[0] == '.'
            ? "xyzw".IndexOf(swizzle[1])
            : -1;
        return typeInfo.ParameterClass != ParameterClass.MatrixRows && component >= 0
            ? $"{name}[{component}][{register}]"
            : MatrixRegisterName(typeInfo, name, register) + swizzle;
    }

    // In SM3 a scalar or vector member never shares its register.
    private static int GetD3D9MemberRegisterCount(ShaderTypeInfo typeInfo)
    {
        int elements = Math.Max(typeInfo.NumElements, 1);
        if (typeInfo.MemberInfo != null)
        {
            int registers = 0;
            foreach (ShaderStructMemberInfo member in typeInfo.MemberInfo)
            {
                registers += GetD3D9MemberRegisterCount(member.TypeInfo);
            }
            return registers * elements;
        }
        if (typeInfo.Rows > 1)
        {
            return MatrixRegisterCount(typeInfo) * elements;
        }
        return elements;
    }

    // The struct member a cbuffer register component falls in, and its width.
    private static bool TryGetStructMember(
        ConstantDeclaration declaration,
        D3D10RegisterKey registerKey,
        int componentIndex,
        out string element,
        out int memberWidth,
        out int componentBase)
    {
        element = null;
        memberWidth = 4;
        componentBase = 0;
        if (declaration.TypeInfo.MemberInfo == null
            || declaration is not D3D10ConstantDeclaration d3d10Declaration
            || registerKey.ConstantBufferOffset == null)
        {
            return false;
        }

        // Rounds a part-used register up: a 72 byte element takes 5 registers.
        int registersPerElement = d3d10Declaration.RegistersPerElement;
        int registerOffset = registerKey.ConstantBufferOffset.Value
            - d3d10Declaration.VariableOffset / ConstantRegisterSizeInBytes;
        int elementIndex = registerOffset / registersPerElement;
        // In floats.
        int target = (registerOffset % registersPerElement) * 4 + componentIndex;

        string variable = declaration.TypeInfo.NumElements > 1
            ? $"{declaration.Name}[{elementIndex}]"
            : declaration.Name;
        if (!TryGetMemberAccessAtOffset(
                declaration.TypeInfo, variable, target, 0, out StructMemberAccess access))
        {
            return false;
        }
        // Narrow a matrix member to the row this register holds.
        if (access.IsMatrix)
        {
            int row = (target - access.StartOffset) / 4;
            element = access.MatrixRow(row);
            memberWidth = access.MatrixRowWidth;
            return true;
        }
        element = access.Name;
        memberWidth = access.Width;
        componentBase = access.ComponentBase;
        return true;
    }

    /// <summary>
    /// What a tbuffer load of one register reads: the variable starting there,
    /// or the member of a struct variable the register falls in (`var.res.foo`).
    /// Null when nothing there can be named.
    /// </summary>
    public string TextureBufferRegisterName(string bufferName, int register)
    {
        foreach (D3D10ConstantDeclaration variable in ConstantDeclarations.OfType<D3D10ConstantDeclaration>()
            .Where(d => d.IsTextureBuffer && d.BufferName == bufferName))
        {
            int first = variable.VariableOffset / ConstantRegisterSizeInBytes;
            if (variable.TypeInfo.MemberInfo == null || variable.TypeInfo.NumElements > 1)
            {
                if (first == register)
                {
                    return variable.Name;
                }
                continue;
            }
            int last = (variable.VariableOffset + variable.VariableSize - 1) / ConstantRegisterSizeInBytes;
            if (register < first || register > last)
            {
                continue;
            }
            // A struct: the member the register's first lane is, read whole.
            return variable.VariableOffset % ConstantRegisterSizeInBytes == 0
                && TryGetStructMemberAt(variable, variable.Name, register - first, 0, out StructMemberAccess member)
                && member.ComponentBase == 0 && !member.IsMatrix && member.TypeInfo.NumElements <= 1
                    ? member.Name
                    : null;
        }
        return null;
    }

    /// <summary>
    /// For an element picked at run time: `instances[id]` read as cb0[r0.x + 5],
    /// where 5 is the register within the element.
    /// </summary>
    public static bool TryGetStructMemberAt(
        ConstantDeclaration declaration,
        string element,
        int registerWithinElement,
        int componentIndex,
        out StructMemberAccess member)
    {
        member = null;
        if (declaration.TypeInfo.MemberInfo == null)
        {
            return false;
        }
        int target = registerWithinElement * 4 + componentIndex;
        return TryGetMemberAccessAtOffset(declaration.TypeInfo, element, target, 0, out member);
    }

    /// <summary>
    /// A relative read into a struct variable that is not an array itself: the
    /// first array member reached at the register is subscripted with the dynamic
    /// element (`rig.bones[b]`, from an index counting that member's registers),
    /// then the remainder picks the member inside. The register within that
    /// element is returned for a matrix row.
    /// </summary>
    public static bool TryGetIndexedStructMember(ShaderTypeInfo typeInfo, string name, int register,
        int componentIndex, Func<int, string> elementOfStride,
        out StructMemberAccess member, out int registerInElement)
    {
        member = null;
        registerInElement = 0;
        if (typeInfo.MemberInfo == null)
        {
            return false;
        }
        int target = register * 4 + componentIndex;
        int offset = 0;
        bool placed = HasMemberOffsets(typeInfo);
        foreach (ShaderStructMemberInfo info in typeInfo.MemberInfo)
        {
            int width = GetTypeWidth(info.TypeInfo);
            if (placed)
            {
                offset = info.ByteOffset / 4;
            }
            if (target >= MemberEnd(typeInfo, info, offset, width, placed))
            {
                offset += width;
                continue;
            }
            int within = target - offset;
            string memberName = MemberPath(name, info);
            int elements = Math.Max(info.TypeInfo.NumElements, 1);
            if (elements <= 1)
            {
                // A struct member: the array may be further in.
                return info.TypeInfo.MemberInfo != null
                    && TryGetIndexedStructMember(info.TypeInfo, memberName, within / 4, within % 4,
                        elementOfStride, out member, out registerInElement);
            }
            int stride = width / elements;
            if (stride % 4 != 0)
            {
                return false;
            }
            string element = elementOfStride(stride / 4);
            if (within / stride != 0)
            {
                element = OffsetIndex(element, within / stride);
            }
            memberName += $"[{element}]";
            int inElement = within % stride;
            registerInElement = inElement / 4;
            if (info.TypeInfo.MemberInfo != null)
            {
                return TryGetMemberAccessAtOffset(info.TypeInfo, memberName, inElement, 0, out member);
            }
            member = new StructMemberAccess(memberName, info.TypeInfo, 0);
            return true;
        }
        return false;
    }

    private static bool TryGetMemberAccessAtOffset(
        ShaderTypeInfo typeInfo, string name, int target, int start, out StructMemberAccess member)
    {
        member = null;
        int offset = 0;
        bool placed = HasMemberOffsets(typeInfo);
        foreach (ShaderStructMemberInfo info in typeInfo.MemberInfo)
        {
            int width = GetTypeWidth(info.TypeInfo);
            if (placed)
            {
                offset = info.ByteOffset / 4;
            }
            if (target < MemberEnd(typeInfo, info, offset, width, placed))
            {
                string memberName = MemberPath(name, info);
                int elements = Math.Max(info.TypeInfo.NumElements, 1);
                int elementStart = offset;
                // An array member starts where the element does, which is what a
                // swizzle is rebased onto.
                if (elements > 1)
                {
                    int stride = width / elements;
                    memberName += $"[{(target - offset) / stride}]";
                    elementStart += (target - offset) / stride * stride;
                }
                if (info.TypeInfo.MemberInfo != null)
                {
                    return TryGetMemberAccessAtOffset(
                        info.TypeInfo, memberName, target - elementStart,
                        start + elementStart, out member);
                }
                member = new StructMemberAccess(memberName, info.TypeInfo, start + elementStart);
                return true;
            }
            offset += width;
        }
        return false;
    }

    /// <summary>
    /// Whether the reflection placed the members (a DXBC struct does; a constant
    /// table's members all read 0). Packing puts a struct member, or a vector that
    /// would cross a register, at the next register, which widths alone miss.
    /// </summary>
    private static bool HasMemberOffsets(ShaderTypeInfo typeInfo) =>
        typeInfo.MemberInfo.Any(member => member.ByteOffset != 0);

    // Where a member's floats end: a placed one at the next member, as the next
    // may pack into a struct's unused tail (`float2 e` at 20 after a struct at 16).
    private static int MemberEnd(ShaderTypeInfo typeInfo, ShaderStructMemberInfo member,
        int offset, int width, bool placed)
    {
        int index = typeInfo.MemberInfo.IndexOf(member);
        return placed && index + 1 < typeInfo.MemberInfo.Count
            ? Math.Min(offset + width, typeInfo.MemberInfo[index + 1].ByteOffset / 4)
            : offset + width;
    }

    /// <summary>
    /// A derived struct's base, held as a first member named $super: its members
    /// are the derived struct's own (`b.a`, not `b.$super.a`).
    /// </summary>
    public static bool IsBaseMember(ShaderStructMemberInfo member) =>
        member.Name == "$super" && member.TypeInfo.MemberInfo != null;

    private static string MemberPath(string name, ShaderStructMemberInfo member) =>
        IsBaseMember(member) ? name : $"{name}.{member.Name}";

    // Floats a type occupies in a cbuffer. A struct is rounded up to a register.
    private static int GetTypeWidth(ShaderTypeInfo typeInfo)
    {
        int elements = Math.Max(typeInfo.NumElements, 1);
        if (typeInfo.MemberInfo == null)
        {
            // Whole registers per column (per row if row major), padding included.
            if (typeInfo.Rows > 1)
            {
                int registers = typeInfo.ParameterClass == ParameterClass.MatrixRows
                    ? typeInfo.Rows
                    : typeInfo.Columns;
                return registers * 4 * elements;
            }
            int element = typeInfo.Rows * typeInfo.Columns;
            // Each array element starts a register: `float2 pair[2]` takes two.
            return elements > 1 ? (element + 3) / 4 * 4 * elements : element;
        }

        int size = 0;
        foreach (ShaderStructMemberInfo member in typeInfo.MemberInfo)
        {
            size += GetTypeWidth(member.TypeInfo);
        }
        return (size + 3) / 4 * 4 * elements;
    }

    private static string GetConstantBufferName(
        ConstantDeclaration declaration, D3D10RegisterKey registerKey)
    {
        if (declaration.TypeInfo.NumElements <= 1 || registerKey.ConstantBufferOffset == null)
        {
            return declaration.Name;
        }
        int variableRegister = declaration is D3D10ConstantDeclaration d3d10Declaration
            ? d3d10Declaration.VariableOffset / ConstantRegisterSizeInBytes
            : declaration.RegisterIndex;
        return $"{declaration.Name}[{registerKey.ConstantBufferOffset.Value - variableRegister}]";
    }

    // In registers: cb0[r0.x + 1] against an array at register 1 is arr[r0.x].
    public int GetConstantBufferElementOffset(
        D3D10RegisterKey registerKey, ConstantDeclaration declaration)
    {
        int variableRegister = declaration is D3D10ConstantDeclaration d3d10Declaration
            ? d3d10Declaration.VariableOffset / ConstantRegisterSizeInBytes
            : declaration.RegisterIndex;
        return (registerKey.ConstantBufferOffset ?? 0) - variableRegister;
    }

    /// <summary>
    /// Where a packed constant starts (a float3 after a float: 1), for rebasing its
    /// swizzle.
    /// </summary>
    public int GetConstantComponentBase(RegisterComponentKey registerComponentKey)
    {
        if (registerComponentKey.RegisterKey is not D3D10RegisterKey registerKey
            || registerKey.OperandType != OperandType.ConstantBuffer)
        {
            return 0;
        }

        ConstantDeclaration declaration = FindConstant(
            registerKey, registerComponentKey.ComponentIndex);
        if (declaration is not D3D10ConstantDeclaration d3d10)
        {
            return 0;
        }
        // Struct members are packed like plain variables; rebase onto the member.
        if (declaration.TypeInfo.ParameterClass == ParameterClass.Struct)
        {
            return TryGetStructMember(declaration, registerKey,
                registerComponentKey.ComponentIndex, out _, out _, out int memberBase)
                ? memberBase
                : 0;
        }
        // An array is named by element, which carries its own offset.
        if (declaration.TypeInfo.NumElements > 1)
        {
            return 0;
        }
        // A double vector spills into the next register (double4 is cb0[0..1].xyzw),
        // so the base counts back from the register being read; it may be negative.
        if (declaration.TypeInfo.ParameterType == ParameterType.Double)
        {
            return (d3d10.VariableOffset
                - registerKey.ConstantBufferOffset.Value * ConstantRegisterSizeInBytes) / 4;
        }
        return d3d10.VariableOffset % ConstantRegisterSizeInBytes / 4;
    }

    /// <summary>2 for a double (double2's .y is at .zw), else 1.</summary>
    public int GetConstantComponentsPerElement(RegisterComponentKey registerComponentKey)
    {
        if (registerComponentKey.RegisterKey is not D3D10RegisterKey registerKey
            || registerKey.OperandType != OperandType.ConstantBuffer)
        {
            return 1;
        }
        ConstantDeclaration declaration = FindConstant(
            registerKey, registerComponentKey.ComponentIndex);
        return declaration?.TypeInfo.ParameterType == ParameterType.Double ? 2 : 1;
    }

    public string GetRegisterName(RegisterComponentKey registerComponentKey)
    {
        if (registerComponentKey.RegisterKey is D3D10RegisterKey d3d10RegisterKey
            && d3d10RegisterKey.OperandType == OperandType.ConstantBuffer)
        {
            ConstantDeclaration declaration = FindConstant(
                d3d10RegisterKey, registerComponentKey.ComponentIndex);
            if (declaration != null && TryGetStructMember(
                declaration, d3d10RegisterKey, registerComponentKey.ComponentIndex,
                out string member, out _, out _))
            {
                return member;
            }
            if (declaration != null && declaration.TypeInfo.Rows == 1 && !IsMatrix(declaration.TypeInfo))
            {
                return GetConstantBufferName(declaration, d3d10RegisterKey);
            }
            // A matrix sharing its register with a scalar before it (c0.yz).
            if (declaration != null && IsMatrix(declaration.TypeInfo)
                && TryGetMatrixRegister(d3d10RegisterKey, registerComponentKey.ComponentIndex)
                    is (ShaderTypeInfo matrix, string matrixName, int matrixRegister))
            {
                return MatrixRegisterName(matrix, matrixName, matrixRegister);
            }
        }
        if (registerComponentKey.RegisterKey is D3D10RegisterKey inputRegisterKey
            && inputRegisterKey.OperandType is OperandType.Input or OperandType.OutputControlPoint)
        {
            RegisterDeclaration inputDeclaration = FindInputDeclaration(
                inputRegisterKey, registerComponentKey.ComponentIndex);
            if (inputDeclaration != null)
            {
                if (inputRegisterKey.OperandType == OperandType.OutputControlPoint)
                {
                    return $"{OutputPatchName}[{inputRegisterKey.GSVertex}].{inputDeclaration.Name}";
                }
                if (inputRegisterKey.GSVertex.HasValue)
                {
                    return $"{InputArrayName}[{inputRegisterKey.GSVertex}].{InputFieldName(inputDeclaration)}";
                }
                // The first element of an input array read by itself.
                string inputName = inputRegisterKey.OperandType == OperandType.Input
                    ? InputFieldName(inputDeclaration)
                    : inputDeclaration.Name;
                return MethodInputRegisters.Count == 1 || NamesInputsAsParameters
                    ? inputName
                    : InputVariableName + "." + inputName;
            }
        }
        if (registerComponentKey.RegisterKey.IsOutput)
        {
            RegisterDeclaration outputDeclaration = FindOutputDeclaration(
                registerComponentKey.RegisterKey, registerComponentKey.ComponentIndex);
            if (outputDeclaration != null)
            {
                return NamesOutputsAsParameters
                    ? OutputFieldName(outputDeclaration)
                    : HasOutputStruct
                    ? StreamVariableName((registerComponentKey.RegisterKey as D3D10RegisterKey)?.Stream)
                        + "." + OutputFieldName(outputDeclaration)
                    : StreamVariableName((registerComponentKey.RegisterKey as D3D10RegisterKey)?.Stream);
            }
        }
        return GetRegisterName(registerComponentKey.RegisterKey);
    }

    /// <summary>
    /// Whether an if writes an output on one branch only, and the other branch
    /// leaves it unwritten or as it was before the if: no single expression can
    /// be returned for it.
    /// </summary>
    public bool WritesOutputOnSomePaths { get; set; }

    /// <summary>
    /// A hull shader's control points the patch constant function reads as an
    /// OutputPatch: the control point function must return that struct, even
    /// for one output (X3659).
    /// </summary>
    public bool ReturnsControlPointStruct { get; set; }

    private string _outputVariableName;

    /// <summary>"o", unless a global already has that name.</summary>
    public string OutputVariableName => _outputVariableName ??= UnusedName("o");

    /// <summary>
    /// A geometry shader always writes a struct to its stream. A lone output
    /// array is a struct member too: a function cannot return an array. So is
    /// an output only some paths write, written where it is.
    /// </summary>
    public bool HasOutputStruct =>
        MethodOutputRegisters.Count > 1
        || WritesOutputOnSomePaths
        || ReturnsControlPointStruct
        || MethodOutputRegisters.Any(output => output.ArrayLength > 1)
        || _shaderModel.Type == ShaderType.Geometry
        || NamesOutputsAsParameters;

    private string _inputVariableName;

    public string InputVariableName => _inputVariableName ??= UnusedName("i");

    /// <summary>
    /// A parameter named as a constant or resource (`a` from semantic A beside a
    /// cbuffer's `a`) would hide it: it takes a trailing underscore instead. A
    /// struct's fields are named through the struct and clash with nothing.
    /// </summary>
    public void RenameSignatureClashes()
    {
        IEnumerable<RegisterDeclaration> parameters =
            (MethodInputRegisters.Count == 1 ? MethodInputRegisters : [])
            .Concat(NamesOutputsAsParameters ? MethodOutputRegisters : []);
        foreach (RegisterDeclaration declaration in parameters)
        {
            if (declaration.NameOverride == null && declaration.Semantic != null
                && UnusedName(declaration.Name) is string unused && unused != declaration.Name)
            {
                declaration.NameOverride = unused;
            }
        }
    }

    private string UnusedName(string preferred)
    {
        var taken = new HashSet<string>();
        foreach (ConstantDeclaration declaration in ConstantDeclarations)
        {
            taken.Add(declaration.Name);
        }
        foreach (ResourceDefinition resource in ResourceDefinitions)
        {
            taken.Add(resource.Name);
        }
        string name = preferred;
        while (taken.Contains(name))
        {
            name += "_";
        }
        return name;
    }

    /// <summary>
    /// Temps main passes to a linkage method, by width: inside a body they are its
    /// parameters, named as the register (the instruction writer reads them so).
    /// </summary>
    public Dictionary<RegisterKey, int> LinkageTempParameters { get; } = [];

    public static string LinkageTempParameterName(RegisterKey register) => $"r{register.Number}";

    public string GetRegisterName(RegisterKey registerKey)
    {
        if (LinkageTempParameters.ContainsKey(registerKey))
        {
            return LinkageTempParameterName(registerKey);
        }
        if (registerKey.IsOutput)
        {
            var decl = RegisterDeclarations[registerKey];
            return NamesOutputsAsParameters
                ? OutputFieldName(decl)
                : HasOutputStruct
                ? OutputVariableName + "." + OutputFieldName(decl)
                : OutputVariableName;
        }
        if (registerKey is D3D9RegisterKey d3D9RegisterKey)
        {
            var decl = RegisterDeclarations[registerKey];
            switch (d3D9RegisterKey.Type)
            {
                // A ps_2_0 texture register is an ordinary input.
                case RegisterType.Texture:
                case RegisterType.Input:
                case RegisterType.MiscType:
                    return (MethodInputRegisters.Count == 1)
                        ? decl.Name
                        : (InputVariableName + "." + decl.Name);
                case RegisterType.Const:
                case RegisterType.ConstInt:
                case RegisterType.ConstBool:
                    var constDecl = FindConstant(registerKey);
                    if (constDecl.TypeInfo.Rows == 1)
                    {
                        if (constDecl.TypeInfo.NumElements > 1)
                        {
                            int element = (registerKey.Number - constDecl.RegisterIndex)
                                / Math.Max(constDecl.RegistersPerElement, 1);
                            return $"{constDecl.Name}[{element}]";
                        }
                        return constDecl.Name;
                    }
                    (ShaderTypeInfo d3d9Matrix, string d3d9Name, int d3d9Register) =
                        TryGetMatrixRegister(registerKey).Value;
                    return MatrixRegisterName(d3d9Matrix, d3d9Name, d3d9Register);
                case RegisterType.Temp:
                    return "r" + registerKey.Number;
                case RegisterType.Sampler:
                    ConstantDeclaration samplerDecl = FindConstant(registerKey);
                    if (samplerDecl != null)
                    {
                        return samplerDecl.Name;
                    }
                    else
                    {
                        throw new NotImplementedException();
                    }
                case RegisterType.Loop:
                    return "aL";
                default:
                    throw new NotImplementedException();
            }
        }
        else if (registerKey is D3D10RegisterKey d3d10RegisterKey)
        {
            switch (d3d10RegisterKey.OperandType)
            {
                case OperandType.ConstantBuffer:
                    var declaration = FindConstant(registerKey);
                    if (declaration.TypeInfo.Rows == 1 && !IsMatrix(declaration.TypeInfo))
                    {
                        return GetConstantBufferName(declaration, d3d10RegisterKey);
                    }
                    (ShaderTypeInfo d3d10Matrix, string d3d10Name, int d3d10Register) =
                        TryGetMatrixRegister(registerKey).Value;
                    return MatrixRegisterName(d3d10Matrix, d3d10Name, d3d10Register);
                case OperandType.Immediate32:
                    return d3d10RegisterKey.Number.ToString();
                case OperandType.Input:
                    var decl = RegisterDeclarations[registerKey];
                    // Before the single-input shortcut: GS always reads the vertex array.
                    if (d3d10RegisterKey.GSVertex.HasValue)
                    {
                        return $"{InputArrayName}[{d3d10RegisterKey.GSVertex}].{InputFieldName(decl)}";
                    }
                    // The first element of an input array read by itself.
                    string inputName = InputFieldName(decl);
                    if (MethodInputRegisters.Count == 1 || NamesInputsAsParameters)
                    {
                        return inputName;
                    }
                    return InputVariableName + "." + inputName;
                case OperandType.InputThreadID:
                case OperandType.InputThreadGroupID:
                case OperandType.InputThreadIDInGroup:
                case OperandType.InputThreadIDInGroupFlattened:
                case OperandType.InputCoverageMask:
                case OperandType.InputInnerCoverage:
                    {
                        string threadName = RegisterDeclarations[registerKey].Name;
                        return MethodInputRegisters.Count == 1 ? threadName : InputVariableName + "." + threadName;
                    }
                case OperandType.InputPrimitiveID:
                case OperandType.InputGSInstanceID:
                case OperandType.InputDomainPoint:
                case OperandType.OutputControlPointID:
                    return RegisterDeclarations[registerKey].Name;
                // Named from the signature: tess factors are one array over registers.
                case OperandType.InputPatchConstant:
                    {
                        RegisterSignature signature =
                            RegisterDeclarations[registerKey].PatchConstantSignature;
                        string field = signature == null
                            ? RegisterDeclarations[registerKey].Name
                            : PatchConstants.Reference(signature, _shaderModel.PatchConstantSignatures);
                        // A hull shader's join phase reads back the struct it is filling.
                        string holder = _shaderModel.Type == ShaderType.Hull
                            ? OutputVariableName
                            : PatchConstants.ParameterName;
                        return $"{holder}.{field}";
                    }
                case OperandType.InputControlPoint:
                    return $"patch[{d3d10RegisterKey.GSVertex}]."
                        + RegisterDeclarations[registerKey].Name;
                case OperandType.Resource:
                    return ResourceDefinitions
                        .Where(d => d.ShaderInputType is D3DShaderInputType.Texture
                            or D3DShaderInputType.Structured or D3DShaderInputType.ByteAddress
                            or D3DShaderInputType.TBuffer)
                        .First(d => d.BindPoint == registerKey.Number)
                        .Name;
                case OperandType.Sampler:
                    return ResourceDefinitions
                        .Where(d => d.ShaderInputType == D3DShaderInputType.Sampler)
                        .First(d => d.BindPoint == registerKey.Number)
                        .Name;
                case OperandType.Temp:
                    return "r" + registerKey.Number;
                case OperandType.UnorderedAccessView:
                    return ResourceDefinitions
                        .Where(d => d.ShaderInputType is D3DShaderInputType.UavRWStructured
                            or D3DShaderInputType.UavRWByteAddress
                            or D3DShaderInputType.UavRWTyped
                            or D3DShaderInputType.UavAppendStructured
                            or D3DShaderInputType.UavConsumeStructured
                            or D3DShaderInputType.UavRWStucturedWithCounter)
                        .First(d => d.BindPoint == registerKey.Number)
                        .Name;
                case OperandType.ThreadGroupSharedMemory:
                    return GroupSharedName(registerKey.Number);
                default:
                    throw new NotImplementedException();
            }
        }
        throw new NotImplementedException();
    }

    public ConstantDeclaration FindConstant(RegisterInputNode register)
    {
        return FindConstant(register.RegisterComponentKey.RegisterKey);
    }

    /// <summary>
    /// By component where variables share a register, else by register (SM3, or
    /// a relative read).
    /// </summary>
    public ConstantDeclaration FindConstantOfComponent(RegisterComponentKey registerComponent)
    {
        return (registerComponent.RegisterKey is D3D10RegisterKey d3D10Key
            ? FindConstant(d3D10Key, registerComponent.ComponentIndex)
            : null) ?? FindConstant(registerComponent.RegisterKey);
    }

    /// <summary>
    /// From the constant or signature declaration; thread ids are uint. Unknown for
    /// temps and anything undeclared.
    /// </summary>
    /// <summary>An input declared bool (the front face), otherwise read as its uint.</summary>
    public bool IsBoolInput(RegisterComponentKey registerComponent) =>
        registerComponent.RegisterKey is D3D10RegisterKey { OperandType: OperandType.Input }
        && RegisterDeclarations.TryGetValue(registerComponent.RegisterKey, out RegisterDeclaration declaration)
        && declaration.IsBool;

    public DeclaredType GetDeclaredType(RegisterComponentKey registerComponent)
    {
        if (registerComponent.RegisterKey is D3D10RegisterKey d3D10Key
            && D3D10Instruction.IsThreadRegister(d3D10Key.OperandType))
        {
            return DeclaredType.Uint;
        }
        if (registerComponent.RegisterKey is D3D10RegisterKey { OperandType: OperandType.ImmediateConstantBuffer }
            && GetImmediateConstantBufferStruct() is ImmediateConstantBufferStruct table)
        {
            return table.IsInteger[registerComponent.RegisterKey.Number] ? DeclaredType.Int : DeclaredType.Float;
        }
        if (registerComponent.RegisterKey is D3D10RegisterKey { OperandType: OperandType.ImmediateConstantBuffer })
        {
            return ImmediateConstantBufferHoldsBits(registerComponent.RegisterKey.Number)
                ? DeclaredType.Int
                : DeclaredType.Float;
        }
        if (FindConstantOfComponent(registerComponent) is ConstantDeclaration constant)
        {
            // A struct's member at the lane read: `m.flags` is a uint in a struct
            // the type of which says nothing.
            ParameterType type = constant is D3D10ConstantDeclaration { TypeInfo.MemberInfo: { Count: > 0 } } variable
                && registerComponent.RegisterKey is D3D10RegisterKey { ConstantBufferOffset: int row }
                && ConstantMemberType(variable.TypeInfo,
                    row * 16 + registerComponent.ComponentIndex * 4 - variable.VariableOffset) is ParameterType memberType
                ? memberType
                : constant.TypeInfo.ParameterType;
            return type.FullPrecision() switch
            {
                ParameterType.Int => DeclaredType.Int,
                ParameterType.Uint => DeclaredType.Uint,
                ParameterType.Bool => DeclaredType.Bool,
                _ => DeclaredType.Float,
            };
        }
        if (RegisterDeclarations.TryGetValue(registerComponent.RegisterKey, out RegisterDeclaration declaration))
        {
            return declaration.ComponentType switch
            {
                1 => DeclaredType.Uint,
                2 => DeclaredType.Int,
                _ => declaration.IsInteger ? DeclaredType.Uint : DeclaredType.Float,
            };
        }
        return DeclaredType.Unknown;
    }

    /// <summary>
    /// The scalar type of a cbuffer struct's leaf member at a byte offset into it,
    /// or null. Packed as a cbuffer packs: an array's elements and a struct each
    /// start a 16-byte row.
    /// </summary>
    private static ParameterType? ConstantMemberType(ShaderTypeInfo type, int offset)
    {
        if (offset < 0)
        {
            return null;
        }
        if (type.MemberInfo is not { Count: > 0 } members)
        {
            return type.ParameterType;
        }
        if (type.NumElements > 1)
        {
            offset %= (ConstantStructSize(type) + 15) / 16 * 16;
        }
        ShaderStructMemberInfo member = members.Where(m => m.ByteOffset <= offset).MaxBy(m => m.ByteOffset);
        return member == null ? null : ConstantMemberType(member.TypeInfo, offset - member.ByteOffset);
    }

    // One element's bytes in a cbuffer, up to its last member's end.
    private static int ConstantStructSize(ShaderTypeInfo type)
    {
        return type.MemberInfo.Max(member => member.ByteOffset + ConstantSize(member.TypeInfo));
    }

    private static int ConstantSize(ShaderTypeInfo type)
    {
        int element = type.MemberInfo is { Count: > 0 }
            ? ConstantStructSize(type)
            : type.Rows > 1
                ? (GetMemberRegisterCount(type) - 1) * 16 + GetRegisterFloatCount(type) * 4
                : Math.Max(type.Columns, 1) * 4;
        int count = Math.Max(type.NumElements, 1);
        return count == 1 ? element : (count - 1) * ((element + 15) / 16 * 16) + element;
    }

    /// <summary>
    /// Where a buffer array's element, `bones[0]`, is named in a read of it, a
    /// whole name (`transpose(bones[0].m)[0]`); null unless once.
    /// </summary>
    public static int? ElementNamed(string read, string element)
    {
        var matches = System.Text.RegularExpressions.Regex.Matches(read,
            $@"(?<![\w.\]]){System.Text.RegularExpressions.Regex.Escape(element)}(?![\w\[])");
        return matches.Count == 1 ? matches[0].Index : null;
    }

    /// <summary>Null unless groupshared memory wider than one register.</summary>
    public (string Name, int Components, int ComponentBase)? ThreadGroupSharedMember(
        RegisterKey resourceKey, int byteOffset)
    {
        if (resourceKey is not D3D10RegisterKey { OperandType: OperandType.ThreadGroupSharedMemory }
            || !ThreadGroupSharedMemory.TryGetValue(resourceKey.Number,
                out (int Stride, int Elements) shared)
            || shared.Stride <= 16)
        {
            return null;
        }
        return ThreadGroupSharedMemberAt(shared.Stride, byteOffset);
    }

    /// <summary>
    /// The dword a groupshared atomic reaches in an element wider than one: a lane
    /// of a vector element (`g0[i].y`) or of a struct's member (`g0[i].m4.x`).
    /// Null for a dword element, raw memory, or memory addressed by dword.
    /// </summary>
    public string ThreadGroupSharedLane(RegisterKey resourceKey, string element, int byteOffset)
    {
        if (resourceKey is not D3D10RegisterKey { OperandType: OperandType.ThreadGroupSharedMemory }
            || RawThreadGroupSharedMemory.Contains(resourceKey.Number)
            || DwordAddressedThreadGroupSharedMemory.Contains(resourceKey.Number)
            || !ThreadGroupSharedMemory.TryGetValue(resourceKey.Number, out (int Stride, int Elements) shared)
            || shared.Stride <= 4)
        {
            return null;
        }
        if (ThreadGroupSharedMember(resourceKey, byteOffset) is var (name, components, componentBase))
        {
            return components == 1
                ? $"{element}.{name}"
                : $"{element}.{name}.{"xyzw"[componentBase]}";
        }
        return $"{element}.{"xyzw"[byteOffset / 4]}";
    }

    /// <summary>
    /// The lanes a groupshared store writes where it leaves some of its vector
    /// (`g0[i].xy` of a uint3), or "" where it writes it whole or the element is a
    /// dword. Relative to the struct member where the element is a struct.
    /// </summary>
    /// <summary>
    /// The lanes a store writes of a structured buffer's vector element, `.xyz`
    /// of a float4; "" when it writes the whole element or the element is not
    /// a plain vector.
    /// </summary>
    public string StructuredVectorStoreMask(RegisterKey resourceKey, int byteOffset, IList<int> components)
    {
        // A matrix element takes its elements' names: a vector cannot be assigned
        // to the whole matrix, and a store writes at most four of its dwords.
        if (StructuredMatrixSwizzle(resourceKey, byteOffset, components) is string matrixLanes)
        {
            return matrixLanes;
        }
        if (FindStructuredElementType(resourceKey) is not ShaderTypeInfo
            {
                MemberInfo: null, Rows: <= 1, NumElements: <= 1, Columns: > 1,
                // A double takes two dwords a lane: its stores stay whole.
                ParameterType: not ParameterType.Double,
            } element)
        {
            return "";
        }
        int[] lanes = [.. components.Select(c => byteOffset / 4 + c)];
        return lanes.SequenceEqual(Enumerable.Range(0, element.Columns))
            ? ""
            : "." + string.Concat(lanes.Select(lane => "xyzw"[lane]));
    }

    public string ThreadGroupSharedStoreMask(RegisterKey resourceKey, int byteOffset, IList<int> components)
    {
        if (resourceKey is not D3D10RegisterKey { OperandType: OperandType.ThreadGroupSharedMemory }
            || RawThreadGroupSharedMemory.Contains(resourceKey.Number)
            || DwordAddressedThreadGroupSharedMemory.Contains(resourceKey.Number)
            || !ThreadGroupSharedMemory.TryGetValue(resourceKey.Number, out (int Stride, int Elements) shared)
            || shared.Stride <= 4)
        {
            return "";
        }
        (int width, int first) = ThreadGroupSharedMember(resourceKey, byteOffset) is var (_, members, memberBase)
            ? (members, memberBase)
            : (shared.Stride / 4, byteOffset / 4);
        int[] lanes = [.. components.Select(c => first + c)];
        return lanes.SequenceEqual(Enumerable.Range(0, width))
            ? ""
            : "." + string.Concat(lanes.Select(lane => "xyzw"[lane]));
    }

    public ConstantDeclaration FindConstant(RegisterSet set, int index)
    {
        return ConstantDeclarations.FirstOrDefault(c =>
        {
            D3D9ConstantDeclaration d3D9ConstantDeclaration = (c as D3D9ConstantDeclaration);
            return d3D9ConstantDeclaration.RegisterSet == set &&
                d3D9ConstantDeclaration.ContainsIndex(index);
        });
    }

    private string _temporaryPrefix;

    /// <summary>"t", unless a global is named t + digits (e.g. `sampler2D t0`).</summary>
    public string TemporaryPrefix
    {
        get
        {
            if (_temporaryPrefix != null)
            {
                return _temporaryPrefix;
            }
            HashSet<string> taken =
            [
                .. ConstantDeclarations.Select(d => d.Name),
                .. ResourceDefinitions.Select(d => d.Name),
            ];
            _temporaryPrefix = "t";
            while (taken.Any(name => IsPrefixedNumber(name, _temporaryPrefix)))
            {
                _temporaryPrefix += "_";
            }
            return _temporaryPrefix;
        }
    }

    private static bool IsPrefixedNumber(string name, string prefix)
    {
        return name.Length > prefix.Length
            && name.StartsWith(prefix, StringComparison.Ordinal)
            && name.Skip(prefix.Length).All(char.IsAsciiDigit);
    }

    public ConstantDeclaration FindConstant(RegisterKey registerKey)
    {
        if (registerKey is D3D10RegisterKey d3D10RegisterKey)
        {
            if (d3D10RegisterKey.OperandType == OperandType.ConstantBuffer)
            {
                const int RegisterSize = 4 * sizeof(float);
                int expectedOffset = (int)d3D10RegisterKey.ConstantBufferOffset * RegisterSize;
                ConstantDeclaration declaration = ConstantDeclarations.FirstOrDefault(d =>
                {
                    // A tbuffer variable has a register index too, but binds to t#;
                    // an interface variable sits in $ThisPointer, not in cb#.
                    if (d is D3D10ConstantDeclaration { IsTextureBuffer: true }
                        or D3D10ConstantDeclaration { BufferName: "$ThisPointer" })
                    {
                        return false;
                    }
                    if (d.RegisterIndex != d3D10RegisterKey.Number)
                    {
                        return false;
                    }
                    // Overlapping the register anywhere: packoffset(c0.z) starts mid-way.
                    // The first of several is taken; per component, see the overload.
                    var constant = d as D3D10ConstantDeclaration;
                    return constant.VariableOffset < expectedOffset + RegisterSize
                        && expectedOffset < constant.VariableOffset + constant.VariableSize;
                });
                // Null for a register packoffset left empty; callers handle it.
                return declaration;
            }
            return null;
        }
        return FindConstant(registerKey as D3D9RegisterKey);
    }

    // By component, so packed scalars resolve to the right declaration.
    public ConstantDeclaration FindConstant(D3D10RegisterKey registerKey, int componentIndex)
    {
        if (registerKey.OperandType != OperandType.ConstantBuffer
            || registerKey.ConstantBufferOffset == null)
        {
            return null;
        }

        int expectedOffset = registerKey.ConstantBufferOffset.Value * 4 * sizeof(float)
            + componentIndex * sizeof(float);
        return ConstantDeclarations.FirstOrDefault(d =>
            d.RegisterIndex == registerKey.Number
            && d is D3D10ConstantDeclaration constant
            && !constant.IsTextureBuffer
            && constant.BufferName != "$ThisPointer"
            && constant.VariableOffset <= expectedOffset
            && expectedOffset < constant.VariableOffset + constant.VariableSize);
    }

    public ConstantDeclaration FindConstant(D3D9RegisterKey registerKey)
    {
        RegisterSet? registerSet = registerKey.Type switch
        {
            RegisterType.Const => RegisterSet.Float4,
            RegisterType.ConstInt => RegisterSet.Int4,
            RegisterType.ConstBool => RegisterSet.Bool,
            RegisterType.Sampler => RegisterSet.Sampler,
            _ => null,
        };
        if (registerSet == null)
        {
            return null;
        }

        // Register numbers are per set: s0 and c0 differ.
        return ConstantDeclarations.FirstOrDefault(c =>
            c is D3D9ConstantDeclaration declaration
            && declaration.RegisterSet == registerSet
            && declaration.ContainsIndex(registerKey.Number));
    }

    // A def read through a0 or aL is a literal array rather than a folded constant.
    public void MarkIndexedConstant(RegisterKey registerKey)
    {
        if (registerKey is D3D9RegisterKey d3D9RegisterKey
            && d3D9RegisterKey.Type == RegisterType.Const)
        {
            _indexedConstants.Add(d3D9RegisterKey.Number);
            _constantArrays = null;
        }
    }

    public ConstantArray FindConstantArray(RegisterKey registerKey)
    {
        if (registerKey is not D3D9RegisterKey d3D9RegisterKey
            || d3D9RegisterKey.Type != RegisterType.Const)
        {
            return null;
        }
        return ConstantArrays.FirstOrDefault(a => a.Contains(d3D9RegisterKey.Number));
    }

    public IReadOnlyList<ConstantArray> ConstantArrays => _constantArrays ??= BuildConstantArrays();

    private List<ConstantArray> BuildConstantArrays()
    {
        var byIndex = new Dictionary<int, ConstantRegister>();
        foreach (ConstantRegister definition in ConstantDefinitions)
        {
            byIndex[definition.RegisterIndex] = definition;
        }

        // A constant offset folded into the index may put the subscripted register
        // mid-array, so walk backwards to the run's start.
        var starts = new SortedSet<int>();
        foreach (int indexed in _indexedConstants)
        {
            if (!byIndex.ContainsKey(indexed))
            {
                continue;
            }
            int start = indexed;
            while (byIndex.ContainsKey(start - 1))
            {
                start--;
            }
            starts.Add(start);
        }

        var arrays = new List<ConstantArray>();
        foreach (int start in starts)
        {
            var registers = new List<ConstantRegister>();
            for (int i = start; byIndex.TryGetValue(i, out ConstantRegister register); i++)
            {
                registers.Add(register);
            }
            arrays.Add(new ConstantArray(start, registers, LocalNamePrefix));
        }
        return arrays;
    }

    public string GroupSharedName(int register)
    {
        return $"{LocalNamePrefix}g{register}";
    }

    public ConstantIntRegister FindConstantIntRegister(int index)
    {
        return ConstantIntDefinitions.FirstOrDefault(c => c.RegisterIndex == index);
    }

    public void DeclareRegister(D3D9RegisterKey registerKey, int writeMask)
    {
        var registerDeclaration = CreateRegisterDeclarationFromRegisterKey(registerKey, ResultModifier.None, writeMask);
        // Two constant table names can share one register; the register is declared once.
        RegisterDeclarations.TryAdd(registerKey, registerDeclaration);
    }

    private const int ConstantRegisterSizeInBytes = 4 * sizeof(float);

    public void DeclareRegister(D3D10RegisterKey registerKey, int writeMask)
    {
        if (registerKey.IsConstant)
        {
            // Every variable packed into the register. Offset is the variable's index
            // in the buffer, not a register, so VariableOffset is used.
            foreach (D3D10ConstantDeclaration declaration in _shaderModel.ConstantDeclarations
                .Where(d => d.RegisterIndex == registerKey.Number
                    && d.VariableOffset / ConstantRegisterSizeInBytes == registerKey.ConstantBufferOffset))
            {
                if (!ConstantDeclarations.Contains(declaration))
                {
                    ConstantDeclarations.Add(declaration);
                }
            }
        }
        else if (registerKey.OperandType == OperandType.Sampler)
        {
            var definition = _shaderModel.ResourceDefinitions
                .Where(d => d.ShaderInputType == D3DShaderInputType.Sampler)
                .FirstOrDefault(d => d.BindPoint == registerKey.Number);
            if (definition != null)
            {
                ResourceDefinitions.Add(definition);
            }
        }
        var registerDeclaration = CreateRegisterDeclarationFromRegisterKey(registerKey, writeMask);
        RegisterDeclarations.Add(registerKey, registerDeclaration);
    }

    /// <summary>t and u registers number separately; the operand type picks which.</summary>
    public ResourceDefinition GetTextureDefinition(RegisterKey registerKey)
    {
        bool isUav = registerKey is D3D10RegisterKey { OperandType: OperandType.UnorderedAccessView };
        return ResourceDefinitions
            .FirstOrDefault(d => d.BindPoint == registerKey.Number
                && (isUav
                    ? d.ShaderInputType is D3DShaderInputType.UavRWTyped
                    : d.ShaderInputType is D3DShaderInputType.Texture));
    }

    public int GetResourceDimensionSize(RegisterKey registerKey)
    {
        return GetTextureDefinition(registerKey).GetDimensionSize();
    }

    /// <summary>
    /// Subscript components of an atomic's address: a typed UAV's dimension count,
    /// else 1 (the byte offset of structured or groupshared memory is not part of it).
    /// </summary>
    public int GetAtomicAddressWidth(RegisterKey resourceKey)
    {
        return FindTypedUavView(resourceKey)?.GetDimensionSize() ?? 1;
    }

    private ResourceDefinition FindTypedUavView(RegisterKey resourceKey)
    {
        // Check the kind: groupshared g0 and u0 share a number.
        if (resourceKey is not D3D10RegisterKey { OperandType: OperandType.UnorderedAccessView })
        {
            return null;
        }
        return ResourceDefinitions.FirstOrDefault(d =>
            d.ShaderInputType == D3DShaderInputType.UavRWTyped && d.BindPoint == resourceKey.Number);
    }

    /// <summary>
    /// Such a view is declared with a scalar element; see
    /// <see cref="ResourceDefinition.ReadWriteAtomicTypeName"/>.
    /// </summary>
    public void DeclareAtomicTarget(RegisterKey resourceKey)
    {
        ResourceDefinition view = FindTypedUavView(resourceKey);
        if (view != null)
        {
            _atomicViews.Add(view);
        }
    }

    public bool IsAtomicTarget(ResourceDefinition resource)
    {
        return _atomicViews.Contains(resource);
    }

    public void DeclareResource(D3D10RegisterKey registerKey, ResourceDimension resourceDimension, int resourceReturnType, int sampleCount = 0)
    {
        // A tbuffer declares like a texture; only the binding tells. Its variables
        // are never read as cb registers, so they are added here.
        ResourceDefinition definition = _shaderModel.ResourceDefinitions
            .Where(d => registerKey.OperandType == OperandType.UnorderedAccessView
                ? d.ShaderInputType is D3DShaderInputType.UavRWTyped
                : d.ShaderInputType is D3DShaderInputType.Texture or D3DShaderInputType.TBuffer)
            .FirstOrDefault(d => d.BindPoint == registerKey.Number);
        if (definition != null)
        {
            definition.Dimension = resourceDimension;
            definition.SampleCount = sampleCount;
            ResourceDefinitions.Add(definition);
            if (definition.ShaderInputType == D3DShaderInputType.TBuffer)
            {
                foreach (D3D10ConstantDeclaration variable in _shaderModel.ConstantDeclarations
                    .OfType<D3D10ConstantDeclaration>()
                    .Where(d => d.IsTextureBuffer && d.BufferName == definition.Name))
                {
                    ConstantDeclarations.Add(variable);
                }
            }
        }
    }

    // Element width in components, from the byte stride, capped at 4.
    private readonly Dictionary<RegisterKey, int> _structuredBufferComponents = [];

    public int GetStructuredBufferComponents(D3DShaderInputType shaderInputType, int bindPoint)
    {
        OperandType operandType = shaderInputType == D3DShaderInputType.UavRWStructured
            ? OperandType.UnorderedAccessView
            : OperandType.Resource;
        foreach (var entry in _structuredBufferComponents)
        {
            if (entry.Key is D3D10RegisterKey key
                && key.OperandType == operandType
                && key.Number == bindPoint)
            {
                return entry.Value;
            }
        }
        return 1;
    }

    public int GetStructuredBufferComponents(RegisterKey registerKey)
    {
        return _structuredBufferComponents.TryGetValue(registerKey, out int components)
            ? components
            : 1;
    }

    private void DeclareStructuredStride(RegisterKey registerKey, uint stride)
    {
        _structuredBufferComponents[registerKey] =
            Math.Clamp((int)stride / sizeof(float), 1, 4);
    }

    public void DeclareStructuredBuffer(D3D10RegisterKey registerKey, uint stride)
    {
        DeclareStructuredStride(registerKey, stride);
        ResourceDefinition definition = _shaderModel.ResourceDefinitions
            .Where(d => d.ShaderInputType == D3DShaderInputType.Structured)
            .FirstOrDefault(d => d.BindPoint == registerKey.Number);
        if (definition != null)
        {
            ResourceDefinitions.Add(definition);
        }
    }

    // No stride; 4 components, the most one load reads.
    public void DeclareRawBuffer(D3D10RegisterKey registerKey)
    {
        DeclareStructuredStride(registerKey, 16);
        D3DShaderInputType inputType = registerKey.OperandType == OperandType.UnorderedAccessView
            ? D3DShaderInputType.UavRWByteAddress
            : D3DShaderInputType.ByteAddress;
        ResourceDefinition definition = _shaderModel.ResourceDefinitions
            .Where(d => d.ShaderInputType == inputType)
            .FirstOrDefault(d => d.BindPoint == registerKey.Number);
        if (definition != null)
        {
            ResourceDefinitions.Add(definition);
        }
    }

    /// <summary>
    /// Groupshared memory has no reflection, so a wide element is split into whole
    /// registers plus the remainder (20 bytes: a float4 and a float), named by offset.
    /// </summary>
    public static IList<(string Name, int ByteOffset, int Components)> ThreadGroupSharedMembers(int stride)
    {
        var members = new List<(string, int, int)>();
        for (int offset = 0; offset < stride; offset += ConstantRegisterSizeInBytes)
        {
            int components = Math.Min(stride - offset, ConstantRegisterSizeInBytes) / 4;
            members.Add(($"m{offset / 4}", offset, components));
        }
        return members;
    }

    public static (string Name, int Components, int ComponentBase)? ThreadGroupSharedMemberAt(
        int stride, int byteOffset)
    {
        foreach ((string name, int offset, int components) in ThreadGroupSharedMembers(stride))
        {
            if (byteOffset >= offset && byteOffset < offset + components * 4)
            {
                return (name, components, (byteOffset - offset) / 4);
            }
        }
        return null;
    }

    public static string ThreadGroupSharedElementType(int register)
    {
        return $"G{register}Element";
    }

    public void DeclareThreadGroupSharedMemory(D3D10RegisterKey registerKey, uint stride, uint elements,
        bool isRaw = false)
    {
        DeclareStructuredStride(registerKey, stride);
        ThreadGroupSharedMemory[registerKey.Number] = ((int)stride, (int)elements);
        if (isRaw)
        {
            RawThreadGroupSharedMemory.Add(registerKey.Number);
            if (elements is >= 2 and <= 4)
            {
                VectorThreadGroupSharedMemory.Add(registerKey.Number);
            }
        }
        else if (_shaderModel.Instructions.OfType<D3D10Instruction>().Any(instruction =>
            instruction.Opcode is D3D10Opcode.LdStructured or D3D10Opcode.StoreStructured
            && instruction.GetOperandType(2) != OperandType.Immediate32
            && Equals(instruction.GetParamRegisterKey(instruction.Opcode == D3D10Opcode.LdStructured ? 3 : 0), registerKey)))
        {
            DwordAddressedThreadGroupSharedMemory.Add(registerKey.Number);
        }
    }

    public bool IsDwordAddressedThreadGroupSharedMemory(RegisterKey registerKey)
    {
        return registerKey is D3D10RegisterKey { OperandType: OperandType.ThreadGroupSharedMemory } key
            && DwordAddressedThreadGroupSharedMemory.Contains(key.Number);
    }

    /// <summary>
    /// fxc declares a non-array groupshared variable raw, an array structured, so a
    /// raw 4-byte one is written without a subscript. Wider raw ones stay arrays.
    /// </summary>
    public bool IsGroupSharedScalar(int register)
    {
        return RawThreadGroupSharedMemory.Contains(register)
            && ThreadGroupSharedMemory.TryGetValue(register, out (int Stride, int Elements) shared)
            && shared.Stride == sizeof(uint) && shared.Elements == 1;
    }

    public bool IsGroupSharedScalar(RegisterKey registerKey)
    {
        return registerKey is D3D10RegisterKey
            {
                OperandType: OperandType.ThreadGroupSharedMemory
            } key
            && IsGroupSharedScalar(key.Number);
    }

    /// <summary>
    /// Raw groupshared of two to four dwords: a non-array vector variable
    /// (`groupshared uint4 g0;`), which fxc declares raw as the original did. Its
    /// dwords are lanes, `g0.z` at a literal address and `g0[i]` at a computed one.
    /// </summary>
    public ISet<int> VectorThreadGroupSharedMemory { get; } = new HashSet<int>();

    public bool IsGroupSharedVector(RegisterKey registerKey)
    {
        return registerKey is D3D10RegisterKey { OperandType: OperandType.ThreadGroupSharedMemory } key
            && VectorThreadGroupSharedMemory.Contains(key.Number);
    }

    public string GroupSharedElementReference(RegisterKey registerKey, string name, string index)
    {
        if (IsGroupSharedScalar(registerKey))
        {
            return name;
        }
        if (IsGroupSharedVector(registerKey) && int.TryParse(index, out int dword) && dword is >= 0 and < 4)
        {
            return $"{name}.{"xyzw"[dword]}";
        }
        return $"{name}[{index}]";
    }

    public void DeclareUnorderedAccessView(D3D10RegisterKey registerKey, uint stride)
    {
        DeclareStructuredStride(registerKey, stride);
        // Append, consume and counter buffers all declare dcl_uav_structured.
        ResourceDefinition definition = _shaderModel.ResourceDefinitions
            .Where(d => d.ShaderInputType is D3DShaderInputType.UavRWStructured
                or D3DShaderInputType.UavAppendStructured
                or D3DShaderInputType.UavConsumeStructured
                or D3DShaderInputType.UavRWStucturedWithCounter)
            .FirstOrDefault(d => d.BindPoint == registerKey.Number);
        if (definition != null)
        {
            ResourceDefinitions.Add(definition);
        }
    }

    /// <summary>
    /// Orders the D3D9 constants by register and decides which are written with
    /// their register. fxc places an unbound constant itself: the largest first,
    /// equal sizes in declaration order, each in the first free registers around
    /// the bound ones. A constant is bound if the original bound it or if that
    /// placement would put it elsewhere.
    /// </summary>
    public void PlanConstantRegisters()
    {
        List<D3D9ConstantDeclaration> table = [.. ConstantDeclarations
            .OfType<D3D9ConstantDeclaration>().Where(c => !c.IsPreshaderInput)];
        if (table.Count == 0)
        {
            return;
        }
        // A constant may be listed once per register set; its entries stay together,
        // in table order, so the writer still writes the same one first.
        var firstEntry = new Dictionary<string, D3D9ConstantDeclaration>();
        foreach (D3D9ConstantDeclaration constant in table)
        {
            firstEntry.TryAdd(constant.Name, constant);
        }
        List<D3D9ConstantDeclaration> ordered = [.. table
            .OrderBy(c => firstEntry[c.Name].RegisterSet)
            .ThenBy(c => firstEntry[c.Name].RegisterIndex)];
        var queue = new Queue<D3D9ConstantDeclaration>(ordered);
        List<ConstantDeclaration> all = [.. ConstantDeclarations];
        ConstantDeclarations.Clear();
        foreach (ConstantDeclaration declaration in all)
        {
            ConstantDeclarations.Add(declaration is D3D9ConstantDeclaration { IsPreshaderInput: false }
                ? queue.Dequeue()
                : declaration);
        }

        foreach (D3D9ConstantDeclaration constant in ordered)
        {
            // Bools and ints always say: unbound, fxc may put one the decompilation
            // reads differently in a float register (a bool in b1 moved to c0, and
            // every float constant after it).
            constant.WritesRegister = constant.IsBound
                || constant.RegisterSet is not (RegisterSet.Float4 or RegisterSet.Sampler);
        }
        foreach (RegisterSet set in new[] { RegisterSet.Float4, RegisterSet.Sampler })
        {
            List<D3D9ConstantDeclaration> inSet = [.. ordered.Where(c => c.RegisterSet == set)];
            // A constant fxc would misplace is bound, which moves the others: repeat.
            while (inSet.FirstOrDefault(c => c.WritesRegister == false
                && PlacedByCompiler(inSet, c) != c.RegisterIndex) is D3D9ConstantDeclaration misplaced)
            {
                misplaced.WritesRegister = true;
            }
        }
    }

    /// <summary>
    /// Puts a D3D9 shader's v# inputs in register order. fxc numbers inputs in
    /// the order they are declared, while a dcl list need not be in register
    /// order; vPos, vFace and ps_2_0's t# keep their places.
    /// </summary>
    public void OrderInputsByRegister()
    {
        static bool IsInput(RegisterDeclaration declaration) =>
            declaration.RegisterKey is D3D9RegisterKey { Type: RegisterType.Input };
        var sorted = new Queue<RegisterDeclaration>(MethodInputRegisters.Where(IsInput)
            .OrderBy(declaration => ((D3D9RegisterKey)declaration.RegisterKey).Number));
        if (sorted.Count < 2)
        {
            return;
        }
        List<RegisterDeclaration> all = [.. MethodInputRegisters];
        MethodInputRegisters.Clear();
        foreach (RegisterDeclaration declaration in all)
        {
            MethodInputRegisters.Add(IsInput(declaration) ? sorted.Dequeue() : declaration);
        }
    }

    // Where fxc would put an unbound constant, given the bound ones.
    private static int PlacedByCompiler(List<D3D9ConstantDeclaration> inSet, D3D9ConstantDeclaration target)
    {
        var used = new HashSet<int>();
        foreach (D3D9ConstantDeclaration bound in inSet.Where(c => c.WritesRegister == true))
        {
            used.UnionWith(Enumerable.Range(bound.RegisterIndex, bound.RegisterCount));
        }
        // Stable: equal sizes keep their order.
        foreach (D3D9ConstantDeclaration constant in inSet.Where(c => c.WritesRegister == false)
            .OrderByDescending(c => c.RegisterCount))
        {
            int start = 0;
            while (Enumerable.Range(start, constant.RegisterCount).Any(used.Contains))
            {
                start++;
            }
            if (ReferenceEquals(constant, target))
            {
                return start;
            }
            used.UnionWith(Enumerable.Range(start, constant.RegisterCount));
        }
        return -1;
    }

    public void DeclareConstant(D3D9ConstantDeclaration constant)
    {
        ConstantDeclarations.Add(constant);

        if (constant.RegisterSet == RegisterSet.Sampler)
        {
            var registerKey = new D3D9RegisterKey(RegisterType.Sampler, constant.RegisterIndex);
            var destinationKey = new RegisterComponentKey(registerKey, 0);
            var shaderInput = new RegisterInputNode(destinationKey);
            Samplers.Add(registerKey, shaderInput);
        }
        else
        {
            var registerType = constant.RegisterSet switch
            {
                RegisterSet.Bool => RegisterType.ConstBool,
                RegisterSet.Float4 => RegisterType.Const,
                RegisterSet.Int4 => RegisterType.ConstInt,
                _ => throw new InvalidOperationException(),
            };
            for (int r = 0; r < constant.RegisterCount; r++)
            {
                var registerKey = new D3D9RegisterKey(registerType, constant.RegisterIndex + r);
                int writeMask = 0xF;
                DeclareRegister(registerKey, writeMask);
            }
        }
    }

    public void DeclareDestinationRegister(D3D9Instruction instruction)
    {
        if (instruction.Opcode == Opcode.Dcl)
        {
            int destIndex = instruction.GetDestinationParamIndex().Value;
            var registerKey = instruction.GetParamRegisterKey(destIndex);
            int writeMask = instruction.GetDestinationWriteMask();
            D3D9RegisterKey paramRegisterKey = instruction.GetParamRegisterKey(1);
            if (paramRegisterKey.Type == RegisterType.MiscType && paramRegisterKey.Number == 1)
            {
                writeMask = 1;
            }

            var registerDeclaration = new RegisterDeclaration(registerKey,
                instruction.GetDeclSemantic(),
                writeMask,
                instruction.GetDestinationResultModifier());
            RegisterDeclarations.Add(registerKey, registerDeclaration);

            // A ps_2_0 texture register is an ordinary input.
            if (registerKey.Type == RegisterType.Input
                || registerKey.Type == RegisterType.MiscType
                || registerKey.Type == RegisterType.Texture)
            {
                MethodInputRegisters.Add(registerDeclaration);
            }
            else if (registerKey.IsOutput)
            {
                MethodOutputRegisters.Add(registerDeclaration);
            }
        }
        else if (instruction.Opcode == Opcode.Def)
        {
            var constant = new ConstantRegister(
                instruction.GetParamRegisterNumber(0),
                instruction.GetParamSingle(1)[0],
                instruction.GetParamSingle(2)[0],
                instruction.GetParamSingle(3)[0],
                instruction.GetParamSingle(4)[0]);
            ConstantDefinitions.Add(constant);
        }
        else if (instruction.Opcode == Opcode.DefI)
        {
            var constantInt = new ConstantIntRegister(instruction.GetParamRegisterNumber(0),
                instruction.Params[1],
                instruction.Params[2],
                instruction.Params[3],
                instruction.Params[4]);
            ConstantIntDefinitions.Add(constantInt);
        }
        else
        {
            int destIndex = instruction.GetDestinationParamIndex().Value;
            var registerKey = instruction.GetParamRegisterKey(destIndex);

            if (RegisterDeclarations.TryGetValue(registerKey, out var existingDeclaration))
            {
                existingDeclaration.WriteMask |= instruction.GetDestinationWriteMask();
                // An output is half only if every write to it is: one full
                // precision write (a `mov oC0.w, c1.x` after a mul_pp) makes it float.
                if (registerKey.IsOutput
                    && !instruction.GetDestinationResultModifier().HasFlag(ResultModifier.PartialPrecision))
                {
                    existingDeclaration.ResultModifier &= ~ResultModifier.PartialPrecision;
                }
            }
            else
            {
                var registerDeclaration = CreateRegisterDeclarationFromRegisterKey(
                    registerKey,
                    instruction.GetDestinationResultModifier(),
                    instruction.GetDestinationWriteMask());
                RegisterDeclarations.Add(registerKey, registerDeclaration);
                if (registerKey.IsOutput)
                {
                    MethodOutputRegisters.Add(registerDeclaration);
                }
            }
        }
    }

    public void DeclareDestinationRegister(D3D10Instruction instruction)
    {
        // The _sgv forms declare system-generated values (vertex_id, is_front_face...).
        if (instruction.Opcode == D3D10Opcode.DclInput ||
            instruction.Opcode == D3D10Opcode.DclInputPS ||
            instruction.Opcode == D3D10Opcode.DclInputPSSgv ||
            instruction.Opcode == D3D10Opcode.DclInputPSSiv ||
            instruction.Opcode == D3D10Opcode.DclInputSgv ||
            instruction.Opcode == D3D10Opcode.DclInputSiv ||
            instruction.Opcode == D3D10Opcode.DclOutput ||
            instruction.Opcode == D3D10Opcode.DclOutputSgv ||
            instruction.Opcode == D3D10Opcode.DclOutputSiv)
        {
            var registerKey = instruction.GetParamRegisterKey(instruction.GetDestinationParamIndex().Value);

            if (registerKey.GSVertex.HasValue)
            {
                for (int vertex = 0; vertex < registerKey.GSVertex.Value; vertex++)
                {
                    var vertexKey = registerKey.WithVertex(vertex);

                    if (RegisterDeclarations.TryGetValue(vertexKey, out var existingDeclaration))
                    {
                        // Packed inputs, as below.
                        RegisterDeclaration candidate = CreateRegisterDeclarationFromD3D10Dcl(instruction, vertexKey);
                        if (candidate.Semantic != existingDeclaration.Semantic)
                        {
                            candidate.MaskedLengthOverride = CountSetBits(candidate.WriteMask);
                            existingDeclaration.MaskedLengthOverride =
                                CountSetBits(existingDeclaration.WriteMask);
                            InputListOf(vertexKey).Add(candidate);
                        }
                        else
                        {
                            existingDeclaration.WriteMask |= instruction.GetDestinationWriteMask();
                        }
                    }
                    else
                    {
                        var registerDeclaration = CreateRegisterDeclarationFromD3D10Dcl(instruction, vertexKey);
                        RegisterDeclarations.Add(vertexKey, registerDeclaration);
                        InputListOf(vertexKey).Add(registerDeclaration);
                    }
                }
            }
            else
            {
                if (RegisterDeclarations.TryGetValue(registerKey, out var existingDeclaration))
                {
                    // Inputs and outputs are packed (TEXCOORD0 at v2.xy, TEXCOORD1 at
                    // v2.z); a different semantic is a second field of its own.
                    RegisterDeclaration candidate = registerKey.OperandType is OperandType.Input or OperandType.Output
                        ? CreateRegisterDeclarationFromD3D10Dcl(instruction, registerKey)
                        : null;
                    if (candidate != null && candidate.Semantic != existingDeclaration.Semantic)
                    {
                        // Neither starts at x necessarily, so count bits rather than
                        // taking the highest bit plus one.
                        candidate.MaskedLengthOverride = CountSetBits(candidate.WriteMask);
                        existingDeclaration.MaskedLengthOverride =
                            CountSetBits(existingDeclaration.WriteMask);
                        if (registerKey.OperandType == OperandType.Input)
                        {
                            MethodInputRegisters.Add(candidate);
                        }
                        else
                        {
                            MethodOutputRegisters.Add(candidate);
                        }
                    }
                    else
                    {
                        existingDeclaration.WriteMask |= instruction.GetDestinationWriteMask();
                    }
                }
                else
                {
                    var registerDeclaration = CreateRegisterDeclarationFromD3D10Dcl(instruction, registerKey);
                    RegisterDeclarations.Add(registerKey, registerDeclaration);

                    switch (registerKey.OperandType)
                    {
                        case OperandType.Input:
                        case OperandType.InputThreadID:
                        case OperandType.InputThreadGroupID:
                        case OperandType.InputThreadIDInGroup:
                        case OperandType.InputThreadIDInGroupFlattened:
                        case OperandType.InputDomainPoint:
                        case OperandType.InputCoverageMask:
                        case OperandType.InputInnerCoverage:
                        case OperandType.OutputControlPointID:
                            MethodInputRegisters.Add(registerDeclaration);
                            break;
                        case OperandType.InputPatchConstant:
                            PatchConstantRegisters.Add(registerDeclaration);
                            break;
                        // Per primitive (and per GS instance), not per vertex: own parameters.
                        case OperandType.InputPrimitiveID:
                            PrimitiveIdDeclaration = registerDeclaration;
                            break;
                        case OperandType.InputGSInstanceID:
                            GSInstanceIdDeclaration = registerDeclaration;
                            break;
                        case OperandType.Output:
                        case OperandType.OutputDepth:
                        case OperandType.OutputDepthGreaterEqual:
                        case OperandType.OutputDepthLessEqual:
                        case OperandType.OutputCoverageMask:
                        case OperandType.OutputStencilRef:
                            MethodOutputRegisters.Add(registerDeclaration);
                            break;
                    }
                }
            }
        }
        else
        {
            int destIndex = instruction.GetDestinationParamIndex().Value;
            DeclareRegisterWrite(instruction.GetParamRegisterKey(destIndex), instruction.GetDestinationWriteMask());
        }
    }

    private bool? _writesOutputAtComputedIndex;

    private bool WritesOutputAtComputedIndex => _writesOutputAtComputedIndex ??=
        _shaderModel.Instructions.OfType<D3D10Instruction>().Any(instruction =>
            instruction.HasDestination
            && instruction.GetOperandType(instruction.GetDestinationParamIndex().Value) == OperandType.Output
            && instruction.OperandTokens.GetOperandIndices(instruction.GetDestinationParamIndex().Value)
                is [{ IsRelative: true }]);

    /// <summary>
    /// fxc indexes an output at run time only as an `out` array parameter: in a
    /// struct it must unroll the loop. So when an output is written at a computed
    /// index, every output is an `out` parameter, in register order. A hull
    /// shader's indexed writes are unrolled fork phases, and a geometry shader
    /// writes through its stream.
    /// </summary>
    public bool NamesOutputsAsParameters =>
        _shaderModel.Type is ShaderType.Vertex or ShaderType.Domain or ShaderType.Pixel
        && WritesOutputAtComputedIndex;

    // The first element of an output array, written by itself. Not a patch
    // constant, whose index range names its fields already (`edges[0]`).
    public static string OutputFieldName(RegisterDeclaration output)
    {
        return output.ArrayLength > 1 && output.PatchConstantSignature == null && !output.Name.EndsWith("]")
            ? output.Name + "[0]"
            : output.Name;
    }

    /// <summary>
    /// Outputs of one semantic, indices from 0, in consecutive registers of their
    /// own with one mask short of a whole register: an array (`float w[3] :
    /// WEIGHTS`). Declared apart, fxc packs them into each other's free lanes and
    /// the signature no longer links with the next stage. The first grows a
    /// length, the rest are named as its elements.
    /// </summary>
    public void GroupOutputArrays()
    {
        GroupArrays(MethodOutputRegisters, d =>
            d.RegisterKey is D3D10RegisterKey { OperandType: OperandType.Output }
            && d.PatchConstantSignature == null,
            removed: _outputArrayElements);
    }

    /// <summary>
    /// The same for inputs read only by constant index, which no dcl_indexrange
    /// makes an array: their struct must pack as the previous stage's output.
    /// A run read at a computed field index is grouped too - whole-register
    /// elements and all - because HLSL subscripts only arrays.
    /// </summary>
    public void GroupInputArrays()
    {
        GroupArrays(MethodInputRegisters,
            d => d.RegisterKey is D3D10RegisterKey { OperandType: OperandType.Input },
            d => _dynamicFieldReads.Contains(((D3D10RegisterKey)d.RegisterKey).GetGSBaseKey().Number),
            removed: _inputArrayElements);
    }

    /// <summary>
    /// fxc packs each field into the first register with room in its trailing
    /// lanes, and lanes only fill. A field at a register's x while an earlier
    /// register of the same kind still has room for it at the end therefore did
    /// not pack: the original declared it in a nested struct or an array, which
    /// start a register of their own. Declared plainly it would pack into the
    /// earlier register; as an array of one it keeps its own.
    /// </summary>
    public void MarkInputsStartingAFreshRegister()
    {
        static int Register(RegisterDeclaration d) => ((D3D10RegisterKey)d.RegisterKey).Number;
        static bool Packable(RegisterDeclaration d) =>
            d.RegisterKey is D3D10RegisterKey { OperandType: OperandType.Input }
            && !d.Semantic.StartsWith("SV_", StringComparison.OrdinalIgnoreCase)
            && d.ArrayLength <= 1 && d.ArrayElementIndex == 0 && !d.IsMatrixRows
            && d.NameOverride == null && d.WriteMask != 0;
        List<RegisterDeclaration> fields = [.. MethodInputRegisters.Where(Packable)];
        foreach (RegisterDeclaration field in fields.Where(f => (f.WriteMask & 1) != 0))
        {
            int width = System.Numerics.BitOperations.PopCount((uint)field.WriteMask);
            bool fitsEarlier = fields
                .Where(f => Register(f) < Register(field))
                .GroupBy(Register)
                .Any(register => register.All(f => f.InterpolationModifier == field.InterpolationModifier
                        && f.ComponentType == field.ComponentType && f.MinPrecision == field.MinPrecision
                        && f.ResultModifier == field.ResultModifier)
                    && 3 - System.Numerics.BitOperations.Log2((uint)register.Aggregate(0, (mask, f) => mask | f.WriteMask)) >= width);
            if (fitsEarlier)
            {
                field.IsArrayOfOne = true;
                field.NameOverride = field.Name + "[0]";
            }
        }
    }

    // Input registers read at a computed field index (`patch[i].edge[j]`).
    private readonly HashSet<int> _dynamicFieldReads = [];

    public void MarkDynamicFieldRead(int register)
    {
        _dynamicFieldReads.Add(register);
    }

    // Consecutive registers at the same lanes are an array: separate fields of
    // one semantic would pack into each other's free lanes instead. Whole
    // registers pack alike apart, so they group only when dynamicallyRead names one.
    private static void GroupArrays(
        IList<RegisterDeclaration> declarations,
        Func<RegisterDeclaration, bool> eligible,
        Func<RegisterDeclaration, bool> dynamicallyRead = null,
        List<RegisterDeclaration> removed = null)
    {
        static int Register(RegisterDeclaration d) => ((D3D10RegisterKey)d.RegisterKey).GetGSBaseKey().Number;
        List<RegisterDeclaration> candidates = [.. declarations.Where(d => eligible(d)
            && d.ArrayLength <= 1
            && d.NameOverride == null
            && !d.Semantic.StartsWith("SV_", StringComparison.OrdinalIgnoreCase))];
        foreach (var group in candidates.GroupBy(d => (
            SemanticBase(d.Semantic).ToUpperInvariant(), ((D3D10RegisterKey)d.RegisterKey).Stream)))
        {
            // One element per register: a GS declares a register once per vertex.
            List<List<RegisterDeclaration>> elements = [.. group
                .GroupBy(Register)
                .Select(r => r.ToList())
                .OrderBy(r => SemanticIndex(r[0].Semantic))];
            if (elements.Count < 2
                || (elements[0][0].WriteMask == 0xF
                    && (dynamicallyRead == null
                        || !elements.Any(element => element.Any(dynamicallyRead)))))
            {
                continue;
            }
            int firstRegister = Register(elements[0][0]);
            bool isArray = true;
            for (int i = 0; i < elements.Count; i++)
            {
                isArray &= elements[i].All(element => SemanticIndex(element.Semantic) == i
                    && Register(element) == firstRegister + i
                    && element.WriteMask == elements[0][0].WriteMask);
            }
            if (!isArray)
            {
                continue;
            }
            string name = elements[0][0].Name;
            // After another field in its registers (at .zw): an array starts a
            // register of its own, and only a matrix's rows pack in there.
            OperandType operandType = ((D3D10RegisterKey)elements[0][0].RegisterKey).OperandType;
            bool sharesRegisters = elements.Count <= 4 && (elements[0][0].WriteMask & 1) == 0
                && elements.Any(element => declarations.Any(other =>
                !group.Contains(other)
                && other.RegisterKey is D3D10RegisterKey otherKey && otherKey.OperandType == operandType
                && Register(other) == Register(element[0])));
            foreach (RegisterDeclaration first in elements[0])
            {
                first.ArrayLength = elements.Count;
                first.IsMatrixRows = sharesRegisters;
            }
            for (int i = 1; i < elements.Count; i++)
            {
                foreach (RegisterDeclaration element in elements[i])
                {
                    element.NameOverride = $"{name}[{i}]";
                    element.ArrayElementIndex = i;
                    declarations.Remove(element);
                    removed?.Add(element);
                }
            }
        }
    }

    /// <summary>
    /// `patch[i].edge[j + 2]`: the subscript of a field read at a computed index,
    /// counted from the array's first register, not register 0. The read's base
    /// register is an element of the array, whose own index is the offset.
    /// </summary>
    public static string DynamicFieldName(RegisterDeclaration element, string fieldIndex)
    {
        if (element.ArrayLength <= 1 && element.ArrayElementIndex == 0)
        {
            throw new NotImplementedException(
                "a dynamically indexed input field that was not declared as an array");
        }
        if (element.ArrayElementIndex == 0)
        {
            return $"{element.Name}[{fieldIndex}]";
        }
        string array = element.Name[..element.Name.LastIndexOf('[')];
        return $"{array}[{OffsetIndex(fieldIndex, element.ArrayElementIndex)}]";
    }

    /// <summary>
    /// `index + offset`, bracketing an index whose operator binds more loosely than
    /// +: `(mode & 3) + 2`, since `mode & 3 + 2` masks with 5.
    /// </summary>
    public static string OffsetIndex(string index, int offset)
    {
        string operand = BindsLooserThanAdd(index) ? $"({index})" : index;
        return offset < 0 ? $"{operand} - {-offset}" : $"{operand} + {offset}";
    }

    // A shift, comparison, bitwise or logical operator, or ?:, outside brackets.
    private static bool BindsLooserThanAdd(string expression)
    {
        int depth = 0;
        for (int i = 0; i < expression.Length; i++)
        {
            char c = expression[i];
            if (c is '(' or '[')
            {
                depth++;
            }
            else if (c is ')' or ']')
            {
                depth--;
            }
            else if (depth == 0
                && (c is '<' or '>' or '&' or '|' or '^' or '?' or '='
                    || c == '!' && i + 1 < expression.Length && expression[i + 1] == '='))
            {
                return true;
            }
        }
        return false;
    }

    // The first element of an input array, read by itself.
    private static string InputFieldName(RegisterDeclaration input)
    {
        return input.ArrayLength > 1 && !input.Name.EndsWith("]") ? input.Name + "[0]" : input.Name;
    }

    private static string SemanticBase(string semantic) => semantic.TrimEnd("0123456789".ToCharArray());

    private static int SemanticIndex(string semantic)
    {
        string digits = semantic[SemanticBase(semantic).Length..];
        return digits.Length == 0 ? 0 : int.Parse(digits);
    }

    // dcl_indexrange over a control point's registers (vicp[32][0].x 3).
    private readonly List<(OperandType Type, int Start, int Count)> _controlPointFieldRanges = [];

    /// <summary>
    /// The last register of the control point index range a register is in, or
    /// null: fxc indexes across fields of different semantics (`vicp[i][r0.x + 1]`
    /// over TEXCOORD and TANGENT), which HLSL has no array for.
    /// </summary>
    public int? ControlPointFieldRangeEnd(D3D10RegisterKey key)
    {
        foreach ((OperandType type, int start, int count) in _controlPointFieldRanges)
        {
            if (type == key.OperandType && key.Number >= start && key.Number < start + count)
            {
                return start + count - 1;
            }
        }
        return null;
    }

    /// <summary>
    /// dcl_indexrange makes a run of inputs one array (`float4 texcoord[4] : TEXCOORD`):
    /// the first grows a length, the rest stop being parameters but stay in
    /// RegisterDeclarations for reads by name.
    /// </summary>
    public void DeclareIndexRange(D3D10Instruction instruction)
    {
        var baseKey = instruction.GetParamRegisterKey(0) as D3D10RegisterKey;
        if (baseKey is { GSVertex: not null })
        {
            _controlPointFieldRanges.Add((baseKey.OperandType, baseKey.Number, instruction.IndexRangeCount));
        }
        if (baseKey == null
            || !RegisterDeclarations.TryGetValue(baseKey, out RegisterDeclaration first))
        {
            return;
        }
        int count = instruction.IndexRangeCount;
        first.ArrayLength = count;
        for (int offset = 1; offset < count; offset++)
        {
            var key = new D3D10RegisterKey(baseKey.OperandType, baseKey.Number + offset);
            if (RegisterDeclarations.TryGetValue(key, out RegisterDeclaration element))
            {
                MethodInputRegisters.Remove(element);
                // Named as an element of the array, not a field of its own. A tess
                // factor range's elements already are (`edges[1]`).
                bool isOutput = baseKey.OperandType == OperandType.Output
                    && element.PatchConstantSignature == null;
                if (isOutput)
                {
                    MethodOutputRegisters.Remove(element);
                    _outputArrayElements.Add(element);
                }
                if (baseKey.OperandType == OperandType.Input || isOutput)
                {
                    element.NameOverride = $"{first.Name}[{offset}]";
                    element.ArrayElementIndex = offset;
                }
            }
        }
    }

    public void DeclareRegisterWrite(D3D10RegisterKey registerKey, int writeMask)
    {
        if (RegisterDeclarations.TryGetValue(registerKey, out var existingDeclaration))
        {
            // Not for a packed output: widening the first would swallow the others.
            if (!registerKey.IsOutput
                || MethodOutputRegisters.Count(d => d.RegisterKey.Equals(registerKey)) <= 1)
            {
                existingDeclaration.WriteMask |= writeMask;
            }
        }
        else
        {
            var registerDeclaration = CreateRegisterDeclarationFromRegisterKey(registerKey, writeMask);
            RegisterDeclarations.Add(registerKey, registerDeclaration);
            if (registerKey.IsOutput)
            {
                MethodOutputRegisters.Add(registerDeclaration);
            }
        }
    }

    private static RegisterDeclaration CreateRegisterDeclarationFromRegisterKey(D3D9RegisterKey registerKey, ResultModifier resultModifier, int writeMask)
    {
        RegisterType type = registerKey.Type;
        switch (type)
        {
            case RegisterType.ColorOut:
            case RegisterType.DepthOut:
            case RegisterType.Output:
            case RegisterType.RastOut:
            case RegisterType.AttrOut:
            case RegisterType.Const:
            case RegisterType.Const2:
            case RegisterType.Const3:
            case RegisterType.Const4:
            case RegisterType.ConstBool:
            case RegisterType.ConstInt:
            case RegisterType.Temp:
            case RegisterType.Loop:
            case RegisterType.Addr:
                break;
            default:
                throw new ArgumentException($"Register type {type} requires declaration instruction,", nameof(registerKey));
        }

        string semantic;
        if (type == RegisterType.DepthOut)
        {
            semantic = "DEPTH";
            writeMask = 1;
        }
        else if (type == RegisterType.RastOut)
        {
            switch (registerKey.Number)
            {
                case 0:
                    semantic = "POSITION";
                    break;
                case 1:
                    semantic = "FOG";
                    writeMask = 1;
                    break;
                case 2:
                    semantic = "PSIZE";
                    writeMask = 1;
                    break;
                default:
                    throw new NotImplementedException();
            }
        }
        else
        {
            semantic = type == RegisterType.Output ? "TEXCOORD" : "COLOR";
            if (registerKey.Number != 0)
            {
                semantic += registerKey.Number;
            }
        }

        return new RegisterDeclaration(registerKey, semantic, writeMask, resultModifier);
    }

    private RegisterDeclaration CreateRegisterDeclarationFromRegisterKey(D3D10RegisterKey registerKey, int writeMask)
    {
        string semantic = registerKey.Number == 0
            ? "SV_Target"
            : "SV_Target" + registerKey.Number;

        if (registerKey.OperandType == OperandType.ConstantBuffer)
        {
            ConstantDeclaration declaration = FindConstant(registerKey);
            if (declaration != null)
            {
                writeMask = 0;
                int maskedLength = declaration.TypeInfo.Rows * declaration.TypeInfo.Columns;
                for (int i = 0; i < maskedLength; i++)
                {
                    writeMask |= 1 << i;
                }
            }
        }

        return new RegisterDeclaration(registerKey, semantic, writeMask);
    }

    /// <summary>
    /// GS streams each number their registers from o0, so the stream must match; a
    /// register without one is stream 0.
    /// </summary>
    private static bool MatchesSignature(RegisterSignature signature, D3D10RegisterKey registerKey)
    {
        // Control points read back by the patch constant phase are in the output signature.
        bool sameType = registerKey.OperandType == OperandType.OutputControlPoint
            ? signature.RegisterKey.OperandType == OperandType.Output && !signature.IsPatchConstant
            : signature.RegisterKey.OperandType == registerKey.OperandType;
        return sameType
            && signature.RegisterKey.Number == registerKey.Number
            && signature.Stream == (registerKey.Stream ?? 0);
    }

    private RegisterDeclaration CreateRegisterDeclarationFromD3D10Dcl(D3D10Instruction instruction, D3D10RegisterKey registerKey)
    {
        registerKey = registerKey.GetGSBaseKey();
        // Match on the declared mask too, so packed inputs find their own signatures.
        int declaredMask = instruction.GetDestinationWriteMask();
        IEnumerable<RegisterSignature> signatures = _shaderModel.InputSignatures
            .Concat(_shaderModel.OutputSignatures)
            .Concat(_shaderModel.PatchConstantSignatures)
            .Concat(_shaderModel.ControlPointSignatures ?? []);
        RegisterSignature signature =
            signatures.FirstOrDefault(i => MatchesSignature(i, registerKey) && (i.Mask & declaredMask) != 0)
            ?? signatures.FirstOrDefault(i => MatchesSignature(i, registerKey));
        if (signature != null)
        {
            string semantic = signature.Name;
            if (signature.Index != 0)
            {
                semantic += signature.Index;
            }
            var declaration = new RegisterDeclaration(registerKey, semantic, signature.Mask)
            {
                ComponentType = signature.ComponentType,
                MinPrecision = signature.MinPrecision,
                InterpolationMode = instruction.GetInterpolationMode(),
            };
            // Not starting at x means packed above something, declared here or not
            // (`float thickness` at v0.w is one component).
            if ((signature.Mask & 1) == 0)
            {
                declaration.MaskedLengthOverride = CountSetBits(signature.Mask);
            }
            // Patch constants pack around the tessellation factors.
            if (registerKey.OperandType == OperandType.InputPatchConstant)
            {
                declaration.MaskedLengthOverride = CountSetBits(signature.Mask);
                declaration.PatchConstantSignature = signature;
            }
            // The hull shader writes them, named as fields of the struct it returns.
            if (signature.IsPatchConstant && registerKey.OperandType == OperandType.Output)
            {
                declaration.MaskedLengthOverride = CountSetBits(signature.Mask);
                declaration.PatchConstantSignature = signature;
                declaration.NameOverride =
                    PatchConstants.Reference(signature, _shaderModel.PatchConstantSignatures);
            }
            return declaration;
        }

        // 4 is a guess for everything else.
        bool isScalar = registerKey.OperandType == OperandType.OutputDepth
            || registerKey.OperandType == OperandType.OutputDepthGreaterEqual
            || registerKey.OperandType == OperandType.OutputDepthLessEqual
            || registerKey.OperandType == OperandType.OutputCoverageMask
            || registerKey.OperandType == OperandType.InputCoverageMask
            || registerKey.OperandType == OperandType.OutputStencilRef
            || registerKey.OperandType == OperandType.InputInnerCoverage
            || registerKey.OperandType == OperandType.InputThreadIDInGroupFlattened
            || registerKey.OperandType == OperandType.InputPrimitiveID
            || registerKey.OperandType == OperandType.InputGSInstanceID
            || registerKey.OperandType == OperandType.OutputControlPointID;
        // vDomain is 2 wide on a quad, 3 on a triangle; the dcl mask says which.
        int writeMask = registerKey.OperandType == OperandType.InputDomainPoint
            ? instruction.GetDestinationWriteMask()
            : isScalar ? 1 : 4;
        // uints the signature keys to register -1, so the lookup above misses them.
        const int UInt32ComponentType = 1;
        int componentType =
            registerKey.OperandType == OperandType.OutputCoverageMask
            || registerKey.OperandType == OperandType.InputCoverageMask
            || registerKey.OperandType == OperandType.OutputStencilRef
            || registerKey.OperandType == OperandType.InputInnerCoverage
            || registerKey.OperandType == OperandType.OutputControlPointID
            ? UInt32ComponentType : 0;
        return new RegisterDeclaration(registerKey, instruction.GetDeclSemantic(), writeMask)
        {
            ComponentType = componentType,
        };
    }
}
