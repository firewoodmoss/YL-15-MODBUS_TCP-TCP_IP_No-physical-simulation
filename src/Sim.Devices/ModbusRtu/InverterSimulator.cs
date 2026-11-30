using Sim.Protocols.Modbus;

namespace Sim.Devices.ModbusRtu;

public class InverterSimulator : IModbusDevice
{
    public byte UnitId { get; set; } = 4;
    public string DeviceName => "汇川变频器MD200(站号4)";
    public bool IsEnabled { get; set; } = true;

    // 2000H: 控制命令 (1=正转, 2=反转, 5=自由停机, 6=减速停机, 7=故障复位)
    public ushort ControlCommand { get; set; } = 6;

    // 3000H: 运行状态 (1=正转, 2=反转, 3=停机)
    public ushort RunStatus { get; set; } = 3;

    // 1000H: 通讯设定值 (-10000~10000 对应 -100.00% ~ 100.00% 相对最大频率50Hz)
    public short FrequencySetRatio { get; set; } = 10000; // 默认 100% = 50.00 Hz

    // 1001H: 运行频率 (0.01 Hz)
    public ushort RunFrequency { get; set; } = 0;

    // 1004H: 输出电流 (0.01 A)
    public ushort OutputCurrent { get; set; } = 0;

    // 8000H: 故障代码 (0=无故障, 0x02=过流, 0x10=通讯异常等)
    public ushort FaultCode { get; set; } = 0;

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
        else if (req.FunctionCode == 0x06)
        {
            if (req.Data.Length < 4) return ModbusPdu.CreateException(0x06, 0x03);
            ushort addr = (ushort)((req.Data[0] << 8) | req.Data[1]);
            ushort val = (ushort)((req.Data[2] << 8) | req.Data[3]);

            if (addr == 0x2000)
            {
                ControlCommand = val;
                if (val == 1) // 正转
                {
                    RunStatus = 1;
                    RunFrequency = (ushort)Math.Abs(FrequencySetRatio * 50 / 100);
                    OutputCurrent = 245; // 2.45 A
                }
                else if (val == 2) // 反转
                {
                    RunStatus = 2;
                    RunFrequency = (ushort)Math.Abs(FrequencySetRatio * 50 / 100);
                    OutputCurrent = 245;
                }
                else if (val == 5 || val == 6) // 停机
                {
                    RunStatus = 3;
                    RunFrequency = 0;
                    OutputCurrent = 0;
                }
                else if (val == 7) // 故障复位
                {
                    FaultCode = 0;
                }
            }
            else if (addr == 0x1000)
            {
                FrequencySetRatio = (short)val;
                if (RunStatus == 1 || RunStatus == 2)
                {
                    RunFrequency = (ushort)Math.Abs(FrequencySetRatio * 50 / 100);
                }
            }

            return new ModbusPdu { FunctionCode = 0x06, Data = req.Data.ToArray() };
        }

        return ModbusPdu.CreateException(req.FunctionCode, 0x01);
    }

    private ushort ReadRegister(ushort addr)
    {
        return addr switch
        {
            0x1000 => (ushort)FrequencySetRatio,
            0x1001 => RunFrequency,
            0x1004 => OutputCurrent,
            0x3000 => RunStatus,
            0x8000 => FaultCode,
            0xF00A => 0x1388, // F0-10 最大频率 50.00 Hz
            _ => 0
        };
    }
}
