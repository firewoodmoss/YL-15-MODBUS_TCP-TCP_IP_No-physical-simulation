namespace Sim.Protocols.Modbus;

public class ModbusTcpFrame
{
    public ushort TransactionId { get; set; }
    public ushort ProtocolId { get; set; } = 0; // 0 = Modbus
    public ushort Length { get; set; }
    public byte UnitId { get; set; }
    public ModbusPdu Pdu { get; set; } = new();

    public byte[] ToBytes()
    {
        // Length = 1 byte UnitId + 1 byte FunctionCode + Pdu.Data.Length
        ushort len = (ushort)(1 + 1 + Pdu.Data.Length);
        byte[] frame = new byte[6 + len];
        frame[0] = (byte)(TransactionId >> 8);
        frame[1] = (byte)(TransactionId & 0xFF);
        frame[2] = (byte)(ProtocolId >> 8);
        frame[3] = (byte)(ProtocolId & 0xFF);
        frame[4] = (byte)(len >> 8);
        frame[5] = (byte)(len & 0xFF);
        frame[6] = UnitId;
        frame[7] = Pdu.FunctionCode;
        if (Pdu.Data.Length > 0)
        {
            Array.Copy(Pdu.Data, 0, frame, 8, Pdu.Data.Length);
        }
        return frame;
    }

    public static bool TryParse(ReadOnlySpan<byte> buffer, out ModbusTcpFrame? frame, out int consumed)
    {
        frame = null;
        consumed = 0;

        if (buffer.Length < 7)
            return false;

        ushort txId = (ushort)((buffer[0] << 8) | buffer[1]);
        ushort protoId = (ushort)((buffer[2] << 8) | buffer[3]);
        ushort length = (ushort)((buffer[4] << 8) | buffer[5]);

        if (buffer.Length < 6 + length)
            return false; // 等待完整帧

        byte unitId = buffer[6];
        byte fnCode = buffer[7];
        int dataLen = length - 2; // 减去 unitId(1) 和 fnCode(1)
        byte[] data = new byte[dataLen];
        if (dataLen > 0)
        {
            buffer.Slice(8, dataLen).CopyTo(data);
        }

        frame = new ModbusTcpFrame
        {
            TransactionId = txId,
            ProtocolId = protoId,
            Length = length,
            UnitId = unitId,
            Pdu = new ModbusPdu
            {
                FunctionCode = fnCode,
                Data = data
            }
        };

        consumed = 6 + length;
        return true;
    }
}
