using HlslDecompiler.Util;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace HlslDecompiler.DirectXShaderModel;

public class DxbcReader : BinaryReader
{
    // Geometry and hull shader inputs name a vertex too: v[2][0].
    private bool _inputsAreVertexArrays = false;

    // Shader model 5's longer type record, which ends in the type's name.
    private bool _typesHaveNames = false;

    public DxbcReader(Stream input, bool leaveOpen = false)
        : base(input, new UTF8Encoding(false, true), leaveOpen)
    {
    }

    virtual public ShaderModel ReadShader()
    {
        int dxbc = ReadInt32();
        System.Diagnostics.Debug.Assert(dxbc == FourCC.Make("DXBC"));

        ReadBytes(16); // checksum
        ReadInt32(); // 1

        ReadInt32(); // totalSize

        int chunkCount = ReadInt32();
        int[] chunkOffsets = new int[chunkCount];
        for (int i = 0; i < chunkCount; i++)
        {
            chunkOffsets[i] = ReadInt32();
        }

        byte? majorVersion = null;
        byte? minorVersion = null;
        ShaderType? shaderType = null;
        var inputSignatures = new List<RegisterSignature>();
        var outputSignatures = new List<RegisterSignature>();
        var patchConstantSignatures = new List<RegisterSignature>();
        var instructions = new List<Instruction>();
        var constantDeclarations = new List<D3D10ConstantDeclaration>();
        var resourceDefinitions = new List<ResourceDefinition>();
        ShaderInterfaces interfaces = null;

        foreach (int chunkOffset in chunkOffsets)
        {
            BaseStream.Position = chunkOffset;
            string chunkType = FourCC.Decode(ReadInt32());
            if (chunkType == "RDEF")
            {
                ReadInt32();
                int constantBufferCount = ReadInt32();
                int constantBufferOffset = ReadInt32();
                int resourceBindingCount = ReadInt32();
                int resourceBindingOffset = ReadInt32();
                minorVersion = ReadByte();
                majorVersion = ReadByte();
                shaderType = (ShaderType)ReadUInt16();
                _inputsAreVertexArrays = shaderType is ShaderType.Geometry or ShaderType.Hull;
                ReadInt32(); // flags
                ReadInt32(); // creator string offset

                // Shader model 5 has a longer variable record, sized in an RD11
                // block after the header.
                int variableRecordSize = 24;
                // Shader model 5.1's binding record adds the register space and the
                // range ID: 40 bytes, not 32.
                int bindingRecordSize = 32;
                // RD11, or shader model 5.1's own tag for the same block.
                int recordsTag = ReadInt32();
                if (FourCC.Decode(recordsTag) == "RD11" || (uint)recordsTag == 0x25441313)
                {
                    ReadInt32(); // header size
                    ReadInt32(); // constant buffer record size
                    bindingRecordSize = ReadInt32();
                    variableRecordSize = ReadInt32();
                    _typesHaveNames = true;
                }

                // Each buffer's cb slot, from the resource bindings; the buffer
                // list order is not the slot order.
                // 5.1 ranges moved apart from another space's on the same registers.
                Dictionary<(char, int), int> rangeShifts = bindingRecordSize >= 40
                    ? ShaderModel51.SeparateSpaces(ReadRanges(chunkOffset + resourceBindingOffset + 8,
                        resourceBindingCount, bindingRecordSize))
                    : [];
                _shifts = rangeShifts;
                _shaderModel51 = new ShaderModel51(rangeShifts);
                var bufferSlots = new Dictionary<string, int>();
                var bufferDeclaredSlots = new Dictionary<string, int>();
                var bufferSpaces = new Dictionary<string, int>();
                var bufferCounts = new Dictionary<string, int>();
                long bindingsStart = chunkOffset + resourceBindingOffset + 8;
                for (int i = 0; i < resourceBindingCount; i++)
                {
                    BaseStream.Position = bindingsStart + i * bindingRecordSize;
                    int boundNameOffset = ReadInt32();
                    var boundType = (D3DShaderInputType)ReadInt32();
                    BaseStream.Position = bindingsStart + i * bindingRecordSize + 20;
                    int boundPoint = ReadInt32();
                    int boundCount = ReadInt32();
                    int boundSpace = BindingSpace(bindingsStart + i * bindingRecordSize, bindingRecordSize);
                    int boundShift = RangeShift(rangeShifts, bindingsStart + i * bindingRecordSize,
                        bindingRecordSize, boundType);
                    if (boundType is D3DShaderInputType.CBuffer or D3DShaderInputType.TBuffer)
                    {
                        BaseStream.Position = chunkOffset + boundNameOffset + 8;
                        string boundName = ReadStringNullTerminated();
                        bufferSlots[boundName] = boundPoint + boundShift;
                        bufferDeclaredSlots[boundName] = boundPoint;
                        bufferSpaces[boundName] = boundSpace;
                        bufferCounts[boundName] = boundCount;
                    }
                }

                var structuredElements = new Dictionary<string, ShaderTypeInfo>();
                constantBufferOffset = chunkOffset + constantBufferOffset + 8;
                for (int i = 0; i < constantBufferCount; i++)
                {
                    BaseStream.Position = constantBufferOffset + i * 24;
                    int nameOffset = ReadInt32();
                    int variableCount = ReadInt32();
                    int variableDescriptionOffset = ReadInt32();
                    int size = ReadInt32();
                    D3D10ShaderCbufferFlags flags = (D3D10ShaderCbufferFlags)ReadInt32();
                    D3DCbufferType bufferType = (D3DCbufferType)ReadInt32();
                    BaseStream.Position = chunkOffset + nameOffset + 8;
                    string bufferName = ReadStringNullTerminated();

                    for (int j = 0; j < variableCount; j++)
                    {
                        BaseStream.Position = chunkOffset + variableDescriptionOffset + j * variableRecordSize + 8;
                        int variableNameOffset = ReadInt32();
                        int variableOffset = ReadInt32();
                        int variableSize = ReadInt32();
                        D3D10ShaderVariableFlags variableFlags = (D3D10ShaderVariableFlags)ReadInt32();
                        int variableTypeOffset = ReadInt32();
                        int defaultValueOffset = ReadInt32();

                        BaseStream.Position = chunkOffset + variableNameOffset + 8;
                        string name = ReadStringNullTerminated();

                        ShaderTypeInfo typeInfo = ReadShaderTypeInfo(chunkOffset, variableTypeOffset);

                        short registerNumber = (short)bufferSlots.GetValueOrDefault(bufferName, i);
                        short elementOffset = (short)j;
                        // Describes the structured buffer it is named after.
                        if (bufferType == D3DCbufferType.ResourceBindInfo)
                        {
                            structuredElements[bufferName] = typeInfo;
                            continue;
                        }

                        // A 5.1 buffer array, ConstantBuffer<T> b[n]: one buffer per
                        // element, each its own register, its variable named as it.
                        int arrayLength = bufferCounts.GetValueOrDefault(bufferName, 1);
                        if (arrayLength != 1 && (name != bufferName || variableCount != 1))
                        {
                            throw new NotSupportedException($"A constant buffer array {bufferName} of an unexpected form.");
                        }
                        for (int k = 0; k < arrayLength; k++)
                        {
                            string elementName = arrayLength == 1 ? bufferName : $"{bufferName}[{k}]";
                            var description = new D3D10ConstantDeclaration(
                                arrayLength == 1 ? ResourceIdentifier(name) : elementName,
                                (short)(registerNumber + k), variableSize, variableOffset, typeInfo, elementOffset)
                            {
                                BufferName = elementName,
                                IsTextureBuffer = bufferType == D3DCbufferType.Tbuffer,
                                Space = bufferSpaces.GetValueOrDefault(bufferName),
                                DeclaredRegisterIndex = bufferDeclaredSlots.TryGetValue(bufferName, out int declaredSlot)
                                    ? declaredSlot + k : null,
                                ArrayName = arrayLength == 1 ? null : bufferName,
                                ArrayLength = arrayLength == 1 ? 0 : arrayLength,
                                ArrayElement = k,
                            };
                            constantDeclarations.Add(description);
                        }
                    }
                }

                resourceBindingOffset = chunkOffset + resourceBindingOffset + 8;
                for (int i = 0; i < resourceBindingCount; i++)
                {
                    BaseStream.Position = resourceBindingOffset + i * bindingRecordSize;
                    int bindingNameOffset = ReadInt32();
                    D3DShaderInputType shaderInputType = (D3DShaderInputType) ReadInt32();
                    D3DResourceReturnType resourceReturnType = (D3DResourceReturnType) ReadInt32();
                    int resourceViewDimension = ReadInt32();
                    int numSamples = ReadInt32();
                    int bindPoint = ReadInt32();
                    int bindCount = ReadInt32();
                    D3DShaderInputFlags flags = (D3DShaderInputFlags) ReadInt32();

                    BaseStream.Position = chunkOffset + bindingNameOffset + 8;
                    string name = ReadStringNullTerminated();
                    int space = BindingSpace(resourceBindingOffset + i * bindingRecordSize, bindingRecordSize);
                    int shift = RangeShift(rangeShifts, resourceBindingOffset + i * bindingRecordSize,
                        bindingRecordSize, shaderInputType);

                    // A 5.1 array binds its range once: listed per element, as 5.0
                    // lists the elements it reads (layers[0], layers[2]).
                    // An unbounded one, count 0, by its first element; the others
                    // read are added with the shader.
                    if (bindingRecordSize >= 40 && bindCount is > 1 or 0
                        && shaderInputType is not (D3DShaderInputType.CBuffer or D3DShaderInputType.TBuffer))
                    {
                        for (int k = 0; k < Math.Max(bindCount, 1); k++)
                        {
                            resourceDefinitions.Add(new ResourceDefinition(
                                ResourceIdentifier(name) + $"[{k}]",
                                shaderInputType,
                                resourceReturnType,
                                resourceViewDimension,
                                numSamples,
                                bindPoint + shift + k,
                                1,
                                flags)
                            {
                                Space = space,
                                DeclaredBindPoint = bindPoint + k,
                                // Described as its first element, palettes[0].
                                ElementType = structuredElements.GetValueOrDefault(name + "[0]")
                                    ?? structuredElements.GetValueOrDefault(name),
                                IsUnbounded = bindCount == 0,
                            });
                        }
                        continue;
                    }

                    var resourceDefinition = new ResourceDefinition(
                        ResourceIdentifier(name),
                        shaderInputType,
                        resourceReturnType,
                        resourceViewDimension,
                        numSamples,
                        bindPoint + shift,
                        bindCount,
                        flags);
                    if (structuredElements.TryGetValue(name, out ShaderTypeInfo element))
                    {
                        resourceDefinition.ElementType = element;
                    }
                    resourceDefinition.Space = space;
                    resourceDefinition.DeclaredBindPoint = bindPoint;
                    resourceDefinitions.Add(resourceDefinition);
                }
            }
            else if (chunkType == "ISGN")
            {
                ReadSignatures(chunkOffset, OperandType.Input, inputSignatures);
            }
            else if (chunkType == "OSGN")
            {
                ReadSignatures(chunkOffset, OperandType.Output, outputSignatures);
            }
            // The output signature with a stream per element (SM5 geometry shaders).
            else if (chunkType == "OSG5")
            {
                ReadSignatures(chunkOffset, OperandType.Output, outputSignatures,
                    hasStream: true);
            }
            else if (chunkType == "PCSG")
            {
                ReadSignatures(chunkOffset, OperandType.InputPatchConstant,
                    patchConstantSignatures);
            }
            // With a stream and a minimum precision per element (min16float etc.).
            else if (chunkType == "ISG1")
            {
                ReadSignatures(chunkOffset, OperandType.Input, inputSignatures,
                    hasStream: true, hasMinPrecision: true);
            }
            else if (chunkType == "OSG1")
            {
                ReadSignatures(chunkOffset, OperandType.Output, outputSignatures,
                    hasStream: true, hasMinPrecision: true);
            }
            else if (chunkType == "PSG1")
            {
                ReadSignatures(chunkOffset, OperandType.InputPatchConstant,
                    patchConstantSignatures, hasStream: true, hasMinPrecision: true);
            }
            else if (chunkType == "IFCE")
            {
                interfaces = ReadInterfaces(chunkOffset + 8);
            }
            else if (chunkType == "SHDR" || chunkType == "SHEX")
            {
                ReadInt32(); // chunk size
                uint version = ReadUInt32();
                // Shader model 5.1 indexes resources by range: written as 5.0's.
                _isShaderModel51 = ((version >> 4) & 0xF) == 5 && (version & 0xF) == 1;
                int chunkSize = ReadInt32() * 4;
                long chunkStart = BaseStream.Position;
                long chunkEnd = BaseStream.Position + chunkSize - 8;
                int firstInstruction = instructions.Count;
                ReadShaderCode(chunkEnd, instructions);
                // An unbounded range's elements read at a fixed index, declared
                // once they are known.
                if (_shaderModel51 is { } read
                    && read.UnboundedLengthsRead.Any(range => range.Value > 1))
                {
                    _shaderModel51 = new ShaderModel51(_shifts, read.UnboundedLengthsRead);
                    instructions.RemoveRange(firstInstruction, instructions.Count - firstInstruction);
                    BaseStream.Position = chunkStart;
                    ReadShaderCode(chunkEnd, instructions);
                }
                AddUnboundedElements(resourceDefinitions);
            }
        }

        AssignOutputStreams(instructions);

        return new ShaderModel(
            majorVersion.Value,
            minorVersion.Value,
            shaderType.Value,
            inputSignatures,
            outputSignatures,
            patchConstantSignatures,
            constantDeclarations,
            resourceDefinitions,
            instructions)
        {
            Interfaces = interfaces,
        };
    }

