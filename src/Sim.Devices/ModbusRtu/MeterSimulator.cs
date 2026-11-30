using Sim.Protocols.Modbus;

namespace Sim.Devices.ModbusRtu;

public class MeterSimulator : IModbusDevice
{
    public byte UnitId { get; set; } = 2;
    public string DeviceName => "智能电表(站号2)";
    public bool IsEnabled { get; set; } = true;

    // 测量值 (float 32位 IEEE754 ABCD)
    public float VoltageA { get; set; } = 220.5f;
    public float VoltageB { get; set; } = 221.0f;
    public float VoltageC { get; set; } = 219.8f;
    public float CurrentA { get; set; } = 1.500f;
    public float CurrentB { get; set; } = 1.499f;
    public float CurrentC { get; set; } = 1.501f;
    public float ActivePower { get; set; } = 330.75f; // 有功功率 W
    public float ReactivePower { get; set; } = 25.0f; // 无功功率 var
    public float PowerFactor { get; set; } = 0.98f;   // 功率因数
    public float Frequency { get; set; } = 50.0f;     // 频率 Hz

    // 电能 (int32 32位 ABCD, 单位 0.01 kWh)
    public int ActiveEnergy { get; set; } = 125600; // 1256.00 kWh

    public ModbusPdu? ProcessRequest(ModbusPdu req)
    {
        if (!IsEnabled) return null;

        if (req.FunctionCode == 0x03)
        {
            if (req.Data.Length < 4) return ModbusPdu.CreateException(0x03, 0x03);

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

            return new ModbusPdu { FunctionCode = 0x03, Data = resp };
        }

        return ModbusPdu.CreateException(req.FunctionCode, 0x01);
    }

    private ushort ReadRegister(ushort addr)
    {
        // 三相点表主要地址 (HEX):
        // 0x0026: Ua, 0x0028: Ub, 0x002A: Uc
        // 0x0036: Ia, 0x0038: Ib, 0x003A: Ic
        // 0x0044: 三相总有功 Ps
        // 0x004C: 三相总无功 Qs
        // 0x005C: 总功率因数 PFs
        // 0x005E: 频率 Freq
        // 0x0084: 正向有功电能 EPP (int32)
        // 同时兼容单相xls点表(38=Ua, 40=Ia, 42=Pa, 44=Qa, 48=PF, 50=Freq, 52=EPP)

        if (addr == 0x0026 || addr == 38) return GetFloatHigh(VoltageA);
        if (addr == 0x0027 || addr == 39) return GetFloatLow(VoltageA);
        if (addr == 0x0028) return GetFloatHigh(VoltageB);
        if (addr == 0x0029) return GetFloatLow(VoltageB);
        if (addr == 0x002A) return GetFloatHigh(VoltageC);
        if (addr == 0x002B) return GetFloatLow(VoltageC);

        if (addr == 0x0036 || addr == 40) return GetFloatHigh(CurrentA);
        if (addr == 0x0037 || addr == 41) return GetFloatLow(CurrentA);
        if (addr == 0x0038) return GetFloatHigh(CurrentB);
        if (addr == 0x0039) return GetFloatLow(CurrentB);
        if (addr == 0x003A) return GetFloatHigh(CurrentC);
        if (addr == 0x003B) return GetFloatLow(CurrentC);

        if (addr == 0x0044 || addr == 42) return GetFloatHigh(ActivePower);
        if (addr == 0x0045 || addr == 43) return GetFloatLow(ActivePower);

        if (addr == 0x004C || addr == 44) return GetFloatHigh(ReactivePower);
        if (addr == 0x004D || addr == 45) return GetFloatLow(ReactivePower);

        if (addr == 0x005C || addr == 48) return GetFloatHigh(PowerFactor);
        if (addr == 0x005D || addr == 49) return GetFloatLow(PowerFactor);

        if (addr == 0x005E || addr == 50) return GetFloatHigh(Frequency);
        if (addr == 0x005F || addr == 51) return GetFloatLow(Frequency);

        if (addr == 0x0084 || addr == 52) return (ushort)((ActiveEnergy >> 16) & 0xFFFF);
        if (addr == 0x0085 || addr == 53) return (ushort)(ActiveEnergy & 0xFFFF);

        return 0;
    }

    private static ushort GetFloatHigh(float val)
    {
        byte[] b = BitConverter.GetBytes(val);
        if (BitConverter.IsLittleEndian) Array.Reverse(b);
        return (ushort)((b[0] << 8) | b[1]);
    }

    private static ushort GetFloatLow(float val)
    {
        byte[] b = BitConverter.GetBytes(val);
        if (BitConverter.IsLittleEndian) Array.Reverse(b);
        return (ushort)((b[2] << 8) | b[3]);
    }
}
