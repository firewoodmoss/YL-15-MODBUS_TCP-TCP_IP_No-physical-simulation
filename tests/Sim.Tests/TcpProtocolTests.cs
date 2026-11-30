using Sim.Devices.Lora;
using Sim.Devices.Rfid;
using Sim.Devices.Scanner;
using Sim.Protocols.Modbus;
using Xunit;

namespace Sim.Tests;

public class TcpProtocolTests
{
    [Fact]
    public void Test_Rfid_ManualUidRead_Success()
    {
        // 测试晨控手册 8.1 节真实报文:
        // Tx: 00 B0 00 00 00 06 01 03 00 0A 00 04
        // Rx: 00 B0 00 00 00 0B 01 03 08 EF 1F 39 C0 50 01 04 E0
        byte[] requestBytes = new byte[] { 0x00, 0xB0, 0x00, 0x00, 0x00, 0x06, 0x01, 0x03, 0x00, 0x0A, 0x00, 0x04 };

        bool parsed = ModbusTcpFrame.TryParse(requestBytes, out var reqFrame, out int consumed);
        Assert.True(parsed);
        Assert.NotNull(reqFrame);
        Assert.Equal(12, consumed);
        Assert.Equal(0x00B0, reqFrame.TransactionId);

        var rfid = new RfidSimulator();
        // 设置 1号卡片 UID 为手册示例
        rfid.CardList[0].Uid = new byte[] { 0xEF, 0x1F, 0x39, 0xC0, 0x50, 0x01, 0x04, 0xE0 };
        rfid.ActiveCard = rfid.CardList[0];

        var respPdu = rfid.ProcessRequest(reqFrame.Pdu);
        Assert.NotNull(respPdu);
        Assert.False(respPdu.IsException);
        Assert.Equal(0x03, respPdu.FunctionCode);

        var respFrame = new ModbusTcpFrame
        {
            TransactionId = reqFrame.TransactionId,
            ProtocolId = reqFrame.ProtocolId,
            UnitId = reqFrame.UnitId,
            Pdu = respPdu
        };

        byte[] expectedResponse = new byte[] { 0x00, 0xB0, 0x00, 0x00, 0x00, 0x0B, 0x01, 0x03, 0x08, 0xEF, 0x1F, 0x39, 0xC0, 0x50, 0x01, 0x04, 0xE0 };
        byte[] actualResponse = respFrame.ToBytes();

        Assert.Equal(expectedResponse, actualResponse);
    }

    [Fact]
    public void Test_Rfid_NoCard_ReturnsException()
    {
        // 测试无卡片时读取 UID，手册 8.1 节表 7-3:
        // Rx: 00 B0 00 00 00 03 01 83 01
        byte[] requestBytes = new byte[] { 0x00, 0xB0, 0x00, 0x00, 0x00, 0x06, 0x01, 0x03, 0x00, 0x0A, 0x00, 0x04 };
        ModbusTcpFrame.TryParse(requestBytes, out var reqFrame, out _);

        var rfid = new RfidSimulator();
        rfid.ActiveCard = null; // 切换为无卡片

        var respPdu = rfid.ProcessRequest(reqFrame!.Pdu);
        Assert.NotNull(respPdu);
        Assert.True(respPdu.IsException);
        Assert.Equal(0x83, respPdu.FunctionCode);
        Assert.Equal(0x01, respPdu.Data[0]); // 错误码 1 = 无电子标签

        var respFrame = new ModbusTcpFrame
        {
            TransactionId = reqFrame.TransactionId,
            ProtocolId = reqFrame.ProtocolId,
            UnitId = reqFrame.UnitId,
            Pdu = respPdu
        };

        byte[] expected = new byte[] { 0x00, 0xB0, 0x00, 0x00, 0x00, 0x03, 0x01, 0x83, 0x01 };
        Assert.Equal(expected, respFrame.ToBytes());
    }

    [Fact]
    public void Test_Rfid_CardSwitch_And_UserDataWriteRead()
    {
        var rfid = new RfidSimulator();
        
        // 1. 切换到 2号卡片
        rfid.ActiveCard = rfid.CardList[1];
        Assert.Equal("2号卡片", rfid.ActiveCard.CardNumber);

        // 2. PLC 写入用户数据区 0x000E: 4个寄存器 (8字节: 1E 6F 6D 3C F3 F4 46 F4)
        // 手册 8.3 节写数据帧: 00 B8 00 00 00 0F 01 10 00 0E 00 04 08 1E 6F 6D 3C F3 F4 46 F4
        byte[] writeReqBytes = new byte[] { 
            0x00, 0xB8, 0x00, 0x00, 0x00, 0x0F, 0x01, 0x10, 
            0x00, 0x0E, 0x00, 0x04, 0x08, 0x1E, 0x6F, 0x6D, 0x3C, 0xF3, 0xF4, 0x46, 0xF4 
        };
        ModbusTcpFrame.TryParse(writeReqBytes, out var writeReq, out _);
        var writeResp = rfid.ProcessRequest(writeReq!.Pdu);
        Assert.NotNull(writeResp);
        Assert.Equal(0x10, writeResp.FunctionCode);

        // 3. 验证数据确实写入了 2号卡片
        Assert.Equal(0x1E, rfid.ActiveCard.UserData[0]);
        Assert.Equal(0xF4, rfid.ActiveCard.UserData[7]);

        // 4. 读取 2号卡片用户数据区 0x000E
        byte[] readReqBytes = new byte[] { 0x00, 0xB4, 0x00, 0x00, 0x00, 0x06, 0x01, 0x03, 0x00, 0x0E, 0x00, 0x04 };
        ModbusTcpFrame.TryParse(readReqBytes, out var readReq, out _);
        var readResp = rfid.ProcessRequest(readReq!.Pdu);
        Assert.NotNull(readResp);
        Assert.Equal(0x03, readResp.FunctionCode);
        Assert.Equal(0x08, readResp.Data[0]); // 8字节
        Assert.Equal(0x1E, readResp.Data[1]);
        Assert.Equal(0xF4, readResp.Data[8]);
    }
}
