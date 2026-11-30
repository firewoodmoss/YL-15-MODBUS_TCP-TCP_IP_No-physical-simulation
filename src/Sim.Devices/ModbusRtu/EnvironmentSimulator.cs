using Sim.Protocols.Modbus;

namespace Sim.Devices.ModbusRtu;

public class EnvironmentSimulator : IModbusDevice
{
    public byte UnitId { get; set; } = 1;
    public string DeviceName => "环境感知仪(站号1)";
    public bool IsEnabled { get; set; } = true;

    // 监测参数 (全部支持界面自由调节)
    public ushort Pm25 { get; set; } = 18;      // 0000H: PM2.5 (ug/m3) 实际值
    public ushort Pm10 { get; set; } = 35;      // 0001H: PM10 (ug/m3) 实际值
    public short Humidity { get; set; } = 550;  // 0002H: 湿度 55.0%RH (放大10倍)
    public short Temperature { get; set; } = 256; // 0003H: 温度 25.6℃ (放大10倍，有符号)
    public ushort Pressure { get; set; } = 1013; // 0004H: 大气压 101.3 kPa (放大10倍)
    public uint Lux { get; set; } = 500;        // 0005H~0006H: 光照度 500 Lux (32位高低字)
    public ushort Tvoc { get; set; } = 120;     // 0007H: TVOC 120 ppb
    public ushort Co2 { get; set; } = 450;      // 0008H: CO2 450 ppm
    public ushort Formaldehyde { get; set; } = 2; // 0009H: 甲醛 0.02 ppm (放大100倍)
    public ushort Noise { get; set; } = 485;    // 0013H: 噪声 48.5 dB (放大10倍)

    public ModbusPdu? ProcessRequest(ModbusPdu req)
    {
        if (!IsEnabled) return null; // 离线不应答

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
            // 支持写校准值
            return new ModbusPdu { FunctionCode = 0x06, Data = req.Data.ToArray() };
        }

        return ModbusPdu.CreateException(req.FunctionCode, 0x01);
    }

    private ushort ReadRegister(ushort addr)
    {
        return addr switch
        {
            0x0000 => Pm25,
            0x0001 => Pm10,
            0x0002 => (ushort)Humidity,
            0x0003 => (ushort)Temperature,
            0x0004 => Pressure,
            0x0005 => (ushort)(Lux >> 16),
            0x0006 => (ushort)(Lux & 0xFFFF),
            0x0007 => Tvoc,
            0x0008 => Co2,
            0x0009 => Formaldehyde,
            0x0013 => Noise,
            _ => 0
        };
    }
}
