using Sim.Core.Logging;
using Sim.Transport.Tcp;

namespace Sim.Devices.Lora;

public class LoraLightSimulator
{
    private readonly SimpleTcpServer _tcpServer;

    public string DeviceName => "LoRa三色灯(USR-TCP232)";
    public string BindIp => _tcpServer.BindIp;
    public int Port => _tcpServer.Port;
    public bool IsRunning => _tcpServer.IsRunning;

    public byte LightMode { get; private set; } // 0=关闭, 1=常亮, 2=闪烁
    public ushort BlinkIntervalMs { get; private set; }
    public bool RedOn { get; private set; }
    public bool YellowOn { get; private set; }
    public bool GreenOn { get; private set; }

    public event Action? StateChanged;

    public LoraLightSimulator(int port = 5020, string bindIp = "0.0.0.0")
    {
        _tcpServer = new SimpleTcpServer(DeviceName, port, bindIp);
        _tcpServer.DataReceived += OnDataReceived;
    }

    public void Start() => _tcpServer.Start();
    public void Stop() => _tcpServer.Stop();

    private void OnDataReceived(System.Net.Sockets.TcpClient client, byte[] data)
    {
        if (data.Length < 8)
        {
            LogBus.Info(DeviceName, MessageDirection.Rx, data, $"接收到残缺帧，长度: {data.Length}", true);
            return;
        }

        for (int i = 0; i <= data.Length - 8; i++)
        {
            if (data[i] == 0xAA && data[i + 7] == 0xFF)
            {
                byte mode = data[i + 1];
                ushort period = (ushort)((data[i + 2] << 8) | data[i + 3]);
                bool red = data[i + 4] != 0;
                bool yellow = data[i + 5] != 0;
                bool green = data[i + 6] != 0;

                LightMode = mode;
                BlinkIntervalMs = period;
                RedOn = red;
                YellowOn = yellow;
                GreenOn = green;

                string modeStr = mode switch { 0 => "关闭", 1 => "常亮", 2 => "闪烁", _ => "未知" };
                string desc = $"灯控命令 -> 模式:{modeStr}, 周期:{period}ms, 红:{red}, 黄:{yellow}, 绿:{green}";
                LogBus.Info(DeviceName, MessageDirection.Rx, data.AsSpan(i, 8).ToArray(), desc);

                StateChanged?.Invoke();
                return;
            }
        }

        LogBus.Info(DeviceName, MessageDirection.Rx, data, "未识别到有效的 0xAA ... 0xFF 帧", true);
    }
}
