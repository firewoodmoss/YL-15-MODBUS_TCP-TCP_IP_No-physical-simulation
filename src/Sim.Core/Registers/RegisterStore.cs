namespace Sim.Core.Registers;

public class RegisterStore
{
    private readonly Dictionary<ushort, ushort> _holdingRegisters = new();
    private readonly object _lock = new();

    public ushort ReadHolding(ushort address)
    {
        lock (_lock)
        {
            return _holdingRegisters.TryGetValue(address, out var val) ? val : (ushort)0;
        }
    }

    public ushort[] ReadHoldingRange(ushort startAddress, ushort count)
    {
        lock (_lock)
        {
            var res = new ushort[count];
            for (ushort i = 0; i < count; i++)
            {
                ushort addr = (ushort)(startAddress + i);
                res[i] = _holdingRegisters.TryGetValue(addr, out var val) ? val : (ushort)0;
            }
            return res;
        }
    }

    public void WriteHolding(ushort address, ushort value)
    {
        lock (_lock)
        {
            _holdingRegisters[address] = value;
        }
    }

    public void WriteHoldingRange(ushort startAddress, ushort[] values)
    {
        lock (_lock)
        {
            for (ushort i = 0; i < values.Length; i++)
            {
                _holdingRegisters[(ushort)(startAddress + i)] = values[i];
            }
        }
    }

    public void Clear()
    {
        lock (_lock)
        {
            _holdingRegisters.Clear();
        }
    }

    // Float 32位 IEEE754 大端 ABCD (High word first)
    public float ReadFloatABCD(ushort startAddress)
    {
        var regs = ReadHoldingRange(startAddress, 2);
        byte[] bytes = new byte[4];
        bytes[0] = (byte)(regs[0] >> 8);
        bytes[1] = (byte)(regs[0] & 0xFF);
        bytes[2] = (byte)(regs[1] >> 8);
        bytes[3] = (byte)(regs[1] & 0xFF);
        if (BitConverter.IsLittleEndian)
            Array.Reverse(bytes);
        return BitConverter.ToSingle(bytes, 0);
    }

    public void WriteFloatABCD(ushort startAddress, float value)
    {
        byte[] bytes = BitConverter.GetBytes(value);
        if (BitConverter.IsLittleEndian)
            Array.Reverse(bytes);
        ushort high = (ushort)((bytes[0] << 8) | bytes[1]);
        ushort low = (ushort)((bytes[2] << 8) | bytes[3]);
        WriteHoldingRange(startAddress, new[] { high, low });
    }

    // Int32 大端 ABCD
    public int ReadInt32ABCD(ushort startAddress)
    {
        var regs = ReadHoldingRange(startAddress, 2);
        return (regs[0] << 16) | regs[1];
    }

    public void WriteInt32ABCD(ushort startAddress, int value)
    {
        ushort high = (ushort)((value >> 16) & 0xFFFF);
        ushort low = (ushort)(value & 0xFFFF);
        WriteHoldingRange(startAddress, new[] { high, low });
    }
}
