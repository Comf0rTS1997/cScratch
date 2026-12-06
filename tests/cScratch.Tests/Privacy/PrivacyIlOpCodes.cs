using System.Reflection;
using System.Reflection.Emit;
using System.Reflection.Metadata;

namespace cScratch.Tests.Privacy;

/// <summary>Decodes IL opcodes and skips their operands so a method body can be walked token by token.</summary>
internal static class PrivacyIlOpCodes
{
    private const byte TwoByteOpCodePrefix = 0xFE;
    private const int BitsPerByte = 8;
    private const int ByteOperandSize = 1;
    private const int ShortOperandSize = 2;
    private const int IntOperandSize = 4;
    private const int LongOperandSize = 8;

    private static readonly Dictionary<short, OpCode> opCodes = CreateTable();

    public static OpCode Read(ref BlobReader il)
    {
        byte first = il.ReadByte();
        short value = first == TwoByteOpCodePrefix ? unchecked((short)((first << BitsPerByte) | il.ReadByte())) : first;
        return opCodes[value];
    }

    /// <summary>Whether the operand is a metadata token that can name a method or field.</summary>
    public static bool HasMemberToken(OpCode opCode)
    {
        return opCode.OperandType is OperandType.InlineMethod or OperandType.InlineField or OperandType.InlineTok;
    }

    public static void SkipOperand(ref BlobReader il, OpCode opCode)
    {
        if (opCode.OperandType == OperandType.InlineSwitch)
        {
            int targets = il.ReadInt32();
            il.Offset += targets * IntOperandSize;
            return;
        }

        il.Offset += OperandSize(opCode.OperandType);
    }

    private static int OperandSize(OperandType operandType)
    {
        return operandType switch
        {
            OperandType.InlineNone => 0,
            OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar => ByteOperandSize,
            OperandType.InlineVar => ShortOperandSize,
            OperandType.InlineI8 or OperandType.InlineR => LongOperandSize,
            _ => IntOperandSize
        };
    }

    private static Dictionary<short, OpCode> CreateTable()
    {
        Dictionary<short, OpCode> table = [];
        foreach (FieldInfo field in typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            OpCode opCode = (OpCode)field.GetValue(null)!;
            table.TryAdd(opCode.Value, opCode);
        }

        return table;
    }
}
