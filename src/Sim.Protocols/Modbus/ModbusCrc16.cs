namespace Sim.Protocols.Modbus;

public static class ModbusCrc16
{
    public static ushort Calculate(ReadOnlySpan<byte> data)
    {
        ushort crc = 0xFFFF;
        for (int i = 0; i < data.Length; i++)
        {
            crc ^= data[i];
            for (int j = 0; j < 8; j++)
            {
                if ((crc & 0x0001) != 0)
                {
                    crc = (ushort)((crc >> 1) ^ 0xA001);
                }
                else
                {
                    crc = (ushort)(crc >> 1);
                }
            }
        }
        return crc;
    }

    public static bool CheckCrc(ReadOnlySpan<byte> frame)
    {
        if (frame.Length < 3) return false;
        ushort calculated = Calculate(frame.Slice(0, frame.Length - 2));
        ushort received = (ushort)(frame[frame.Length - 2] | (frame[frame.Length - 1] << 8)); // 低字节在前，高字节在后
        return calculated == received;
    }
}
