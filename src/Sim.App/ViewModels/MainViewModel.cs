using System.Collections.ObjectModel;
using System.IO;
using System.IO.Ports;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Sim.Core.Config;
using Sim.Core.Logging;
using Sim.Devices.Lora;
using Sim.Devices.ModbusRtu;
using Sim.Devices.Rfid;
using Sim.Devices.Scanner;
using Sim.Transport.Serial;
using Sim.Transport.Tcp;

namespace Sim.App.ViewModels;

public class NetworkAdapterItem
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string IpAddress { get; set; } = "";
    public string DisplayText => $"{Name} [{IpAddress}] ({Description})";

    public override string ToString() => DisplayText;
}

public partial class MainViewModel : ObservableObject
{
    // ==================== 顶部全局通信配置 ====================
    public ObservableCollection<NetworkAdapterItem> AdapterList { get; } = new();

    [ObservableProperty]
    private NetworkAdapterItem? _selectedAdapter;

    [ObservableProperty]
    private string _selectedAdapterIp = "192.168.0.50";

    // 串口列表与配置
    public ObservableCollection<string> AvailableComPorts { get; } = new();

    [ObservableProperty] private string _selectedComPort = "COM3";
    [ObservableProperty] private int _selectedBaudRate = 9600;
    [ObservableProperty] private bool _isSerialRunning;

    public SerialBusHost SerialHost { get; } = new();

    // ==================== 以太网 6 台设备 ====================
    // --- 1. RFID 1 ---
    public RfidSimulator Rfid1 { get; } = new("RFID读写器1");
    private ModbusTcpServerHost? _rfid1Host;
    [ObservableProperty] private string _rfid1Ip = "192.168.0.50";
    [ObservableProperty] private int _rfid1Port = 502;
    [ObservableProperty] private bool _isRfid1Running;
    [ObservableProperty] private RfidCard? _rfid1SelectedCard;
    [ObservableProperty] private bool _rfid1NoCard;
    [ObservableProperty] private string _rfid1UidText = "";
    [ObservableProperty] private string _rfid1DataHex = "";
    [ObservableProperty] private string _rfid1DataAscii = "";

    // --- 2. RFID 2 ---
    public RfidSimulator Rfid2 { get; } = new("RFID读写器2");
    private ModbusTcpServerHost? _rfid2Host;
    [ObservableProperty] private string _rfid2Ip = "192.168.0.50";
    [ObservableProperty] private int _rfid2Port = 503;
    [ObservableProperty] private bool _isRfid2Running;
    [ObservableProperty] private RfidCard? _rfid2SelectedCard;
    [ObservableProperty] private bool _rfid2NoCard;
    [ObservableProperty] private string _rfid2UidText = "";
    [ObservableProperty] private string _rfid2DataHex = "";
    [ObservableProperty] private string _rfid2DataAscii = "";

    // --- 3. 扫码枪 1 ---
    public ScannerSimulator? Scanner1 { get; private set; }
    [ObservableProperty] private string _scanner1Ip = "192.168.0.50";
    [ObservableProperty] private int _scanner1Port = 2111;
    [ObservableProperty] private bool _isScanner1Running;
    [ObservableProperty] private string _scanner1Barcode = "CODE-1111-AAA";

    // --- 4. 扫码枪 2 ---
    public ScannerSimulator? Scanner2 { get; private set; }
    [ObservableProperty] private string _scanner2Ip = "192.168.0.50";
    [ObservableProperty] private int _scanner2Port = 2112;
    [ObservableProperty] private bool _isScanner2Running;
    [ObservableProperty] private string _scanner2Barcode = "CODE-2222-BBB";

    // --- 5. 扫码枪 3 ---
    public ScannerSimulator? Scanner3 { get; private set; }
    [ObservableProperty] private string _scanner3Ip = "192.168.0.50";
    [ObservableProperty] private int _scanner3Port = 2113;
    [ObservableProperty] private bool _isScanner3Running;
    [ObservableProperty] private string _scanner3Barcode = "CODE-3333-CCC";

