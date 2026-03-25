namespace MiniTor.Shared.Models;

public class OnionLayer
{
    public string NextHost { get; set; }
    public int NextPort { get; set; }
    public byte[] Payload { get; set; }
}