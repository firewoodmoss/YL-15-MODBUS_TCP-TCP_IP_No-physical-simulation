namespace Sim.Protocols.Modbus;

public interface IModbusDevice
{
    byte UnitId { get; }
    string DeviceName { get; }
    bool IsEnabled { get; set; }
    ModbusPdu? ProcessRequest(ModbusPdu requestPdu);
}
