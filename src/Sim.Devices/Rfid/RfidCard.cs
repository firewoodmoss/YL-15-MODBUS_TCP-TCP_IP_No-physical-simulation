namespace Sim.Devices.Rfid;

public class RfidCard
{
    public string CardNumber { get; set; } = "1号卡片";
    public byte[] Uid { get; set; } = new byte[8]; // 8字节 UID
    public byte[] UserData { get; set; } = new byte[1024]; // 1KB 用户数据区

    public string UidHexString
    {
        get => BitConverter.ToString(Uid).Replace("-", " ");
        set
        {
            var parts = value.Split(new[] { ' ', '-' }, StringSplitOptions.RemoveEmptyEntries);
            var list = new byte[8];
            for (int i = 0; i < Math.Min(8, parts.Length); i++)
            {
                if (byte.TryParse(parts[i], System.Globalization.NumberStyles.HexNumber, null, out byte b))
                {
                    list[i] = b;
                }
            }
            Uid = list;
        }
    }

    public static RfidCard Create(string name, byte idByte)
    {
        return new RfidCard
        {
            CardNumber = name,
            // ISO15693 格式示例: E0 04 01 00 00 00 00 [id]
            Uid = new byte[] { 0xE0, 0x04, 0x01, 0x00, 0x00, 0x00, 0x00, idByte }
        };
    }
}