    // --- 6. LoRa 三色灯 ---
    public LoraLightSimulator? LoraDevice { get; private set; }
    [ObservableProperty] private string _loraIp = "192.168.0.50";
    [ObservableProperty] private int _loraPort = 5020;
    [ObservableProperty] private bool _isLoraRunning;
    [ObservableProperty] private string _loraLightStatus = "模式: 关闭 | 红: 灭, 黄: 灭, 绿: 灭";

    // ==================== RS485 5 个从站 (均支持站号自定义) ====================
    // 从站 1: 环境感知仪
    public EnvironmentSimulator EnvDevice { get; } = new();
    [ObservableProperty] private byte _envSlaveId = 1;
    [ObservableProperty] private bool _isEnvOnline = true;
    [ObservableProperty] private double _envTemperature = 25.6;
    [ObservableProperty] private double _envHumidity = 55.0;
    [ObservableProperty] private ushort _envPm25 = 18;
    [ObservableProperty] private ushort _envCo2 = 450;

    // 从站 2: 智能电表
    public MeterSimulator MeterDevice { get; } = new();
    [ObservableProperty] private byte _meterSlaveId = 2;
    [ObservableProperty] private bool _isMeterOnline = true;
    [ObservableProperty] private float _meterVoltage = 220.5f;
    [ObservableProperty] private float _meterCurrent = 1.500f;
    [ObservableProperty] private float _meterPower = 330.75f;
    [ObservableProperty] private float _meterEnergy = 1256.00f;

    // 从站 3: 气压表
    public PressureSimulator PressureDevice { get; } = new();
    [ObservableProperty] private byte _pressureSlaveId = 3;
    [ObservableProperty] private bool _isPressureOnline = true;
    [ObservableProperty] private short _pressureVal = 500;
    [ObservableProperty] private short _pressureUpLimit = 600;
    [ObservableProperty] private short _pressureDownLimit = 200;
    [ObservableProperty] private string _pressureAlarmText = "正常 (未报警)";

    // 从站 4: 汇川变频器
    public InverterSimulator InverterDevice { get; } = new();
    [ObservableProperty] private byte _inverterSlaveId = 4;
    [ObservableProperty] private bool _isInverterOnline = true;
    [ObservableProperty] private string _inverterStatusText = "停机 (3)";
    [ObservableProperty] private double _inverterFreqHz = 0.0;
    [ObservableProperty] private double _inverterCurrentA = 0.0;
    [ObservableProperty] private ushort _inverterFault = 0;

    // 从站 5: 高精度测力称重
    public WeighingSimulator WeighingDevice { get; } = new();
    [ObservableProperty] private byte _weighingSlaveId = 5;
    [ObservableProperty] private bool _isWeighingOnline = true;
    [ObservableProperty] private float _weighingValue = 25.40f;
    [ObservableProperty] private float _weighingPeak = 30.00f;

    // 通信报文日志
    public ObservableCollection<string> Logs { get; } = new();

    public MainViewModel()
    {
        LogBus.OnLog += OnLogReceived;
        LoadNetworkAdapters();
        RefreshComPorts();

        // 绑定初始站号
        EnvDevice.UnitId = EnvSlaveId;
        MeterDevice.UnitId = MeterSlaveId;
        PressureDevice.UnitId = PressureSlaveId;
        InverterDevice.UnitId = InverterSlaveId;
        WeighingDevice.UnitId = WeighingSlaveId;

        // 注册 5 个 RS485 从站到统一串口引擎
        SerialHost.RegisterSlave(EnvDevice);
        SerialHost.RegisterSlave(MeterDevice);
        SerialHost.RegisterSlave(PressureDevice);
        SerialHost.RegisterSlave(InverterDevice);
        SerialHost.RegisterSlave(WeighingDevice);

        // 默认卡片选中 1号卡
        Rfid1SelectedCard = Rfid1.CardList[0];
        Rfid2SelectedCard = Rfid2.CardList[0];

        RefreshRfid1Display();
        RefreshRfid2Display();

        // 尝试自动加载上次保存的默认配置
        try
        {
            string defaultCfg = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config", "default_config.json");
            if (File.Exists(defaultCfg))
            {
                LoadConfigFromFile(defaultCfg);
                Logs.Add("[系统] 已自动载入默认配置文件");
            }
        }
        catch { }
    }