    /// <summary>
    /// The IFCE chunk. Offsets count from the chunk's data. A class type's ID is
    /// its list index; fxc leaves the record's ID field zero.
    /// </summary>
    private ShaderInterfaces ReadInterfaces(int dataStart)
    {
        BaseStream.Position = dataStart;
        int classInstanceCount = ReadInt32();
        int classTypeCount = ReadInt32();
        int slotRecordCount = ReadInt32();
        ReadInt32(); // slot count
        ReadInt32(); // class instance offset
        int classTypeOffset = ReadInt32();
        int slotRecordOffset = ReadInt32();

        var interfaces = new ShaderInterfaces { ClassInstanceCount = classInstanceCount };
        for (int i = 0; i < classTypeCount; i++)
        {
            BaseStream.Position = dataStart + classTypeOffset + i * 12;
            int nameOffset = ReadInt32();
            BaseStream.Position = dataStart + nameOffset;
            interfaces.ClassTypeNames.Add(ReadStringNullTerminated());
        }
        for (int i = 0; i < slotRecordCount; i++)
        {
            BaseStream.Position = dataStart + slotRecordOffset + i * 16;
            int slotSpan = ReadInt32();
            int count = ReadInt32();
            int typeIdsOffset = ReadInt32();
            int tableIdsOffset = ReadInt32();
            var typeIds = new int[count];
            BaseStream.Position = dataStart + typeIdsOffset;
            for (int j = 0; j < count; j++)
            {
                typeIds[j] = ReadUInt16();
            }
            var tableIds = new int[count];
            BaseStream.Position = dataStart + tableIdsOffset;
            for (int j = 0; j < count; j++)
            {
                tableIds[j] = ReadInt32();
            }
            interfaces.SlotRecords.Add(new InterfaceSlotRecord
            {
                SlotSpan = slotSpan,
                TypeIds = typeIds,
                TableIds = tableIds,
            });
        }
        return interfaces;
    }

