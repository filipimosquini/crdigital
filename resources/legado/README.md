# Aplicação Legada — CR Digital

Servidor HTTP em C# (`.NET 8`) com acesso direto ao PostgreSQL via ADO.NET (`Npgsql`). Escuta por padrão na porta `3300`.

## Pré-requisitos

- `.NET 8 SDK`
- Banco PostgreSQL inicializado e carregado via `resources/scripts/carregar-dados.sh` (Linux/macOS) ou `resources/scripts/carregar-dados.ps1` (Windows PowerShell).

## Variáveis de ambiente

- `PORT` (padrão: `3300`)
- `PGR_DB_HOST` (padrão: `localhost`)
- `PGR_DB_PORT` (padrão: `55432`)
- `PGR_DB_NAME` (padrão: `pgr_teste`)
- `PGR_DB_USER` (padrão: `pgr_dev`)
- `PGR_DB_PASSWORD` (padrão: `pgr_dev_password`)

## Como compilar e executar

Execute os comandos na raiz do repositório.

### Linux / macOS / WSL

```bash
dotnet build resources/legado/Legado.csproj
PORT=3300 dotnet run --project resources/legado/Legado.csproj
```

Também é possível executar diretamente o binário compilado:

```bash
PORT=3300 dotnet resources/legado/bin/Debug/net8.0/Legado.dll
```

### Windows PowerShell

```powershell
dotnet build .\resources\legado\Legado.csproj
$env:PORT = "3300"
dotnet run --project .\resources\legado\Legado.csproj
```

## Endpoints expostos

- `GET /health`
- `GET /api/reunioes` (filtros opcionais `?plantaId=<id>` e `?nivel=<N1..N5>`)
- `GET /api/dashboard/{plantaId}`
- `GET /api/piaps`
- `GET /api/escalonamentos`
- `GET /api/reunioes/{id}/resumo`