    [RelayCommand]
    private void RefreshComPorts()
    {
        AvailableComPorts.Clear();
        foreach (var p in SerialPort.GetPortNames())
        {
            AvailableComPorts.Add(p);
        }
        if (AvailableComPorts.Count > 0 && !AvailableComPorts.Contains(SelectedComPort))
        {
            SelectedComPort = AvailableComPorts[0];
        }
    }

    [RelayCommand]
    private void ToggleSerial()
    {
        if (IsSerialRunning)
        {
            SerialHost.Stop();
            IsSerialRunning = false;
        }
        else
        {
            try
            {
                SerialHost.PortName = SelectedComPort;
                SerialHost.BaudRate = SelectedBaudRate;
                SerialHost.Start();
                IsSerialRunning = true;
            }
            catch (Exception ex)
            {
                Logs.Add($"[错误] 串口打开失败: {ex.Message}");
            }
        }
    }

    // 动态站号更改联动
    partial void OnEnvSlaveIdChanged(byte value)
    {
        EnvDevice.UnitId = value;
        Logs.Add($"[从站1] 环境感知仪站号已更改为: {value}");
    }

    partial void OnMeterSlaveIdChanged(byte value)
    {
        MeterDevice.UnitId = value;
        Logs.Add($"[从站2] 智能电表站号已更改为: {value}");
    }

    partial void OnPressureSlaveIdChanged(byte value)
    {
        PressureDevice.UnitId = value;
        Logs.Add($"[从站3] 气压表站号已更改为: {value}");
    }

    partial void OnInverterSlaveIdChanged(byte value)
    {
        InverterDevice.UnitId = value;
        Logs.Add($"[从站4] 变频器站号已更改为: {value}");
    }

    partial void OnWeighingSlaveIdChanged(byte value)
    {
        WeighingDevice.UnitId = value;
        Logs.Add($"[从站5] 测力称重仪站号已更改为: {value}");
    }

    // 从站在线/离线勾选联动
    partial void OnIsEnvOnlineChanged(bool value) => EnvDevice.IsEnabled = value;
    partial void OnIsMeterOnlineChanged(bool value) => MeterDevice.IsEnabled = value;
    partial void OnIsPressureOnlineChanged(bool value) => PressureDevice.IsEnabled = value;
    partial void OnIsInverterOnlineChanged(bool value) => InverterDevice.IsEnabled = value;
    partial void OnIsWeighingOnlineChanged(bool value) => WeighingDevice.IsEnabled = value;

    // 参数更新
    partial void OnEnvTemperatureChanged(double value) => EnvDevice.Temperature = (short)(value * 10);
    partial void OnEnvHumidityChanged(double value) => EnvDevice.Humidity = (short)(value * 10);
    partial void OnEnvPm25Changed(ushort value) => EnvDevice.Pm25 = value;
    partial void OnEnvCo2Changed(ushort value) => EnvDevice.Co2 = value;

    partial void OnMeterVoltageChanged(float value) => MeterDevice.VoltageA = value;
    partial void OnMeterCurrentChanged(float value) => MeterDevice.CurrentA = value;
    partial void OnMeterPowerChanged(float value) => MeterDevice.ActivePower = value;