    /// <summary>
    /// Marks each instruction with its output stream when a geometry shader has
    /// several, since each stream numbers its own o# registers. A declaration
    /// belongs to the preceding dcl_stream, a write to the next emit.
    /// </summary>
    private static void AssignOutputStreams(List<Instruction> instructions)
    {
        var d3d10 = new List<D3D10Instruction>();
        int streamCount = 0;
        foreach (Instruction instruction in instructions)
        {
            if (instruction is D3D10Instruction d3d10Instruction)
            {
                d3d10.Add(d3d10Instruction);
                if (d3d10Instruction.Opcode == D3D10Opcode.DclStream)
                {
                    streamCount++;
                }
            }
        }
        if (streamCount < 2)
        {
            return;
        }

        int? declaredStream = null;
        foreach (D3D10Instruction instruction in d3d10)
        {
            if (instruction.Opcode == D3D10Opcode.DclStream)
            {
                declaredStream = instruction.GetParamRegisterNumber(0);
            }
            else if (instruction.Opcode.IsDeclaration())
            {
                instruction.Stream = declaredStream;
            }
        }

        int? emittedStream = null;
        for (int i = d3d10.Count - 1; i >= 0; i--)
        {
            D3D10Instruction instruction = d3d10[i];
            if (instruction.Opcode is D3D10Opcode.EmitStream or D3D10Opcode.CutStream
                or D3D10Opcode.EmitThenCutStream)
            {
                emittedStream = instruction.GetParamRegisterNumber(0);
                instruction.Stream = emittedStream;
            }
            else if (!instruction.Opcode.IsDeclaration())
            {
                instruction.Stream = emittedStream;
            }
        }
    }

