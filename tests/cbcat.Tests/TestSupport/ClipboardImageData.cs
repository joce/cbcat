using System.Buffers.Binary;

namespace Cbcat.Tests.TestSupport;

internal static class ClipboardImageData
{
    public static byte[] CreateDib()
    {
        var bytes = new byte[40 + 4];
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(0, 4), 40);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(4, 4), 1);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(8, 4), 1);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(12, 2), 1);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(14, 2), 32);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(20, 4), 4);
        bytes[40] = 0x10;
        bytes[41] = 0x20;
        bytes[42] = 0x30;
        bytes[43] = 0xFF;
        return bytes;
    }

    public static byte[] CreateDibV5()
    {
        var bytes = new byte[124 + 4];
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(0, 4), 124);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(4, 4), 1);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(8, 4), 1);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(12, 2), 1);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(14, 2), 32);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(20, 4), 4);
        bytes[124] = 0xAA;
        bytes[125] = 0xBB;
        bytes[126] = 0xCC;
        bytes[127] = 0xFF;
        return bytes;
    }
}
