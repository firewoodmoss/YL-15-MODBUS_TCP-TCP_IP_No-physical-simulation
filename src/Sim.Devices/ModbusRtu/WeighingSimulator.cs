using Sim.Protocols.Modbus;

namespace Sim.Devices.ModbusRtu;

public class WeighingSimulator : IModbusDevice
{
    public byte UnitId { get; set; } = 5;
    public string DeviceName => "高精度测力称重仪(站号5)";
    public bool IsEnabled { get; set; } = true;

    // 实时测量值 (kg)
    public float WeightValue { get; set; } = 25.40f;
    public float PeakValue { get; set; } = 30.00f;
    public float ValleyValue { get; set; } = 0.00f;

    // 运行状态与报警
    public int RunStatus { get; set; } = 0; // 稳定
    public int AlarmStatus { get; set; } = 0;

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
        else if (req.FunctionCode == 0x10 || req.FunctionCode == 0x06)
        {
            // 通讯命令写入 (0x022A / 0x062A 清零去皮等)
            if (req.FunctionCode == 0x10 && req.Data.Length >= 4)
            {
                ushort addr = (ushort)((req.Data[0] << 8) | req.Data[1]);
                if (addr == 0x022A || addr == 0x062A)
                {
                    WeightValue = 0; // 清零/去皮
                }
                byte[] resp = new byte[4];
                Array.Copy(req.Data, 0, resp, 0, 4);
                return new ModbusPdu { FunctionCode = 0x10, Data = resp };
            }
            return new ModbusPdu { FunctionCode = req.FunctionCode, Data = req.Data.ToArray() };
        }

        return ModbusPdu.CreateException(req.FunctionCode, 0x01);
    }

    private ushort ReadRegister(ushort addr)
    {
        // 手册映射：
        // 浮点型 0x0206(或4500): 测量值 float 32位 ABCD
        // 浮点型 0x0208(或4502): 峰值
        // 浮点型 0x020A: 谷值
        // 整型   0x0606(或4000): 测量值 long 32位
        // 整型   0x0608(或4002): 峰值 long

        if (addr == 0x0206 || addr == 4500) return GetFloatHigh(WeightValue);
        if (addr == 0x0207 || addr == 4501) return GetFloatLow(WeightValue);
        if (addr == 0x0208 || addr == 4502) return GetFloatHigh(PeakValue);
        if (addr == 0x0209 || addr == 4503) return GetFloatLow(PeakValue);
        if (addr == 0x020A) return GetFloatHigh(ValleyValue);
        if (addr == 0x020B) return GetFloatLow(ValleyValue);

        if (addr == 0x0606 || addr == 4000)
        {
            int longVal = (int)(WeightValue * 100);
            return (ushort)((longVal >> 16) & 0xFFFF);
        }
        if (addr == 0x0607 || addr == 4001)
        {
            int longVal = (int)(WeightValue * 100);
            return (ushort)(longVal & 0xFFFF);
        }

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