    // The tiled-resource forms: their base opcode, whether the last operand is a
    // level-of-detail clamp, and their mnemonic.
    private static readonly Dictionary<D3D10Opcode, (D3D10Opcode Base, bool HasClamp, string Mnemonic)> StatusVariants = new()
    {
        [D3D10Opcode.Gather4S] = (D3D10Opcode.Gather4, false, "gather4_s"),
        [D3D10Opcode.Gather4CS] = (D3D10Opcode.Gather4C, false, "gather4_c_s"),
        [D3D10Opcode.Gather4PoS] = (D3D10Opcode.Gather4Po, false, "gather4_po_s"),
        [D3D10Opcode.Gather4PoCS] = (D3D10Opcode.Gather4PoC, false, "gather4_po_c_s"),
        [D3D10Opcode.LdS] = (D3D10Opcode.LD, false, "ld_s"),
        [D3D10Opcode.LdMsS] = (D3D10Opcode.LDMS, false, "ld_ms_s"),
        [D3D10Opcode.LdUavTypedS] = (D3D10Opcode.LdUAVTyped, false, "ld_uav_typed_s"),
        [D3D10Opcode.LdRawS] = (D3D10Opcode.LdRaw, false, "ld_raw_s"),
        [D3D10Opcode.LdStructuredS] = (D3D10Opcode.LdStructured, false, "ld_structured_s"),
        [D3D10Opcode.SampleLS] = (D3D10Opcode.SampleL, false, "sample_l_s"),
        [D3D10Opcode.SampleCLzS] = (D3D10Opcode.SampleCLZ, false, "sample_c_lz_s"),
        [D3D10Opcode.SampleClampS] = (D3D10Opcode.Sample, true, "sample_cl_s"),
        [D3D10Opcode.SampleBClampS] = (D3D10Opcode.SampleB, true, "sample_b_cl_s"),
        [D3D10Opcode.SampleDClampS] = (D3D10Opcode.SampleD, true, "sample_d_cl_s"),
        [D3D10Opcode.SampleCClampS] = (D3D10Opcode.SampleC, true, "sample_c_cl_s"),
    };

