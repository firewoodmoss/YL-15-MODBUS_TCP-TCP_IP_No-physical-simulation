using Sim.Protocols.Modbus;

namespace Sim.Devices.ModbusRtu;

public class PressureSimulator : IModbusDevice
{
    public byte UnitId { get; set; } = 3;
    public string DeviceName => "数显气压表(站号3)";
    public bool IsEnabled { get; set; } = true;

    // 0001H: 压力值 (-101~1000 对应 -0.101~1.000 MPa, 或 SP15C -1013~1000)
    public short PressureValue { get; set; } = 500; // 0.500 MPa

    // 0010H: OUT目标值
    public short OutTarget { get; set; } = 400;

    // 0011H: OUT1上限值
    public short OutUpperLimit { get; set; } = 600;

    // 0012H: OUT1下限值
    public short OutLowerLimit { get; set; } = 200;

    // 0017H: 开关量输出状态 (0=OFF, 1=ON 报警)
    public ushort SwitchOutputStatus => (PressureValue > OutUpperLimit || PressureValue < OutLowerLimit) ? (ushort)1 : (ushort)0;

    public ModbusPdu? ProcessRequest(ModbusPdu req)
    {
        if (!IsEnabled) return null;

        if (req.FunctionCode == 0x03 || req.FunctionCode == 0x04)
        {
            if (req.Data.Length < 4) return ModbusPdu.CreateException(req.FunctionCode, 0x03);

            ushort startAddr = (ushort)((req.Data[0] << 8) | req.Data[1]);
            ushort count = (ushort)((req.Data[2] << 8) | req.Data[3]);

            byte[] resp = new byte[1 + count * 2];
            resp[0] = (byte)(count * 2);

            for (int i = 0; i < count; i++)
            {
                ushort addr = (ushort)(startAddr + i);
                ushort val = ReadRegister(addr);
                resp[1 + i * 2] = (byte)(val >> 8);
                resp[1 + i * 2 + 1] = (byte)(val & 0xFF);
            }

            return new ModbusPdu { FunctionCode = req.FunctionCode, Data = resp };
        }
        else if (req.FunctionCode == 0x06)
        {
            if (req.Data.Length < 4) return ModbusPdu.CreateException(0x06, 0x03);
            ushort addr = (ushort)((req.Data[0] << 8) | req.Data[1]);
            short val = (short)((req.Data[2] << 8) | req.Data[3]);

            if (addr == 0x0010) OutTarget = val;
            else if (addr == 0x0011) OutUpperLimit = val;
            else if (addr == 0x0012) OutLowerLimit = val;
            else if (addr == 0x0020 && val == 1) PressureValue = 0; // 复位归零

            return new ModbusPdu { FunctionCode = 0x06, Data = req.Data.ToArray() };
        }

        return ModbusPdu.CreateException(req.FunctionCode, 0x01);
    }

    private ushort ReadRegister(ushort addr)
    {
        return addr switch
        {
            0x0001 => (ushort)PressureValue,
            0x0010 => (ushort)OutTarget,
            0x0011 => (ushort)OutUpperLimit,
            0x0012 => (ushort)OutLowerLimit,
            0x0017 => SwitchOutputStatus,
            _ => 0
        };
    }
}
