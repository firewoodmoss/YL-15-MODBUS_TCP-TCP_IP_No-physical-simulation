namespace Sim.Core.Config;

public class AppConfigModel
{
    // 全局网络适配器与串口
    public string SelectedAdapterName { get; set; } = "";
    public string SelectedAdapterIp { get; set; } = "192.168.0.50";
    public string ComPort { get; set; } = "COM3";
    public int BaudRate { get; set; } = 9600;

    // 以太网设备配置
    public string Rfid1Ip { get; set; } = "192.168.0.50";
    public int Rfid1Port { get; set; } = 502;
    public string Rfid1CardSelection { get; set; } = "1号卡片";
    public bool Rfid1NoCard { get; set; } = false;

    public string Rfid2Ip { get; set; } = "192.168.0.50";
    public int Rfid2Port { get; set; } = 503;
    public string Rfid2CardSelection { get; set; } = "1号卡片";
    public bool Rfid2NoCard { get; set; } = false;

    public string Scanner1Ip { get; set; } = "192.168.0.50";
    public int Scanner1Port { get; set; } = 2111;
    public string Scanner1Barcode { get; set; } = "CODE-1111-AAA";

    public string Scanner2Ip { get; set; } = "192.168.0.50";
    public int Scanner2Port { get; set; } = 2112;
    public string Scanner2Barcode { get; set; } = "CODE-2222-BBB";

    public string Scanner3Ip { get; set; } = "192.168.0.50";
    public int Scanner3Port { get; set; } = 2113;
    public string Scanner3Barcode { get; set; } = "CODE-3333-CCC";

    public string LoraIp { get; set; } = "192.168.0.50";
    public int LoraPort { get; set; } = 5020;

    // RS485 从站配置
    public byte EnvSlaveId { get; set; } = 1;
    public bool IsEnvOnline { get; set; } = true;
    public double EnvTemperature { get; set; } = 25.6;
    public double EnvHumidity { get; set; } = 55.0;
    public ushort EnvPm25 { get; set; } = 18;
    public ushort EnvCo2 { get; set; } = 450;

    public byte MeterSlaveId { get; set; } = 2;
    public bool IsMeterOnline { get; set; } = true;
    public float MeterVoltage { get; set; } = 220.5f;
    public float MeterCurrent { get; set; } = 1.500f;
    public float MeterPower { get; set; } = 330.75f;
    public float MeterEnergy { get; set; } = 1256.00f;

    public byte PressureSlaveId { get; set; } = 3;
    public bool IsPressureOnline { get; set; } = true;
    public short PressureVal { get; set; } = 500;
    public short PressureUpLimit { get; set; } = 600;
    public short PressureDownLimit { get; set; } = 200;

    public byte InverterSlaveId { get; set; } = 4;
    public bool IsInverterOnline { get; set; } = true;

    public byte WeighingSlaveId { get; set; } = 5;
    public bool IsWeighingOnline { get; set; } = true;
    public float WeighingValue { get; set; } = 25.40f;
    public float WeighingPeak { get; set; } = 30.00f;
}