    /// <summary>
    /// `sample_cl_s dst, status, coord, t, s, clamp` as `sample dst, coord, t, s`
    /// with the clamp and then the status after: every operand of the base form
    /// keeps its index.
    /// </summary>
    private static (D3D10Opcode, uint[], int?, int?) MoveStatusOperands(
        D3D10Opcode opcode, D3D10Opcode baseOpcode, bool hasClamp, uint[] operandTokens)
    {
        var tokens = new D3D10OperandTokenCollection(operandTokens, opcode);
        List<uint[]> operands = [.. Enumerable.Range(0, tokens.OperandCount).Select(i => tokens.GetSpan(i).ToArray())];
        // fxc pads some of these (sample_c_lz_s, a sample_cl_s with a null result)
        // with a zero dword, which is no operand (a temp has an index): read as
        // one, it was taken for the clamp.
        if (operands is [.., [0]])
        {
            operands.RemoveAt(operands.Count - 1);
        }
        int count = operands.Count;
        uint[] status = operands[1];
        uint[] clamp = hasClamp ? operands[^1] : null;
        List<uint[]> reordered = [operands[0], .. operands.Skip(2).Take(count - 2 - (hasClamp ? 1 : 0))];
        int? clampOperand = null;
        if (clamp != null)
        {
            clampOperand = reordered.Count;
            reordered.Add(clamp);
        }
        int statusOperand = reordered.Count;
        reordered.Add(status);
        return (baseOpcode, [.. reordered.SelectMany(o => o)], statusOperand, clampOperand);
    }

    private bool _isShaderModel51;
    private ShaderModel51 _shaderModel51;
    private Dictionary<(char, int), int> _shifts = [];

    private void ReadShaderCode(long chunkEnd, List<Instruction> instructions)
    {
        while (BaseStream.Position < chunkEnd)
        {
            long instructionStart = BaseStream.Position;
            _rangeElement = 0;
            _rangeLength = 1;
            D3D10Instruction instruction = ReadInstruction();
            InstructionVerifier.Verify(instruction);
            instructions.Add(instruction);
            // A 5.1 range of registers, declared again for each after the first.
            long instructionEnd = BaseStream.Position;
            for (int element = 1; element < _rangeLength; element++)
            {
                BaseStream.Position = instructionStart;
                _rangeElement = element;
                instructions.Add(ReadInstruction());
            }
            BaseStream.Position = instructionEnd;
        }
    }

    // An unbounded range's elements after its first, as many as it is declared
    // over: reflection lists the first.
    private void AddUnboundedElements(List<ResourceDefinition> resourceDefinitions)
    {
        if (_shaderModel51 == null)
        {
            return;
        }
        for (int r = resourceDefinitions.Count - 1; r >= 0; r--)
        {
            ResourceDefinition first = resourceDefinitions[r];
            if (!first.IsUnbounded || !first.Name.EndsWith("[0]", StringComparison.Ordinal)
                || !_shaderModel51.UnboundedElements.TryGetValue(
                    (ShaderModel51.RegisterClass(first.ShaderInputType), first.BindPoint), out int length))
            {
                continue;
            }
            string name = first.Name[..^"[0]".Length];
            for (int k = length - 1; k >= 1; k--)
            {
                resourceDefinitions.Insert(r + 1, new ResourceDefinition(
                    $"{name}[{k}]",
                    first.ShaderInputType,
                    first.ResourceReturnType,
                    first.ResourceViewDimension,
                    first.NumSamples,
                    first.BindPoint + k,
                    1,
                    first.Flags)
                {
                    Space = first.Space,
                    DeclaredBindPoint = first.DeclaredBindPoint + k,
                    ElementType = first.ElementType,
                    IsUnbounded = true,
                });
            }
        }
    }
    private int _rangeElement;
    private int _rangeLength = 1;

