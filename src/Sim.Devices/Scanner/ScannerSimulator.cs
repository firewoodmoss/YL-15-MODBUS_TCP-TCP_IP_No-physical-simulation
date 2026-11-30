using System.Text;
using Sim.Core.Logging;
using Sim.Transport.Tcp;

namespace Sim.Devices.Scanner;

public class ScannerSimulator
{
    private readonly SimpleTcpServer _tcpServer;

    public string DeviceName => "扫码枪(Matrix 120)";
    public string BindIp => _tcpServer.BindIp;
    public int Port => _tcpServer.Port;
    public bool IsRunning => _tcpServer.IsRunning;

    // 条码配置
    public string Header { get; set; } = "";
    public string Terminator { get; set; } = "\r\n";
    public string CurrentBarcode { get; set; } = "1234567890";
    public Encoding TextEncoding { get; set; } = Encoding.UTF8;

    // NoRead 配置
    public bool SendNoReadOnEmpty { get; set; } = false;
    public string NoReadText { get; set; } = "NoRead";

    // 自动连续扫码
    private System.Timers.Timer? _autoTimer;
    private bool _isAutoScanning;
    public bool IsAutoScanning => _isAutoScanning;
    public int AutoIntervalMs { get; set; } = 1000;

    public ScannerSimulator(int port = 2112, string bindIp = "0.0.0.0")
    {
        _tcpServer = new SimpleTcpServer(DeviceName, port, bindIp);
        _tcpServer.DataReceived += OnDataReceived;
    }

    public void Start() => _tcpServer.Start();
    public void Stop()
    {
        StopAutoScan();
        _tcpServer.Stop();
    }

    private void OnDataReceived(System.Net.Sockets.TcpClient client, byte[] data)
    {
        string text = TextEncoding.GetString(data).Trim();
        LogBus.Info(DeviceName, MessageDirection.Rx, data, $"收到PLC指令: {text}");

        if (text.Equals("T", StringComparison.OrdinalIgnoreCase) || 
            text.Equals("TRIGGER", StringComparison.OrdinalIgnoreCase))
        {
            TriggerScan();
        }
    }

    public void TriggerScan(string? barcode = null)
    {
        string code = barcode ?? CurrentBarcode;

        if (string.IsNullOrEmpty(code))
        {
            if (SendNoReadOnEmpty)
            {
                code = NoReadText;
            }
            else
            {
                LogBus.Info(DeviceName, MessageDirection.Tx, Array.Empty<byte>(), "条码为空且未开启NoRead，略过发送");
                return;
            }
        }

        string fullMessage = $"{Header}{code}{Terminator}";
        byte[] bytes = TextEncoding.GetBytes(fullMessage);

        _tcpServer.Broadcast(bytes);
        LogBus.Info(DeviceName, MessageDirection.Tx, bytes, $"扫码枪发送条码: [{code}]");
    }

    public void StartAutoScan(int intervalMs)
    {
        StopAutoScan();
        AutoIntervalMs = intervalMs;
        _isAutoScanning = true;
        _autoTimer = new System.Timers.Timer(AutoIntervalMs);
        _autoTimer.Elapsed += (s, e) => TriggerScan();
        _autoTimer.Start();
        LogBus.Info(DeviceName, MessageDirection.Tx, Array.Empty<byte>(), $"启动自动连续扫码，间隔: {AutoIntervalMs} ms");
    }

    public void StopAutoScan()
    {
        if (_isAutoScanning)
        {
            _autoTimer?.Stop();
            _autoTimer?.Dispose();
            _autoTimer = null;
            _isAutoScanning = false;
            LogBus.Info(DeviceName, MessageDirection.Tx, Array.Empty<byte>(), "停止自动连续扫码");
        }
    }
}
