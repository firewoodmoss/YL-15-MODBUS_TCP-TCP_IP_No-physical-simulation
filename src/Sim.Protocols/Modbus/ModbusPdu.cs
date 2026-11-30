namespace Sim.Protocols.Modbus;

public class ModbusPdu
{
    public byte FunctionCode { get; set; }
    public byte[] Data { get; set; } = Array.Empty<byte>();

    public bool IsException => (FunctionCode & 0x80) != 0;

    public static ModbusPdu CreateException(byte functionCode, byte exceptionCode)
    {
        return new ModbusPdu
        {
            FunctionCode = (byte)(functionCode | 0x80),
            Data = new byte[] { exceptionCode }
        };
    }
}
