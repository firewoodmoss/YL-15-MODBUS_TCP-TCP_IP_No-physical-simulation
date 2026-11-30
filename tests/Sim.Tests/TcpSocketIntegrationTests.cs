using System.Net.Sockets;
using System.Text;
using Sim.Devices.Lora;
using Sim.Devices.Scanner;
using Xunit;

namespace Sim.Tests;

public class TcpSocketIntegrationTests
{
    [Fact]
    public async Task Test_Scanner_TcpServer_Broadcast()
    {
        int testPort = 12112; // 避开默认端口
        var scanner = new ScannerSimulator(testPort);
        scanner.Header = "";
        scanner.Terminator = "\r\n";
        scanner.CurrentBarcode = "TEST-BARCODE-999";
        scanner.Start();

        try
        {
            using var client = new TcpClient();
            await client.ConnectAsync("127.0.0.1", testPort);
            Assert.True(client.Connected);

            // 触发扫码
            scanner.TriggerScan();

            var stream = client.GetStream();
            var buf = new byte[256];
            int read = await stream.ReadAsync(buf, 0, buf.Length);
            string received = Encoding.UTF8.GetString(buf, 0, read);

            Assert.Equal("TEST-BARCODE-999\r\n", received);
        }
        finally
        {
            scanner.Stop();
        }
    }

    [Fact]
    public async Task Test_Lora_Receive_LightCommand()
    {
        int testPort = 15020;
        var lora = new LoraLightSimulator(testPort);
        lora.Start();

        try
        {
            using var client = new TcpClient();
            await client.ConnectAsync("127.0.0.1", testPort);
            var stream = client.GetStream();

            // 发送红绿灯闪烁 1000ms: 0xAA 0x02 0x10 0x00 0x01 0x00 0x01 0xFF
            byte[] cmd = new byte[] { 0xAA, 0x02, 0x10, 0x00, 0x01, 0x00, 0x01, 0xFF };
            await stream.WriteAsync(cmd, 0, cmd.Length);
            await stream.FlushAsync();

            // 等待解析
            await Task.Delay(100);

            Assert.Equal(2, lora.LightMode); // 闪烁
            Assert.Equal(0x1000, lora.BlinkIntervalMs);
            Assert.True(lora.RedOn);
            Assert.False(lora.YellowOn);
            Assert.True(lora.GreenOn);
        }
        finally
        {
            lora.Stop();
        }
    }
}
