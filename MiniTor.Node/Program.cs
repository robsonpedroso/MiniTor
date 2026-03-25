using MiniTor.Shared.Crypto;
using MiniTor.Shared.Models;
using MiniTor.Shared.Networking;
using System.Net.Http;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

var port = int.Parse(args[0]);

var sessions = new Dictionary<string, byte[]>();

var listener = new TcpListener(IPAddress.Any, port);
listener.Start();

Console.WriteLine($"Node V3 rodando na porta {port}");

while (true)
{
    var client = await listener.AcceptTcpClientAsync();
    _ = Handle(client);
}

async Task Handle(TcpClient client)
{
    using var stream = client.GetStream();

    var packet = await NetworkHelper.ReceivePacketAsync(stream);
    Console.WriteLine($"Packet: Type={packet.Type}, Circuit={packet.CircuitId}");

    if (packet.Type == PacketType.Handshake)
    {
        // Payload: Proxy public key bytes
        var proxyPublicKeyInfo = packet.Payload;

        var local = HandshakeHelper.Create();
        var aesKey = HandshakeHelper.DeriveAesKey(local.Ecdh, proxyPublicKeyInfo);

        sessions[packet.CircuitId] = aesKey;

        var response = new Packet
        {
            CircuitId = packet.CircuitId,
            Type = PacketType.Handshake,
            Payload = local.PublicKey
        };

        await NetworkHelper.SendPacketAsync(stream, response);
        return;
    }

    if (!sessions.TryGetValue(packet.CircuitId, out var key))
        throw new InvalidOperationException($"No session key for CircuitId={packet.CircuitId}");

    if (packet.Type != PacketType.Data)
        throw new InvalidOperationException($"Unexpected PacketType={packet.Type} (CircuitId={packet.CircuitId})");

    var decrypted = CryptoHelper.Decrypt(packet.Payload, key);

    var layer = JsonSerializer.Deserialize<OnionLayer>(decrypted) ??
                throw new InvalidOperationException("Failed to deserialize OnionLayer.");

    if (layer.NextHost == "EXIT")
    {
        var url = Encoding.UTF8.GetString(layer.Payload);

        using var http = new HttpClient();
        using var resp = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead);
        var bodyBytes = await resp.Content.ReadAsByteArrayAsync();

        var reasonPhrase = string.IsNullOrWhiteSpace(resp.ReasonPhrase) ? "" : resp.ReasonPhrase;
        var contentType = resp.Content.Headers.ContentType?.ToString() ?? "application/octet-stream";

        // Minimal HTTP response bytes (status line + headers + body).
        var header = new StringBuilder();
        header.Append($"HTTP/1.1 {(int)resp.StatusCode} {reasonPhrase}\r\n");
        header.Append($"Content-Type: {contentType}\r\n");
        header.Append($"Content-Length: {bodyBytes.Length}\r\n");
        header.Append("Connection: close\r\n");
        header.Append("\r\n");

        var headerBytes = Encoding.ASCII.GetBytes(header.ToString());
        var httpResponseBytes = new byte[headerBytes.Length + bodyBytes.Length];
        Buffer.BlockCopy(headerBytes, 0, httpResponseBytes, 0, headerBytes.Length);
        Buffer.BlockCopy(bodyBytes, 0, httpResponseBytes, headerBytes.Length, bodyBytes.Length);

        var encryptedResponse = CryptoHelper.Encrypt(httpResponseBytes, key);

        var response = new Packet
        {
            CircuitId = packet.CircuitId,
            Type = PacketType.Response,
            Payload = encryptedResponse
        };

        await NetworkHelper.SendPacketAsync(stream, response);
        return;
    }

    // forward (request/response chain)
    var forwardPacket = new Packet
    {
        CircuitId = packet.CircuitId,
        Type = PacketType.Data,
        Payload = layer.Payload // inner ciphertext for the next hop
    };

    using var nextClient = new TcpClient();
    await nextClient.ConnectAsync(layer.NextHost, layer.NextPort);
    using var nextStream = nextClient.GetStream();

    await NetworkHelper.SendPacketAsync(nextStream, forwardPacket);
    var nextResponse = await NetworkHelper.ReceivePacketAsync(nextStream);

    await NetworkHelper.SendPacketAsync(stream, nextResponse);
}