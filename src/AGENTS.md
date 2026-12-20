# CR Digital — Desenvolvimento da solução

Aplique também as [orientações de rastreabilidade](../docs/rastreabilidade.md), inclusive a leitura obrigatória, os contratos GET e o registro das decisões técnicas. Os caminhos abaixo partem de `src/`.

## Arquitetura e estilo

Inicialmente, `CRDigital.slnx` continha apenas a API. A [solução atual](CRDigital.slnx) inclui a API, Application, Core, Infrastructure e `CRDigital.Tests` para os testes. Consulte a [especificação de arquitetura](../docs/arquitetura.md).

- **CRDigital** — exponha controllers em `Controllers/` e OpenAPI. Organize configurações e extensões em `Infrastructure/`. Registre as dependências em `Program.cs`.
- **CRDigital.Application** — use MediatR em `Features/{Contexto}/Queries/`. Crie `{Nome}Query.cs` (record), `{Nome}Handler.cs` (classe) e, quando necessário, `{Nome}Validator.cs` (FluentValidation). Mantenha serviços auxiliares em `Service/`, fora de `Features/`.
- **CRDigital.Core** — reúna entidades, DTOs e serviços de domínio sem depender de outros projetos. Respeite os contextos e relacionamentos de `../resources/sql/schema.sql`.
- **CRDigital.Infrastructure** — centralize o SQL com Dapper. Registre a conexão por método de extensão. Evite consultas por registro, junções desnecessárias e varreduras repetidas.

Use quatro espaços, chaves em linhas separadas, PascalCase para tipos e métodos e camelCase para parâmetros e variáveis locais.

## Ambiente e testes

Execute em `src/` com PowerShell.

- `..\resources\scripts\carregar-dados.ps1` inicia PostgreSQL via Docker Compose (porta 55432), aplica o esquema e **esvazia as tabelas** antes de importar os CSVs. Use apenas em base descartável.
- `dotnet build CRDigital.slnx` restaura dependências e compila.
- `dotnet run --project CRDigital --launch-profile https` inicia a API em `https://localhost:7093`.

Adicione à solução testes unitários obrigatórios das regras centrais e dos erros. Execute `dotnet test CRDigital.slnx`. Recomenda-se testar a integração com PostgreSQL.