    partial void OnPressureValChanged(short value)
    {
        PressureDevice.PressureValue = value;
        PressureAlarmText = PressureDevice.SwitchOutputStatus == 1 ? "报警激活 (ON)" : "正常 (OFF)";
    }
    partial void OnPressureUpLimitChanged(short value) => PressureDevice.OutUpperLimit = value;
    partial void OnPressureDownLimitChanged(short value) => PressureDevice.OutLowerLimit = value;

    partial void OnWeighingValueChanged(float value) => WeighingDevice.WeightValue = value;

    [RelayCommand]
    private void InverterForward()
    {
        InverterDevice.ProcessRequest(new Protocols.Modbus.ModbusPdu
        {
            FunctionCode = 0x06,
            Data = new byte[] { 0x20, 0x00, 0x00, 0x01 }
        });
        RefreshInverterDisplay();
    }

    [RelayCommand]
    private void InverterStop()
    {
        InverterDevice.ProcessRequest(new Protocols.Modbus.ModbusPdu
        {
            FunctionCode = 0x06,
            Data = new byte[] { 0x20, 0x00, 0x00, 0x06 }
        });
        RefreshInverterDisplay();
    }

    private void RefreshInverterDisplay()
    {
        InverterStatusText = InverterDevice.RunStatus switch { 1 => "正转运行 (1)", 2 => "反转运行 (2)", _ => "停机 (3)" };
        InverterFreqHz = InverterDevice.RunFrequency / 100.0;
        InverterCurrentA = InverterDevice.OutputCurrent / 100.0;
    }

