using HlslDecompiler.Util;
using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace HlslDecompiler.DirectXShaderModel;

public class ConstantTableCommentReader : BinaryReader
{
    private readonly bool _bigEndian;

    public ConstantTableCommentReader(D3D9Instruction instruction)
        : base(ReadRawTable(instruction))
    {
    }

    /// <summary>A table on its own, as the Xbox 360 stores it: big-endian.</summary>
    public ConstantTableCommentReader(Stream table, bool bigEndian)
        : base(table)
    {
        _bigEndian = bigEndian;
    }

    public override short ReadInt16() =>
        _bigEndian ? BinaryPrimitives.ReverseEndianness(base.ReadInt16()) : base.ReadInt16();

    public override ushort ReadUInt16() =>
        _bigEndian ? BinaryPrimitives.ReverseEndianness(base.ReadUInt16()) : base.ReadUInt16();

    public override int ReadInt32() =>
        _bigEndian ? BinaryPrimitives.ReverseEndianness(base.ReadInt32()) : base.ReadInt32();

    public override uint ReadUInt32() =>
        _bigEndian ? BinaryPrimitives.ReverseEndianness(base.ReadUInt32()) : base.ReadUInt32();

    public ConstantTable ReadTable()
    {
        if (BaseStream.Length == 0)
        {
            return new ConstantTable();
        }

        // D3DXSHADER_CONSTANTTABLE
        int ctabSize = ReadInt32();
        System.Diagnostics.Debug.Assert(ctabSize == 0x1C);
        long creatorPosition = ReadInt32();

        uint version = ReadUInt32();
        int minorVersion = (int)(version & 0xFF);
        int majorVersion = (int)((version >> 8) & 0xFF);
        var shaderType = (ShaderType)(version >> 16);

        int numConstants = ReadInt32();
        long constantInfoPosition = ReadInt32();
        ShaderFlags shaderFlags = (ShaderFlags)ReadInt32();

        long shaderModelPosition = ReadInt32();

        BaseStream.Position = creatorPosition;
        string compilerInfo = ReadStringNullTerminated();

        BaseStream.Position = shaderModelPosition;
        string shaderModel = ReadStringNullTerminated();

        IList<D3D9ConstantDeclaration> declarations = [];
        for (int i = 0; i < numConstants; i++)
        {
            BaseStream.Position = constantInfoPosition + i * 20;
            D3D9ConstantDeclaration constant = ReadConstantDeclaration();
            declarations.Add(constant);
        }

        return new ConstantTable(minorVersion, majorVersion, shaderType, shaderFlags, compilerInfo, shaderModel, declarations);
    }

    private D3D9ConstantDeclaration ReadConstantDeclaration()
    {
        // D3DXSHADER_CONSTANTINFO
        int nameOffset = ReadInt32();
        RegisterSet registerSet = (RegisterSet)ReadInt16();
        short registerIndex = ReadInt16();
        short registerCount = ReadInt16();
        // Reserved: fxc sets it ((index << 2) | 2) on a constant the source bound.
        short reserved = ReadInt16();
        int typeInfoOffset = ReadInt32();
        int defaultValueOffset = ReadInt32();

        BaseStream.Position = nameOffset;
        string name = ReadStringNullTerminated();

        BaseStream.Position = typeInfoOffset;
        ShaderTypeInfo typeInfo = ReadTypeInfo();

        byte[] defaultValue = null;
        if (defaultValueOffset != 0)
        {
            BaseStream.Position = defaultValueOffset;
            defaultValue = ReadDefaultValue(typeInfo, registerCount);
        }

        return new D3D9ConstantDeclaration(name, registerSet, registerIndex, registerCount, typeInfo, defaultValue)
        {
            IsBound = reserved != 0,
        };
    }

    /// <summary>
    /// A default value is a register per array element, struct member and matrix
    /// row or column; each holds up to four components. An Xbox 360 table stores
    /// it big-endian, so it is read back little-endian for the writers. fxc stores
    /// every element of an array; an Xbox 360 table stores only the registers its
    /// window covers, and the table's strings follow them.
    /// </summary>
    private byte[] ReadDefaultValue(ShaderTypeInfo typeInfo, int registerCount)
    {
        int registers = typeInfo.DefaultValueRegisterCount;
        if (_bigEndian)
        {
            registers = Math.Min(registers, registerCount);
        }
        if (registers == 0)
        {
            return null;
        }
        byte[] value = ReadBytes(registers * 16);
        if (_bigEndian)
        {
            for (int i = 0; i < value.Length; i += 4)
            {
                Array.Reverse(value, i, 4);
            }
        }
        return value;
    }

    private ShaderTypeInfo ReadTypeInfo()
    {
        // D3DXSHADER_TYPEINFO
        ParameterClass cl = (ParameterClass)ReadInt16();
        ParameterType type = (ParameterType)ReadInt16();
        short rows = ReadInt16();
        short columns = ReadInt16();
        short numElements = ReadInt16();
        short numStructMembers = ReadInt16();
        int structMemberInfoOffset = ReadInt32();

        IList<ShaderStructMemberInfo> memberInfo = null;
        if (cl == ParameterClass.Struct)
        {
            // D3DXSHADER_STRUCTMEMBERINFO
            memberInfo = new List<ShaderStructMemberInfo>();
            for (int i = 0; i < numStructMembers; i++)
            {
                BaseStream.Position = structMemberInfoOffset + i * 8;

                int structMemberNameOffset = ReadInt32();
                int structMemberTypeInfoOffset = ReadInt32();

                BaseStream.Position = structMemberNameOffset;
                string structMemberName = ReadStringNullTerminated();

                BaseStream.Position = structMemberTypeInfoOffset;
                ShaderTypeInfo typeInfo = ReadTypeInfo();
                memberInfo.Add(new ShaderStructMemberInfo(structMemberName, typeInfo));
            }
        }

        return new ShaderTypeInfo(cl, type, rows, columns, numElements, memberInfo);
    }

    private static MemoryStream ReadRawTable(D3D9Instruction instruction)
    {
        System.Diagnostics.Debug.Assert(instruction.Opcode == Opcode.Comment);

        if (instruction.Params[0] != FourCC.Make("CTAB"))
        {
            return new MemoryStream();
        }

        byte[] constantTable = new byte[instruction.Params.Count * 4];
        for (int i = 1; i < instruction.Params.Count; i++)
        {
            constantTable[i * 4 - 4] = (byte)(instruction.Params[i] & 0xFF);
            constantTable[i * 4 - 3] = (byte)((instruction.Params[i] >> 8) & 0xFF);
            constantTable[i * 4 - 2] = (byte)((instruction.Params[i] >> 16) & 0xFF);
            constantTable[i * 4 - 1] = (byte)((instruction.Params[i] >> 24) & 0xFF);
        }

        return new MemoryStream(constantTable);
    }

    private string ReadStringNullTerminated()
    {
        var builder = new StringBuilder();
        char b;
        while ((b = (char)BaseStream.ReadByte()) != 0)
        {
            builder.Append(b);
        }
        return builder.ToString();
    }
}
