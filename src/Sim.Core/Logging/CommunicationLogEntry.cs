namespace Sim.Core.Logging;

public enum MessageDirection
{
    Rx, // 收到
    Tx  // 发送
}

public class CommunicationLogEntry
{
    public DateTime Timestamp { get; set; } = DateTime.Now;
    public string DeviceName { get; set; } = "";
    public MessageDirection Direction { get; set; }
    public byte[] Data { get; set; } = Array.Empty<byte>();
    public string HexString => BitConverter.ToString(Data).Replace("-", " ");
    public string Description { get; set; } = "";
    public bool IsError { get; set; }

    public override string ToString()
    {
        string dir = Direction == MessageDirection.Rx ? "RX <-" : "TX ->";
        return $"[{Timestamp:HH:mm:ss.fff}] [{DeviceName}] {dir} {HexString} ({Description})";
    }
}

public static class LogBus
{
    public static event Action<CommunicationLogEntry>? OnLog;

    public static void Emit(CommunicationLogEntry entry)
    {
        OnLog?.Invoke(entry);
    }

    public static void Info(string deviceName, MessageDirection dir, byte[] data, string desc, bool isError = false)
    {
        Emit(new CommunicationLogEntry
        {
            DeviceName = deviceName,
            Direction = dir,
            Data = data,
            Description = desc,
            IsError = isError
        });
    }
}