    // Each 5.1 binding's range: its ID, register class, space and registers.
    private List<ShaderModel51.Range> ReadRanges(long bindingsStart, int count, int recordSize)
    {
        var ranges = new List<ShaderModel51.Range>();
        for (int i = 0; i < count; i++)
        {
            BaseStream.Position = bindingsStart + i * recordSize + 4;
            var type = (D3DShaderInputType)ReadInt32();
            BaseStream.Position = bindingsStart + i * recordSize + 20;
            int bindPoint = ReadInt32();
            int bindCount = ReadInt32();
            BaseStream.Position = bindingsStart + i * recordSize + 32;
            int space = ReadInt32();
            int id = ReadInt32();
            ranges.Add(new ShaderModel51.Range(ShaderModel51.RegisterClass(type), id, space, bindPoint, bindCount));
        }
        return ranges;
    }

    private int RangeShift(Dictionary<(char, int), int> shifts, long record, int recordSize,
        D3DShaderInputType type)
    {
        if (recordSize < 40)
        {
            return 0;
        }
        long position = BaseStream.Position;
        BaseStream.Position = record + 36;
        int id = ReadInt32();
        BaseStream.Position = position;
        return shifts.GetValueOrDefault((ShaderModel51.RegisterClass(type), id));
    }

    // The register space of a binding record, which only shader model 5.1's has.
    private int BindingSpace(long record, int recordSize)
    {
        if (recordSize < 40)
        {
            return 0;
        }
        long position = BaseStream.Position;
        BaseStream.Position = record + 32;
        int space = ReadInt32();
        BaseStream.Position = position;
        return space;
    }

