using MiniTor.Shared.Models;
using MiniTor.Shared.Crypto;
using MiniTor.Shared.Networking;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

var nodes = JsonSerializer.Deserialize<List<CircuitNode>>(
    File.ReadAllText("../MiniTor.Directory/nodes.json")
);

Console.WriteLine("Proxy iniciado na porta 8080");

var listener = new TcpListener(IPAddress.Any, 8080);
listener.Start();

while (true)
{
    var client = await listener.AcceptTcpClientAsync();
    _ = Handle(client);
}

async Task Handle(TcpClient client)
{
    using var stream = client.GetStream();
    using var reader = new StreamReader(stream, Encoding.UTF8, leaveOpen: true);

    var requestLine = await reader.ReadLineAsync();
    if (string.IsNullOrWhiteSpace(requestLine))
        return;

    // Read HTTP headers until the blank line.
    string? hostHeader = null;
    while (true)
    {
        var line = await reader.ReadLineAsync();
        if (line == null || line.Length == 0)
            break;

        if (line.StartsWith("Host:", StringComparison.OrdinalIgnoreCase))
        {
            hostHeader = line.Substring("Host:".Length).Trim();
        }
    }

    // Parse request line: "GET http://host/path HTTP/1.1" or "GET /path HTTP/1.1"
    var parts = requestLine.Split(' ');
    if (parts.Length < 2)
        return;

    var method = parts[0];
    var target = parts[1];

    if (!string.Equals(method, "GET", StringComparison.OrdinalIgnoreCase))
    {
        var notImpl = Encoding.ASCII.GetBytes("HTTP/1.1 501 Not Implemented\r\nConnection: close\r\n\r\n");
        await stream.WriteAsync(notImpl);
        return;
    }

    string url;
    if (target.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
        target.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
    {
        url = target;
    }
    else
    {
        if (hostHeader == null)
            throw new InvalidOperationException("Missing Host header for proxy request.");

        // Demo scope: assume HTTP when scheme isn't provided.
        url = "http://" + hostHeader + target;
    }

    Console.WriteLine($"REQ: {url}");

    if (nodes == null || nodes.Count == 0)
        throw new InvalidOperationException("nodes.json is empty or failed to deserialize.");

    var circuit = nodes.OrderBy(x => Guid.NewGuid()).Take(3).ToList();
    var circuitId = Guid.NewGuid().ToString("N");

    // Handshake with every node to establish per-hop AES keys.
    var aesKeys = new byte[circuit.Count][];
    for (int i = 0; i < circuit.Count; i++)
    {
        var proxySession = HandshakeHelper.Create();
        var handshakePacket = new Packet
        {
            CircuitId = circuitId,
            Type = PacketType.Handshake,
            Payload = proxySession.PublicKey
        };

        using var nodeClient = new TcpClient();
        await nodeClient.ConnectAsync(circuit[i].Host, circuit[i].Port);
        using var nodeStream = nodeClient.GetStream();

        await NetworkHelper.SendPacketAsync(nodeStream, handshakePacket);
        var nodeHandshake = await NetworkHelper.ReceivePacketAsync(nodeStream);

        if (nodeHandshake.Type != PacketType.Handshake)
            throw new InvalidOperationException("Handshake response has unexpected PacketType.");

        aesKeys[i] = HandshakeHelper.DeriveAesKey(proxySession.Ecdh, nodeHandshake.Payload);
    }

    // Build onion from exit -> entry. Each node gets an OnionLayer that points to the next hop.
    byte[] innerPayload = Encoding.UTF8.GetBytes(url);

    for (int i = circuit.Count - 1; i >= 0; i--)
    {
        var layer = new OnionLayer
        {
            Payload = innerPayload
        };

        if (i == circuit.Count - 1)
        {
            layer.NextHost = "EXIT";
            layer.NextPort = 0;
        }
        else
        {
            layer.NextHost = circuit[i + 1].Host;
            layer.NextPort = circuit[i + 1].Port;
        }

        var json = JsonSerializer.SerializeToUtf8Bytes(layer);
        innerPayload = CryptoHelper.Encrypt(json, aesKeys[i]);
    }

    // Send DATA to the entry node and wait for Response.
    var entry = circuit[0];
    using var entryClient = new TcpClient();
    await entryClient.ConnectAsync(entry.Host, entry.Port);
    using var entryStream = entryClient.GetStream();

    var dataPacket = new Packet
    {
        CircuitId = circuitId,
        Type = PacketType.Data,
        Payload = innerPayload
    };

    await NetworkHelper.SendPacketAsync(entryStream, dataPacket);
    var responsePacket = await NetworkHelper.ReceivePacketAsync(entryStream);

    if (responsePacket.Type != PacketType.Response)
        throw new InvalidOperationException("Expected a Response packet.");

    // Response.Payload is encrypted with the exit node's AES key (per-hop key at index circuit.Count-1).
    var exitKey = aesKeys[circuit.Count - 1];
    var httpResponseBytes = CryptoHelper.Decrypt(responsePacket.Payload, exitKey);

    await stream.WriteAsync(httpResponseBytes);
}