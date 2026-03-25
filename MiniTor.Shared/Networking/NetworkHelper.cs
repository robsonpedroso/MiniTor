using System.Net.Sockets;

namespace MiniTor.Shared.Networking;

public static class NetworkHelper
{
    public static async Task SendAsync(string host, int port, byte[] data)
    {
        try
        {
            using var client = new TcpClient(host, port);
            using var stream = client.GetStream();

            var length = BitConverter.GetBytes(data.Length);
            await stream.WriteAsync(length);
            await stream.WriteAsync(data);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message} - {ex.InnerException}");
            throw;
        }
        
    }

    public static async Task SendPacketAsync(NetworkStream stream, MiniTor.Shared.Models.Packet packet)
    {
        var payload = System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(packet);
        var length = BitConverter.GetBytes(payload.Length);
        await stream.WriteAsync(length);
        await stream.WriteAsync(payload);
    }

    public static async Task SendPacketAsync(string host, int port, MiniTor.Shared.Models.Packet packet)
    {
        var payload = System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(packet);
        await SendAsync(host, port, payload);
    }

    public static async Task<MiniTor.Shared.Models.Packet> ReceivePacketAsync(NetworkStream stream)
    {
        var raw = await ReceiveAsync(stream);
        var packet = System.Text.Json.JsonSerializer.Deserialize<MiniTor.Shared.Models.Packet>(raw);
        if (packet == null)
            throw new InvalidOperationException("Failed to deserialize Packet.");
        return packet;
    }

    public static async Task<byte[]> ReceiveAsync(NetworkStream stream)
    {
        var lengthBytes = new byte[4];
        var read = 0;
        while (read < lengthBytes.Length)
        {
            read += await stream.ReadAsync(lengthBytes, read, lengthBytes.Length - read);
        }

        int length = BitConverter.ToInt32(lengthBytes);
        var buffer = new byte[length];

        read = 0;
        while (read < length)
        {
            read += await stream.ReadAsync(buffer, read, length - read);
        }

        return buffer;
    }
}