    private D3D10Instruction ReadInstruction()
    {
        uint opcodeToken = ReadUInt32();
        D3D10Opcode opcode = (D3D10Opcode)(opcodeToken & 0x7FF);

        // customdata's length is in the next dword (counting both), not the opcode
        // token.
        if (opcode == D3D10Opcode.CustomData)
        {
            uint customDwordCount = ReadUInt32();
            var customData = new uint[customDwordCount < 2 ? 0 : customDwordCount - 2];
            for (int i = 0; i < customData.Length; i++)
            {
                customData[i] = ReadUInt32();
            }
            return D3D10Instruction.CreateCustomData(customData, _inputsAreVertexArrays);
        }

        int operandDwordCount = (int)((opcodeToken >> 24) & 0x7F) - 1;

        // Extended opcode tokens count towards the instruction length.
        int[] sampleOffsets = null;
        ResourceDimension? indexableDimension = null;
        int indexableStride = 0;
        int? indexableReturnTypes = null;
        uint extendedToken = opcodeToken;
        while ((extendedToken & 0x80000000) != 0)
        {
            extendedToken = ReadUInt32();
            operandDwordCount--;
            const int SampleControls = 1;
            const int ResourceDim = 2;
            const int ResourceReturnType = 3;
            switch (extendedToken & 0x3F)
            {
                case SampleControls:
                    sampleOffsets =
                    [
                        SignExtend4((extendedToken >> 9) & 0xF),
                        SignExtend4((extendedToken >> 13) & 0xF),
                        SignExtend4((extendedToken >> 17) & 0xF),
                    ];
                    break;
                case ResourceDim:
                    indexableDimension = (ResourceDimension)((extendedToken >> 6) & 0x1F);
                    indexableStride = (int)((extendedToken >> 11) & 0xFFFF);
                    break;
                case ResourceReturnType:
                    indexableReturnTypes = (int)((extendedToken >> 6) & 0xFFFF);
                    break;
            }
        }

        if (opcode == D3D10Opcode.DclGlobalFlags)
        {
            D3D10GlobalFlags globalFlags = (D3D10GlobalFlags)((opcodeToken >> 11) & 0x1ff);
            return new D3D10Instruction(opcode, globalFlags, _inputsAreVertexArrays);
        }

        if (opcode == D3D10Opcode.DclGSInputPrimitive)
        {
            D3D10Primitive inputPrimitive = (D3D10Primitive)((opcodeToken >> 11) & 0xff);
            return new D3D10Instruction(opcode, inputPrimitive, _inputsAreVertexArrays);
        }

        if (opcode == D3D10Opcode.DclGSOutputPrimitiveTopology)
        {
            D3D10PrimitiveTopology primitiveTopology = (D3D10PrimitiveTopology)((opcodeToken >> 11) & 0xff);
            return new D3D10Instruction(opcode, primitiveTopology, _inputsAreVertexArrays);
        }

        uint[] operandTokens = new uint[operandDwordCount];
        for (int i = 0; i < operandDwordCount; i++)
        {
            operandTokens[i] = ReadUInt32();
        }
        if (_isShaderModel51)
        {
            operandTokens = (_shaderModel51 ?? new ShaderModel51([])).Downlevel(
                opcode, operandTokens, _rangeElement, out _rangeLength);
        }

        // Bit 16 of a UAV declaration is globallycoherent, not a sample count.
        bool isUav = opcode is D3D10Opcode.DclUnorderedAccessViewTyped
            or D3D10Opcode.DclUnorderedAccessViewRaw or D3D10Opcode.DclUnorderedAccessViewStructured;
        if (opcode is D3D10Opcode.DclResource or D3D10Opcode.DclUnorderedAccessViewTyped)
        {
            var resourceDimension = (ResourceDimension)((opcodeToken >> 11) & 0x1F);
            int sampleCount = isUav ? 0 : (int)((opcodeToken >> 16) & 0x7F);
            return new D3D10Instruction(opcode, operandTokens, resourceDimension, _inputsAreVertexArrays)
            {
                ResourceSampleCount = sampleCount,
                IsGloballyCoherent = isUav && (opcodeToken & 0x10000) != 0,
            };
        }

        (int? statusOperand, int? clampOperand, string statusMnemonic) = (null, null, null);
        if (StatusVariants.TryGetValue(opcode, out var variant))
        {
            (opcode, operandTokens, statusOperand, clampOperand) =
                MoveStatusOperands(opcode, variant.Base, variant.HasClamp, operandTokens);
            statusMnemonic = variant.Mnemonic;
        }
        var instruction = new D3D10Instruction(opcode, operandTokens, _inputsAreVertexArrays)
        {
            StatusOperand = statusOperand,
            ClampOperand = clampOperand,
            StatusMnemonic = statusMnemonic,
        };
        instruction.Saturate = !opcode.IsDeclaration() && (opcodeToken & 0x2000) != 0;
        instruction.PreciseMask = opcode.IsDeclaration() ? 0 : (int)((opcodeToken >> 19) & 0xF);
        instruction.SampleOffsets = sampleOffsets;
        instruction.IndexableResourceDimension = indexableDimension;
        instruction.IndexableResourceStride = indexableStride;
        instruction.IndexableResourceReturnTypeToken = indexableReturnTypes;
        if (opcode == D3D10Opcode.DclUnorderedAccessViewStructured
            || opcode == D3D10Opcode.DclUnorderedAccessViewRaw)
        {
            // Bit 23, found from the bytecode rather than documentation.
            instruction.HasOrderPreservingCounter = (opcodeToken & 0x800000) != 0;
            instruction.IsGloballyCoherent = (opcodeToken & 0x10000) != 0;
        }
        if (opcode.HasBooleanTest())
        {
            instruction.TestNonZero = (opcodeToken & 0x40000) != 0;
        }
        if (opcode == D3D10Opcode.ResInfo)
        {
            instruction.ResInfoReturnType = (D3D10ResInfoReturnType)((opcodeToken >> 11) & 0x3);
        }
        // sampleinfo has one bit: 1 means uint (2 in resinfo's two bits).
        if (opcode == D3D10Opcode.SampleInfo)
        {
            instruction.ResInfoReturnType = ((opcodeToken >> 11) & 0x1) != 0
                ? D3D10ResInfoReturnType.Uint
                : D3D10ResInfoReturnType.Float;
        }
        if (opcode == D3D10Opcode.DclTessDomain)
        {
            instruction.TessellatorDomain = (D3D10TessellatorDomain)((opcodeToken >> 11) & 0x3);
        }
        if (opcode is D3D10Opcode.DclInputControlPointCount
            or D3D10Opcode.DclOutputControlPointCount)
        {
            instruction.ControlPointCount = (int)((opcodeToken >> 11) & 0x7F);
        }
        if (opcode == D3D10Opcode.DclTessPartitioning)
        {
            instruction.TessellatorPartitioning =
                (D3D10TessellatorPartitioning)((opcodeToken >> 11) & 0x7);
        }
        if (opcode == D3D10Opcode.DclTessOutputPrimitive)
        {
            instruction.TessellatorOutputPrimitive =
                (D3D10TessellatorOutputPrimitive)((opcodeToken >> 11) & 0x7);
        }
        if (opcode == D3D10Opcode.DclConstantBuffer)
        {
            instruction.IsDynamicallyIndexed = ((opcodeToken >> 11) & 0x1) != 0;
        }
        if (opcode == D3D10Opcode.Sync)
        {
            instruction.SyncFlags = (D3D10SyncFlags)((opcodeToken >> 11) & 0xF);
        }
        if (opcode == D3D10Opcode.DclInputPS
            || opcode == D3D10Opcode.DclInputPSSgv
            || opcode == D3D10Opcode.DclInputPSSiv)
        {
            instruction.InterpolationMode = (D3D10InterpolationMode)((opcodeToken >> 11) & 0xF);
        }
        if (opcode == D3D10Opcode.DclSampler)
        {
            instruction.SamplerMode = (D3D10SamplerMode)((opcodeToken >> 11) & 0xF);
        }
        return instruction;
    }