    private void LoadNetworkAdapters()
    {
        AdapterList.Clear();
        AdapterList.Add(new NetworkAdapterItem
        {
            Name = "所有适配器",
            Description = "在所有网络适配器上监听",
            IpAddress = "0.0.0.0"
        });

        try
        {
            foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != OperationalStatus.Up) continue;
                var ipProps = ni.GetIPProperties();
                foreach (var addr in ipProps.UnicastAddresses)
                {
                    if (addr.Address.AddressFamily == AddressFamily.InterNetwork)
                    {
                        string ip = addr.Address.ToString();
                        if (!ip.StartsWith("127.") && !ip.StartsWith("169.254."))
                        {
                            AdapterList.Add(new NetworkAdapterItem
                            {
                                Name = ni.Name,
                                Description = ni.Description,
                                IpAddress = ip
                            });
                        }
                    }
                }
            }
        }
        catch { }

        var preferred = AdapterList.FirstOrDefault(x => x.Name.Contains("以太网 2") || x.IpAddress == "192.168.0.50")
                     ?? AdapterList.FirstOrDefault(x => x.IpAddress.StartsWith("192.168."))
                     ?? AdapterList[0];

        SelectedAdapter = preferred;
    }

    partial void OnSelectedAdapterChanged(NetworkAdapterItem? value)
    {
        if (value != null)
        {
            SelectedAdapterIp = value.IpAddress;
            Logs.Add($"[适配器切换] 当前选定: {value.DisplayText}");

            Rfid1Ip = value.IpAddress;
            Rfid2Ip = value.IpAddress;
            Scanner1Ip = value.IpAddress;
            Scanner2Ip = value.IpAddress;
            Scanner3Ip = value.IpAddress;
            LoraIp = value.IpAddress;
        }
    }

    partial void OnRfid1SelectedCardChanged(RfidCard? value)
    {
        if (value != null)
        {
            Rfid1.ActiveCard = value;
            Rfid1NoCard = false;
            RefreshRfid1Display();
            Logs.Add($"[RFID 1] 换上卡片: {value.CardNumber} (UID: {value.UidHexString})");
        }
    }

    partial void OnRfid1NoCardChanged(bool value)
    {
        if (value)
        {
            Rfid1.ActiveCard = null;
            RefreshRfid1Display();
            Logs.Add("[RFID 1] 状态已设为【无卡片】，PLC读写将报无卡异常 0x83 01");
        }
        else if (Rfid1SelectedCard != null)
        {
            Rfid1.ActiveCard = Rfid1SelectedCard;
            RefreshRfid1Display();
        }
    }

    partial void OnRfid2SelectedCardChanged(RfidCard? value)
    {
        if (value != null)
        {
            Rfid2.ActiveCard = value;
            Rfid2NoCard = false;
            RefreshRfid2Display();
            Logs.Add($"[RFID 2] 换上卡片: {value.CardNumber} (UID: {value.UidHexString})");
        }
    }

    partial void OnRfid2NoCardChanged(bool value)
    {
        if (value)
        {
            Rfid2.ActiveCard = null;
            RefreshRfid2Display();
            Logs.Add("[RFID 2] 状态已设为【无卡片】，PLC读写将报无卡异常 0x83 01");
        }
        else if (Rfid2SelectedCard != null)
        {
            Rfid2.ActiveCard = Rfid2SelectedCard;
            RefreshRfid2Display();
        }
    }

    private void RefreshRfid1Display()
    {
        if (Rfid1.ActiveCard == null)
        {
            Rfid1UidText = "【无卡片状态】";
            Rfid1DataHex = "无";
            Rfid1DataAscii = "无";
        }
        else
        {
            Rfid1UidText = Rfid1.ActiveCard.UidHexString;
            var data = Rfid1.ActiveCard.UserData.AsSpan(0, 32).ToArray();
            Rfid1DataHex = BitConverter.ToString(data).Replace("-", " ");
            Rfid1DataAscii = Encoding.ASCII.GetString(data).Replace("\0", ".");
        }
    }

    private void RefreshRfid2Display()
    {
        if (Rfid2.ActiveCard == null)
        {
            Rfid2UidText = "【无卡片状态】";
            Rfid2DataHex = "无";
            Rfid2DataAscii = "无";
        }
        else
        {
            Rfid2UidText = Rfid2.ActiveCard.UidHexString;
            var data = Rfid2.ActiveCard.UserData.AsSpan(0, 32).ToArray();
            Rfid2DataHex = BitConverter.ToString(data).Replace("-", " ");
            Rfid2DataAscii = Encoding.ASCII.GetString(data).Replace("\0", ".");
        }
    }

    private void OnLogReceived(CommunicationLogEntry entry)
    {
        App.Current.Dispatcher.Invoke(() =>
        {
            if (Logs.Count > 300) Logs.RemoveAt(0);
            Logs.Add(entry.ToString());

            if (entry.DeviceName.Contains("RFID") && entry.Direction == MessageDirection.Rx &&
                entry.Data.Length >= 8 && (entry.Data[7] == 0x06 || entry.Data[7] == 0x10))
            {
                RefreshRfid1Display();
                RefreshRfid2Display();
            }

            if (entry.DeviceName.Contains("变频器"))
            {
                RefreshInverterDisplay();
            }
        });
    }

    // --- RFID 1 命令 ---
    [RelayCommand]
    private void ToggleRfid1()
    {
        if (IsRfid1Running)
        {
            _rfid1Host?.Stop();
            IsRfid1Running = false;
        }
        else
        {
            try
            {
                _rfid1Host = new ModbusTcpServerHost(Rfid1, Rfid1Port, Rfid1Ip.Trim());
                _rfid1Host.Start();
                IsRfid1Running = true;
            }
            catch (Exception ex)
            {
                Logs.Add($"[错误] RFID 1 启动失败: {ex.Message}");
            }
        }
    }

    // --- RFID 2 命令 ---
    [RelayCommand]
    private void ToggleRfid2()
    {
        if (IsRfid2Running)
        {
            _rfid2Host?.Stop();
            IsRfid2Running = false;
        }
        else
        {
            try
            {
                _rfid2Host = new ModbusTcpServerHost(Rfid2, Rfid2Port, Rfid2Ip.Trim());
                _rfid2Host.Start();
                IsRfid2Running = true;
            }
            catch (Exception ex)
            {
                Logs.Add($"[错误] RFID 2 启动失败: {ex.Message}");
            }
        }
    }

    // --- 扫码枪 1 ---
    [RelayCommand]
    private void ToggleScanner1()
    {
        if (IsScanner1Running)
        {
            Scanner1?.Stop();
            IsScanner1Running = false;
        }
        else
        {
            try
            {
                Scanner1 = new ScannerSimulator(Scanner1Port, Scanner1Ip.Trim());
                Scanner1.Start();
                IsScanner1Running = true;
            }
            catch (Exception ex)
            {
                Logs.Add($"[错误] 扫码枪1启动失败: {ex.Message}");
            }
        }
    }

    [RelayCommand]
    private void TriggerScan1() => Scanner1?.TriggerScan(Scanner1Barcode);

    // --- 扫码枪 2 ---
    [RelayCommand]
    private void ToggleScanner2()
    {
        if (IsScanner2Running)
        {
            Scanner2?.Stop();
            IsScanner2Running = false;
        }
        else
        {
            try
            {
                Scanner2 = new ScannerSimulator(Scanner2Port, Scanner2Ip.Trim());
                Scanner2.Start();
                IsScanner2Running = true;
            }
            catch (Exception ex)
            {
                Logs.Add($"[错误] 扫码枪2启动失败: {ex.Message}");
            }
        }
    }

    [RelayCommand]
    private void TriggerScan2() => Scanner2?.TriggerScan(Scanner2Barcode);

    // --- 扫码枪 3 ---
    [RelayCommand]
    private void ToggleScanner3()
    {
        if (IsScanner3Running)
        {
            Scanner3?.Stop();
            IsScanner3Running = false;
        }
        else
        {
            try
            {
                Scanner3 = new ScannerSimulator(Scanner3Port, Scanner3Ip.Trim());
                Scanner3.Start();
                IsScanner3Running = true;
            }
            catch (Exception ex)
            {
                Logs.Add($"[错误] 扫码枪3启动失败: {ex.Message}");
            }
        }
    }

    [RelayCommand]
    private void TriggerScan3() => Scanner3?.TriggerScan(Scanner3Barcode);

    // --- LoRa 灯 ---
    [RelayCommand]
    private void ToggleLora()
    {
        if (IsLoraRunning)
        {
            LoraDevice?.Stop();
            IsLoraRunning = false;
        }
        else
        {
            try
            {
                LoraDevice = new LoraLightSimulator(LoraPort, LoraIp.Trim());
                LoraDevice.StateChanged += OnLoraStateChanged;
                LoraDevice.Start();
                IsLoraRunning = true;
            }
            catch (Exception ex)
            {
                Logs.Add($"[错误] LoRa灯服务启动失败: {ex.Message}");
            }
        }
    }

    private void OnLoraStateChanged()
    {
        if (LoraDevice == null) return;
        App.Current.Dispatcher.Invoke(() =>
        {
            string mode = LoraDevice.LightMode switch { 0 => "关闭", 1 => "常亮", 2 => "闪烁", _ => "未知" };
            LoraLightStatus = $"模式: {mode} | 红: {(LoraDevice.RedOn ? "亮" : "灭")}, 黄: {(LoraDevice.YellowOn ? "亮" : "灭")}, 绿: {(LoraDevice.GreenOn ? "亮" : "灭")} (周期: {LoraDevice.BlinkIntervalMs}ms)";
        });
    }

    [RelayCommand]
    private void ClearLogs() => Logs.Clear();

    // ==================== 配置保存与打开 ====================
    [RelayCommand]
    private void SaveConfig()
    {
        try
        {
            var sfd = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "JSON 配置文件 (*.json)|*.json",
                FileName = "sim_config.json",
                Title = "保存仿真设备配置"
            };

            if (sfd.ShowDialog() == true)
            {
                SaveConfigToFile(sfd.FileName);
                Logs.Add($"[配置] 当前设备参数已成功保存至: {sfd.FileName}");
            }
        }
        catch (Exception ex)
        {
            Logs.Add($"[错误] 保存配置失败: {ex.Message}");
        }
    }

    [RelayCommand]
    private void LoadConfig()
    {
        try
        {
            var ofd = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "JSON 配置文件 (*.json)|*.json",
                Title = "打开仿真设备配置文件"
            };

            if (ofd.ShowDialog() == true)
            {
                LoadConfigFromFile(ofd.FileName);
                Logs.Add($"[配置] 已成功从 {ofd.FileName} 载入配置参数！");
            }
        }
        catch (Exception ex)
        {
            Logs.Add($"[错误] 打开配置失败: {ex.Message}");
        }
    }

    public void SaveConfigToFile(string filePath)
    {
        var cfg = new AppConfigModel
        {
            SelectedAdapterName = SelectedAdapter?.Name ?? "",
            SelectedAdapterIp = SelectedAdapterIp,
            ComPort = SelectedComPort,
            BaudRate = SelectedBaudRate,

            Rfid1Ip = Rfid1Ip,
            Rfid1Port = Rfid1Port,
            Rfid1CardSelection = Rfid1SelectedCard?.CardNumber ?? "1号卡片",
            Rfid1NoCard = Rfid1NoCard,

            Rfid2Ip = Rfid2Ip,
            Rfid2Port = Rfid2Port,
            Rfid2CardSelection = Rfid2SelectedCard?.CardNumber ?? "1号卡片",
            Rfid2NoCard = Rfid2NoCard,

            Scanner1Ip = Scanner1Ip,
            Scanner1Port = Scanner1Port,
            Scanner1Barcode = Scanner1Barcode,

            Scanner2Ip = Scanner2Ip,
            Scanner2Port = Scanner2Port,
            Scanner2Barcode = Scanner2Barcode,

            Scanner3Ip = Scanner3Ip,
            Scanner3Port = Scanner3Port,
            Scanner3Barcode = Scanner3Barcode,

            LoraIp = LoraIp,
            LoraPort = LoraPort,

            EnvSlaveId = EnvSlaveId,
            IsEnvOnline = IsEnvOnline,
            EnvTemperature = EnvTemperature,
            EnvHumidity = EnvHumidity,
            EnvPm25 = EnvPm25,
            EnvCo2 = EnvCo2,

            MeterSlaveId = MeterSlaveId,
            IsMeterOnline = IsMeterOnline,
            MeterVoltage = MeterVoltage,
            MeterCurrent = MeterCurrent,
            MeterPower = MeterPower,
            MeterEnergy = MeterEnergy,

            PressureSlaveId = PressureSlaveId,
            IsPressureOnline = IsPressureOnline,
            PressureVal = PressureVal,
            PressureUpLimit = PressureUpLimit,
            PressureDownLimit = PressureDownLimit,

            InverterSlaveId = InverterSlaveId,
            IsInverterOnline = IsInverterOnline,

            WeighingSlaveId = WeighingSlaveId,
            IsWeighingOnline = IsWeighingOnline,
            WeighingValue = WeighingValue,
            WeighingPeak = WeighingPeak
        };

        var dir = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir);
        }

        var json = JsonSerializer.Serialize(cfg, new JsonSerializerOptions
        {
            WriteIndented = true
        });
        File.WriteAllText(filePath, json, Encoding.UTF8);

        // 同步存一份到系统默认配置文件
        try
        {
            string defaultCfg = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config", "default_config.json");
            string? defDir = Path.GetDirectoryName(defaultCfg);
            if (!string.IsNullOrEmpty(defDir) && !Directory.Exists(defDir)) Directory.CreateDirectory(defDir);
            File.WriteAllText(defaultCfg, json, Encoding.UTF8);
        }
        catch { }
    }

    public void LoadConfigFromFile(string filePath)
    {
        if (!File.Exists(filePath)) return;
        string json = File.ReadAllText(filePath, Encoding.UTF8);
        var cfg = JsonSerializer.Deserialize<AppConfigModel>(json);
        if (cfg == null) return;

        // 匹配适配器
        var foundAdapter = AdapterList.FirstOrDefault(x => x.Name == cfg.SelectedAdapterName || x.IpAddress == cfg.SelectedAdapterIp);
        if (foundAdapter != null)
        {
            SelectedAdapter = foundAdapter;
        }
        SelectedAdapterIp = cfg.SelectedAdapterIp;

        if (AvailableComPorts.Contains(cfg.ComPort))
        {
            SelectedComPort = cfg.ComPort;
        }
        SelectedBaudRate = cfg.BaudRate;

        // RFID 1
        Rfid1Ip = cfg.Rfid1Ip;
        Rfid1Port = cfg.Rfid1Port;
        var rfid1Card = Rfid1.CardList.FirstOrDefault(c => c.CardNumber == cfg.Rfid1CardSelection) ?? Rfid1.CardList.FirstOrDefault();
        Rfid1SelectedCard = rfid1Card;
        Rfid1NoCard = cfg.Rfid1NoCard;

        // RFID 2
        Rfid2Ip = cfg.Rfid2Ip;
        Rfid2Port = cfg.Rfid2Port;
        var rfid2Card = Rfid2.CardList.FirstOrDefault(c => c.CardNumber == cfg.Rfid2CardSelection) ?? Rfid2.CardList.FirstOrDefault();
        Rfid2SelectedCard = rfid2Card;
        Rfid2NoCard = cfg.Rfid2NoCard;

        // 扫码枪
        Scanner1Ip = cfg.Scanner1Ip;
        Scanner1Port = cfg.Scanner1Port;
        Scanner1Barcode = cfg.Scanner1Barcode;

        Scanner2Ip = cfg.Scanner2Ip;
        Scanner2Port = cfg.Scanner2Port;
        Scanner2Barcode = cfg.Scanner2Barcode;

        Scanner3Ip = cfg.Scanner3Ip;
        Scanner3Port = cfg.Scanner3Port;
        Scanner3Barcode = cfg.Scanner3Barcode;

        // LoRa
        LoraIp = cfg.LoraIp;
        LoraPort = cfg.LoraPort;

        // RS485 从站
        EnvSlaveId = cfg.EnvSlaveId;
        IsEnvOnline = cfg.IsEnvOnline;
        EnvTemperature = cfg.EnvTemperature;
        EnvHumidity = cfg.EnvHumidity;
        EnvPm25 = cfg.EnvPm25;
        EnvCo2 = cfg.EnvCo2;

        MeterSlaveId = cfg.MeterSlaveId;
        IsMeterOnline = cfg.IsMeterOnline;
        MeterVoltage = cfg.MeterVoltage;
        MeterCurrent = cfg.MeterCurrent;
        MeterPower = cfg.MeterPower;
        MeterEnergy = cfg.MeterEnergy;

        PressureSlaveId = cfg.PressureSlaveId;
        IsPressureOnline = cfg.IsPressureOnline;
        PressureVal = cfg.PressureVal;
        PressureUpLimit = cfg.PressureUpLimit;
        PressureDownLimit = cfg.PressureDownLimit;

        InverterSlaveId = cfg.InverterSlaveId;
        IsInverterOnline = cfg.IsInverterOnline;

        WeighingSlaveId = cfg.WeighingSlaveId;
        IsWeighingOnline = cfg.IsWeighingOnline;
        WeighingValue = cfg.WeighingValue;
        WeighingPeak = cfg.WeighingPeak;
    }
}
