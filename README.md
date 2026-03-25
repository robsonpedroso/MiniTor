# MiniTor (demo onion routing)

MiniTor e um prototipo simples de onion routing rodando em multiplos processos (um `Proxy` e varios `Node`/relays).

O fluxo e:
1. Um cliente HTTP (por exemplo, um browser via WebView2 ou `curl`) se conecta ao `MiniTor.Proxy` na porta `8080`.
2. O `Proxy` escolhe 3 relays a partir de `MiniTor.Directory/nodes.json`, faz handshake por noh (ECDH) e monta as camadas onion.
3. Cada `MiniTor.Node` decifra uma camada e encaminha para o proximo salto.
4. O noh de saida (exit) busca a URL via HTTP GET, monta uma resposta HTTP minima e devolve ao `Proxy`.
5. O `Proxy` decifra a resposta e escreve o corpo HTTP de volta para o cliente.

## Limitacoes (importante)

- Suporta requisicoes `GET` apenas (HTTP).
- O proxy e simples e nao implementa `CONNECT`, entao `https://` pode falhar dependendo do site.
- A resposta no exit e uma mensagem HTTP minima (status line, `Content-Type` e `Content-Length`, etc.).
- O protocolo e interno entre processos; nao e um Tor completo.

## Estrutura do projeto

- `MiniTor.Proxy`
  - Porta: `8080`
  - Entrada do circuito: parseia a requisicao HTTP do cliente (request line + headers).
  - Escolhe relays em `MiniTor.Directory/nodes.json`.
  - Faz handshake por noh e monta o onion request.
  - Recebe a `PacketType.Response` do exit, decifra e escreve a resposta HTTP no socket do cliente.

- `MiniTor.Node`
  - Porta: informada pela linha de comando (ex: `5000`, `5001`, `5002`)
  - Recebe `Packet` (handshake/data/response), decifra camadas e encaminha.
  - Se for o exit, executa a requisicao HTTP GET e devolve a resposta.

- `MiniTor.Shared`
  - Models: `Packet`, `OnionLayer`
  - `NetworkHelper`: framing com tamanho prefixado (`4 bytes` + payload)
  - Crypto: handshake ECDH e AES (chave derivada para 32 bytes)

## Como executar

### Opao 1: Rodar via UI (mais facil)

1. Abra um terminal na raiz do repo:
   - `C:\dev\csharp\MiniTor`
2. Rode:
   - `dotnet run --project "MiniTor.UI/MiniTor.UI.csproj"`

A UI automaticamente sobe:
- `MiniTor.Proxy` em `8080`
- 3 `MiniTor.Node` em `5000`, `5001`, `5002`

Depois, informe uma URL (ex: `http://example.com`) e clique `Go`.

### Opao 2: Rodar manualmente (mais controle)

Em terminais separados:

1. Proxy:
   - `dotnet run --project "MiniTor.Proxy/MiniTor.Proxy.csproj"`

2. Nodes (3 relays):
   - `dotnet run --project "MiniTor.Node/MiniTor.Node.csproj" -- 5000`
   - `dotnet run --project "MiniTor.Node/MiniTor.Node.csproj" -- 5001`
   - `dotnet run --project "MiniTor.Node/MiniTor.Node.csproj" -- 5002`

> Observacao: os endpoints sao definidos por `MiniTor.Directory/nodes.json`. Por padrao, aponta para `127.0.0.1:5000..5002`.

## Teste rapido (curl)

Com o Proxy em `8080` rodando, teste:

```bash
curl.exe -x http://127.0.0.1:8080 -v http://example.com/
```

Voce deve receber uma resposta HTTP valida (por exemplo `HTTP/1.1 200 OK` e o HTML do Example Domain).

## Ajustando relays (nodes.json)

Edite `MiniTor.Directory/nodes.json` para apontar para novos hosts/portas de relays.

Exemplo (padrao):

```json
[
  { "Host": "127.0.0.1", "Port": 5000 },
  { "Host": "127.0.0.1", "Port": 5001 },
  { "Host": "127.0.0.1", "Port": 5002 }
]
```

O `Proxy` embaralha e escolhe 3 nodos aleatorios para cada request.

## Arquitetura (visao geral)

```mermaid
flowchart LR
  Client[HTTP client] --> Proxy[MiniTor.Proxy:8080]
  Proxy --> Node1[Node relay 1]
  Proxy --> Node2[Node relay 2]
  Proxy --> Exit[Node exit]
  Exit --> Proxy
  Proxy --> Client
```