    private ShaderTypeInfo ReadShaderTypeInfo(int chunkOffset, int typeOffset)
    {
        BaseStream.Position = chunkOffset + typeOffset + 8;
        ParameterClass variableClass = (ParameterClass)ReadInt16();
        ParameterType variableType = (ParameterType)ReadInt16();
        short rows = ReadInt16();
        short columns = ReadInt16();
        short numElements = ReadInt16();
        short numStructMembers = ReadInt16();
        int firstMemberOffset = ReadInt32();

        // Interface and struct type names, at the end of the SM5 record.
        string name = null;
        if (_typesHaveNames && variableClass is ParameterClass.InterfacePointer or ParameterClass.Struct)
        {
            BaseStream.Position = chunkOffset + typeOffset + 8 + 32;
            int nameOffset = ReadInt32();
            if (nameOffset != 0)
            {
                BaseStream.Position = chunkOffset + nameOffset + 8;
                name = ReadStringNullTerminated();
            }
        }

        List<ShaderStructMemberInfo> memberInfo = null;
        if (numStructMembers > 0)
        {
            memberInfo = [];
            for (int member = 0; member < numStructMembers; member++)
            {
                // Reading a member type moves the stream.
                BaseStream.Position = chunkOffset + firstMemberOffset + member * 12 + 8;
                int memberNameOffset = ReadInt32();
                int memberTypeOffset = ReadInt32();
                int memberByteOffset = ReadInt32();

                BaseStream.Position = chunkOffset + memberNameOffset + 8;
                string memberName = ReadStringNullTerminated();
                memberInfo.Add(new ShaderStructMemberInfo(
                    memberName, ReadShaderTypeInfo(chunkOffset, memberTypeOffset), memberByteOffset));
            }
        }

        return new ShaderTypeInfo(
            variableClass, variableType, rows, columns, numElements, memberInfo)
        {
            Name = name,
        };
    }

    /// <summary>
    /// A resource declared inside a struct or a namespace is reflected by its
    /// path, `globals.tex` or `Samplers::Point`, which is no identifier: the dots
    /// and colons become underscores, as does a subscript inside the path
    /// (`x[1].s` is x_1_s). A subscript at the end, an array of resources, stays.
    /// </summary>
    private static string ResourceIdentifier(string name)
    {
        string path = System.Text.RegularExpressions.Regex.Replace(name, @"\[(\d+)\](?=[.:])", "_$1");
        return System.Text.RegularExpressions.Regex.Replace(path, "::|[.:]", "_");
    }

    // A texel offset is four bits, signed.
    private static int SignExtend4(uint value)
    {
        return (int)((value ^ 8) - 8);
    }

    private string ReadStringNullTerminated()
    {
        StringBuilder builder = new StringBuilder();
        char b;
        while ((b = (char)BaseStream.ReadByte()) != 0)
        {
            builder.Append(b);
        }
        return builder.ToString();
    }

    private void ReadSignatures(int chunkOffset, OperandType operandType,
        IList<RegisterSignature> signatures, bool hasStream = false, bool hasMinPrecision = false)
    {
        ReadInt32();
        int elementCount = ReadInt32();
        ReadInt32();
        long elementOffset = BaseStream.Position;

        int elementSize = (hasStream ? 28 : 24) + (hasMinPrecision ? 4 : 0);
        for (int i = 0; i < elementCount; i++)
        {
            BaseStream.Position = elementOffset + i * elementSize;
            int stream = hasStream ? ReadInt32() : 0;
            RegisterSignature signature = ReadSignature(chunkOffset, operandType, stream);
            if (hasMinPrecision)
            {
                BaseStream.Position = elementOffset + i * elementSize + elementSize - 4;
                signature.MinPrecision = ReadInt32();
            }
            signatures.Add(signature);
        }
    }

    private RegisterSignature ReadSignature(int chunkOffset, OperandType operandType,
        int stream = 0)
    {
        int nameOffset = ReadInt32();
        int index = ReadInt32();
        int valueType = ReadInt32();
        int componentType = ReadInt32();
        int registerNumber = ReadInt32();
        byte mask = ReadByte();
        byte readWriteMask = ReadByte();

        BaseStream.Position = chunkOffset + nameOffset + 8;
        string name = ReadStringNullTerminated();
        name = NormalizeSystemValueRegisterName(name);

        var register = new D3D10RegisterKey(operandType, registerNumber);
        return new RegisterSignature(register, name, index, mask, valueType, componentType,
            readWriteMask)
        {
            Stream = stream,
        };
    }

    private static string NormalizeSystemValueRegisterName(string name)
    {
        if (name == null)
        {
            return null;
        }
        if (name.Equals("SV_Position", StringComparison.OrdinalIgnoreCase))
        {
            return "SV_Position";
        }
        return name;
    }
}
