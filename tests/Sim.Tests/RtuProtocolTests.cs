using Sim.Devices.ModbusRtu;
using Sim.Protocols.Modbus;
using Xunit;

namespace Sim.Tests;

public class RtuProtocolTests
{
    [Fact]
    public void Test_Environment_Read_Pm25()
    {
        // 环境感知仪 (站号1)
        var env = new EnvironmentSimulator();
        env.Pm25 = 18; // 0012H

        // 读 0000H 1个字: 01 03 00 00 00 01
        var pdu = new ModbusPdu { FunctionCode = 0x03, Data = new byte[] { 0x00, 0x00, 0x00, 0x01 } };
        var resp = env.ProcessRequest(pdu);

        Assert.NotNull(resp);
        Assert.Equal(0x03, resp.FunctionCode);
        Assert.Equal(2, resp.Data[0]); // 2字节
        Assert.Equal(0x00, resp.Data[1]);
        Assert.Equal(0x12, resp.Data[2]); // 18
    }

    [Fact]
    public void Test_Inverter_Control_Forward_And_Stop()
    {
        // 汇川 MD200 (站号4)
        var inv = new InverterSimulator();

        // 写入控制字 2000H = 0001 (正转)
        var forwardPdu = new ModbusPdu { FunctionCode = 0x06, Data = new byte[] { 0x20, 0x00, 0x00, 0x01 } };
        inv.ProcessRequest(forwardPdu);

        Assert.Equal(1, inv.RunStatus); // 正转
        Assert.Equal(5000, inv.RunFrequency); // 50.00 Hz

        // 写入控制字 2000H = 0006 (减速停机)
        var stopPdu = new ModbusPdu { FunctionCode = 0x06, Data = new byte[] { 0x20, 0x00, 0x00, 0x06 } };
        inv.ProcessRequest(stopPdu);

        Assert.Equal(3, inv.RunStatus); // 停机
        Assert.Equal(0, inv.RunFrequency);
    }

    [Fact]
    public void Test_Pressure_AlarmStatus_Output()
    {
        // 气压表 (站号3)
        var p = new PressureSimulator();
        p.OutUpperLimit = 600;
        p.PressureValue = 500;
        Assert.Equal(0, p.SwitchOutputStatus); // 正常

        p.PressureValue = 750; // 超上限
        Assert.Equal(1, p.SwitchOutputStatus); // 报警
    }

    [Fact]
    public void Test_Weighing_Tare_Command()
    {
        // 称重测力仪 (站号5)
        var w = new WeighingSimulator();
        w.WeightValue = 50.0f;

        // 写入 0x022A (通讯命令去皮)
        var pdu = new ModbusPdu { FunctionCode = 0x10, Data = new byte[] { 0x02, 0x2A, 0x00, 0x01, 0x02, 0x07, 0xE8 } };
        w.ProcessRequest(pdu);

        Assert.Equal(0.0f, w.WeightValue); // 已清零去皮
    }
}
