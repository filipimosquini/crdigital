# CR Digital

Para compilar, iniciar e testar a solução somente com Docker, siga o [guia na raiz do repositório](../README.md#executar-com-docker). Os comandos abaixo descrevem a execução local com o SDK.

API de consulta em ASP.NET Core 10 e PostgreSQL 16. Execute os comandos abaixo em PowerShell, a partir de `src`. Use o SDK .NET 10 com suporte a soluções .slnx e acesso ao NuGet ou cache preenchido.

## Compilação e testes unitários

```powershell
dotnet build CRDigital.slnx
dotnet test CRDigital.slnx
```

## Perfis do Visual Studio

Use `http` (http://localhost:5206) ou `https` para executar a API localmente. Como o Container Tools inclui a espera pelo Docker em toda compilação do Visual Studio, `CRDigital/Directory.Build.targets` remove as etapas de contêiner da compilação e da limpeza nesses dois perfis. O perfil `Container (Dockerfile)` mantém essas etapas. O PostgreSQL é iniciado separadamente.

## Paginação das consultas

As cinco rotas de negócio aceitam `pagina` e `tamanhoPagina`. Sem parâmetros, a API entrega a primeira página de até 50 itens. Use páginas a partir de 1 e tamanhos de 1 a 100. Valores fora desses intervalos geram HTTP 400. A rota `/health` permanece escalar.

```powershell
Invoke-RestMethod 'http://localhost:5206/api/reunioes?plantaId=5&nivel=N2&pagina=2&tamanhoPagina=20'
```

Leia `pagina`, `tamanho_pagina` e `total` para navegar. Repita os filtros e incremente a página enquanto `pagina × tamanho_pagina < total`. Reuniões, PIAPs e escalonamentos retornam `itens`. O dashboard retorna `snapshots`. No resumo, a mesma página vale para cada coleção e `totais` informa as quantidades por coleção. Continue enquanto alguma coleção tiver itens restantes. Páginas excedentes retornam listas vazias. Planta ou reunião inexistente continua retornando HTTP 404.

## KPIs do dashboard

Em `GET /api/dashboard/{plantaId}`, a coleção `kpis` fica na raiz da resposta. Cada snapshot contém `indices_kpis` em vez de objetos repetidos em `snapshots[].kpis`. Os índices começam em zero e valem somente na página recebida. Para ler os quatro indicadores em JavaScript, use o JSON da página como `painel`.

```js
const snapshot = painel.snapshots[0];
const indicadores = snapshot.indices_kpis.map(indice => painel.kpis[indice]);
```

Ao combinar páginas, resolva os índices antes de unir os snapshots. O campo `total` continua contando snapshots.

## Banco e integração

Use Docker Compose e Node.js 20+ para o script fornecido. **Execute somente em uma base descartável.** O script regenera os CSVs, sobe apenas pgr-postgres, aplica o esquema e esvazia as tabelas antes da importação. Pule a carga se a base de teste já estiver pronta.

```powershell
$env:PGR_DB_PORT = "55432"
$env:SEED = "20261130"
..\resources\scripts\carregar-dados.ps1
Get-Content .\CRDigital.Infrastructure\indices.sql | docker exec -i pgr-postgres psql -1 -v ON_ERROR_STOP=1 -U pgr_dev -d pgr_teste
$env:CRDIGITAL_INTEGRACAO = "1"
dotnet test CRDigital.slnx --filter FullyQualifiedName~PostgresTests
Remove-Item Env:CRDIGITAL_INTEGRACAO
```

O teste de integração usa as variáveis PGR_DB_HOST, PGR_DB_PORT, PGR_DB_NAME, PGR_DB_USER e PGR_DB_PASSWORD, com os valores padrão do Compose. A API também aceita ConnectionStrings__Postgres para substituir a configuração completa.

Se a base já estiver carregada, execute apenas a linha de índices antes dos testes. O script pode ser repetido e não altera registros.

## Execução

```powershell
dotnet run --project CRDigital --launch-profile https
```

A API escuta em https://localhost:7093 e http://localhost:5206 nesse perfil. Os três perfis do Visual Studio abrem o [Swagger UI](http://localhost:5206/swagger) em `/swagger`, com o documento [OpenAPI](http://localhost:5206/openapi/v1.json). O perfil Docker define `Swagger__Enabled=true` para habilitar a documentação sem mudar o ambiente do contêiner. Em outro terminal, experimente as seis rotas.

```powershell
$base = "http://localhost:5206"
Invoke-RestMethod "$base/health"
Invoke-RestMethod "$base/api/reunioes?plantaId=5&nivel=N2"
Invoke-RestMethod "$base/api/dashboard/5"
Invoke-RestMethod "$base/api/piaps"
Invoke-RestMethod "$base/api/escalonamentos"
Invoke-RestMethod "$base/api/reunioes/2/resumo"
```

As listas retornam `total` e `itens`. O painel retorna `planta` e `snapshots`. Níveis válidos vão de N1 a N5. Erros de entrada retornam 400, reunião ou planta ausente retorna 404 e indisponibilidade do banco retorna 503.

Veja [decisões e verificação](../docs/DECISOES.md) e [alternativas avaliadas](../docs/tradeoffs.md).
