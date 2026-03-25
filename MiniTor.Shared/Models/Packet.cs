namespace MiniTor.Shared.Models;

public class Packet
{
    public string CircuitId { get; set; }
    public PacketType Type { get; set; }
    public byte[] Payload { get; set; }
}

public enum PacketType
{
    Handshake = 1,
    Data = 2,
    Response = 3
}