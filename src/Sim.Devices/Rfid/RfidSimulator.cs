using System.Collections.ObjectModel;
using Sim.Protocols.Modbus;

namespace Sim.Devices.Rfid;

public class RfidSimulator : IModbusDevice
{
    public byte UnitId { get; set; } = 1;
    public string DeviceName { get; set; } = "RFID读写器1";
    public bool IsEnabled { get; set; } = true;

    // 系统固件版本 (高字节版本号如0x10表示V1.0，低字节错误码)
    public ushort FirmwareVersion { get; set; } = 0x1000;

    // 错误模式配置：true = 返回异常帧 83/90 + 错误码; false = 返回正确帧但数据全0
    public bool ErrorResponseMode { get; set; } = true;

    // 卡片库：卡片1 ~ 卡片10
    public ObservableCollection<RfidCard> CardList { get; } = new();

    // 当前选中的卡片，null 表示“无卡片”
    private RfidCard? _activeCard;
    public RfidCard? ActiveCard
    {
        get => _activeCard;
        set => _activeCard = value;
    }

    public RfidSimulator(string deviceName = "RFID读写器")
    {
        DeviceName = deviceName;

        // 初始化 1号卡片 ~ 10号卡片
        // 1号卡默认保留晨控手册标准示例 UID: EF 1F 39 C0 50 01 04 E0
        CardList.Add(new RfidCard
        {
            CardNumber = "1号卡片",
            Uid = new byte[] { 0xEF, 0x1F, 0x39, 0xC0, 0x50, 0x01, 0x04, 0xE0 }
        });

        for (int i = 2; i <= 10; i++)
        {
            CardList.Add(new RfidCard
            {
                CardNumber = $"{i}号卡片",
                // ISO15693 真实高频标签格式: E0 04 01 00 20 26 00 [i]
                Uid = new byte[] { 0xE0, 0x04, 0x01, 0x00, 0x20, 0x26, 0x00, (byte)i }
            });
        }

        // 默认放上 1号卡片
        ActiveCard = CardList[0];
    }

    public ModbusPdu? ProcessRequest(ModbusPdu req)
    {
        if (!IsEnabled) return null; // 离线不响应

        switch (req.FunctionCode)
        {
            case 0x03:
                return HandleReadHolding(req.Data);

            case 0x06:
                return HandleWriteSingle(req.Data);

            case 0x10:
                return HandleWriteMultiple(req.Data);

            default:
                return ModbusPdu.CreateException(req.FunctionCode, 0x01);
        }
    }

    private ModbusPdu HandleReadHolding(ReadOnlySpan<byte> reqData)
    {
        if (reqData.Length < 4)
            return ModbusPdu.CreateException(0x03, 0x03);

        ushort startAddr = (ushort)((reqData[0] << 8) | reqData[1]);
        ushort count = (ushort)((reqData[2] << 8) | reqData[3]);

        bool isTagAccess = (startAddr + count > 0x000A);

        if (isTagAccess && ActiveCard == null)
        {
            if (ErrorResponseMode)
            {
                return ModbusPdu.CreateException(0x03, 0x01); // 1 = 无电子标签
            }
            else
            {
                byte[] zeroResp = new byte[1 + count * 2];
                zeroResp[0] = (byte)(count * 2);
                return new ModbusPdu { FunctionCode = 0x03, Data = zeroResp };
            }
        }

        byte[] respData = new byte[1 + count * 2];
        respData[0] = (byte)(count * 2);

        for (int i = 0; i < count; i++)
        {
            ushort addr = (ushort)(startAddr + i);
            ushort regValue = ReadRegisterValue(addr);

            respData[1 + i * 2] = (byte)(regValue >> 8);
            respData[1 + i * 2 + 1] = (byte)(regValue & 0xFF);
        }

        return new ModbusPdu { FunctionCode = 0x03, Data = respData };
    }

    private ushort ReadRegisterValue(ushort addr)
    {
        if (addr == 0x0000) return FirmwareVersion;

        if (addr == 0x0001)
        {
            if (ActiveCard == null) return 0;
            return 0x0003;
        }

        if (addr >= 0x0002 && addr <= 0x0009) return 0;

        if (addr >= 0x000A && addr <= 0x000D)
        {
            if (ActiveCard == null) return 0;
            int offset = (addr - 0x000A) * 2;
            if (offset + 1 < ActiveCard.Uid.Length)
            {
                return (ushort)((ActiveCard.Uid[offset] << 8) | ActiveCard.Uid[offset + 1]);
            }
            return 0;
        }

        if (addr >= 0x000E)
        {
            if (ActiveCard == null) return 0;
            int byteOffset = (addr - 0x000E) * 2;
            if (byteOffset + 1 < ActiveCard.UserData.Length)
            {
                return (ushort)((ActiveCard.UserData[byteOffset] << 8) | ActiveCard.UserData[byteOffset + 1]);
            }
            return 0;
        }

        return 0;
    }

    private ModbusPdu HandleWriteSingle(ReadOnlySpan<byte> reqData)
    {
        if (reqData.Length < 4)
            return ModbusPdu.CreateException(0x06, 0x03);

        ushort addr = (ushort)((reqData[0] << 8) | reqData[1]);
        ushort val = (ushort)((reqData[2] << 8) | reqData[3]);

        if (addr < 0x000E)
            return ModbusPdu.CreateException(0x06, 0x02);

        if (ActiveCard == null)
            return ModbusPdu.CreateException(0x06, 0x01);

        int byteOffset = (addr - 0x000E) * 2;
        if (byteOffset + 1 >= ActiveCard.UserData.Length)
            return ModbusPdu.CreateException(0x06, 0x02);

        ActiveCard.UserData[byteOffset] = (byte)(val >> 8);
        ActiveCard.UserData[byteOffset + 1] = (byte)(val & 0xFF);

        return new ModbusPdu { FunctionCode = 0x06, Data = reqData.ToArray() };
    }

    private ModbusPdu HandleWriteMultiple(ReadOnlySpan<byte> reqData)
    {
        if (reqData.Length < 5)
            return ModbusPdu.CreateException(0x10, 0x03);

        ushort startAddr = (ushort)((reqData[0] << 8) | reqData[1]);
        ushort regCount = (ushort)((reqData[2] << 8) | reqData[3]);
        byte byteCount = reqData[4];

        if (startAddr < 0x000E)
            return ModbusPdu.CreateException(0x10, 0x02);

        if (ActiveCard == null)
            return ModbusPdu.CreateException(0x10, 0x01);

        int startByteOffset = (startAddr - 0x000E) * 2;
        if (startByteOffset + byteCount > ActiveCard.UserData.Length)
            return ModbusPdu.CreateException(0x10, 0x02);

        for (int i = 0; i < byteCount; i++)
        {
            ActiveCard.UserData[startByteOffset + i] = reqData[5 + i];
        }

        byte[] resp = new byte[4];
        resp[0] = reqData[0];
        resp[1] = reqData[1];
        resp[2] = reqData[2];
        resp[3] = reqData[3];
        return new ModbusPdu { FunctionCode = 0x10, Data = resp };
    }
}
