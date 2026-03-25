namespace MiniTor.Shared.Models;

public class CircuitNode
{
    public string Host { get; set; }
    public int Port { get; set; }
    public byte[] SessionKey { get; set; }
}