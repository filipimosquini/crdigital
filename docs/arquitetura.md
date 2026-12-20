# CRDigital — Arquitetura da solução

## 1. Objetivo e escopo

Este documento estabelece as diretrizes iniciais de arquitetura para a implementação backend do CRDigital, em .NET 10 LTS (C#), utilizando PostgreSQL 16, conforme o ambiente do teste técnico.

O escopo é restrito às consultas (Queries), respeitando os requisitos e as regras de negócio dos documentos oficiais do desafio.

### Premissa de paginação obrigatória

Todas as consultas que retornam coleções devem ser paginadas, inclusive as novas consultas e as coleções principais de recursos por ID. Consultas escalares como `GET /health` e a identificação de um único recurso dispensam paginação. Os dados vinculados a cada item acompanham o item selecionado.

- A API recebe `pagina` (inicial 1) e `tamanhoPagina` (padrão 50, entre 1 e 100). Parâmetros inválidos geram HTTP 400 antes do acesso ao banco.
- A Application encaminha a paginação junto dos filtros. A Infrastructure filtra e ordena de forma determinística, com desempate por chave única, e aplica `LIMIT` e `OFFSET` parametrizados no PostgreSQL antes de carregar relações. É vedado materializar o conjunto completo para paginar em memória.
- A resposta informa página, tamanho solicitado e total filtrado de cada coleção principal, inclusive em páginas vazias. Contagem e dados devem usar a mesma visão transacional. Agregados de negócio consideram o conjunto completo a que se referem.
- Testar limites, páginas sucessivas, filtros, conjuntos vazios e estabilidade dos totais. Medir volume e tempo com a mesma base e explicitar quantos registros cada resposta entrega.

## 2. Stack tecnológica

| Tecnologia | Versão ou orientação | Finalidade |
| --- | --- | --- |
| .NET SDK / ASP.NET Core | .NET 10 LTS (`net10.0`) | Implementação da API backend convencional |
| C# | Compatível com .NET 10 | Linguagem de implementação |
| PostgreSQL | 16 (`postgres:16-alpine`) | Banco de dados relacional |
| OpenAPI | Versão a definir | Documentação dos contratos da API |
| MediatR | Versão compatível com .NET 10, a definir | Processamento das Queries (CQRS) |
| FluentValidation | Versão compatível com .NET 10, a definir | Validação das consultas quando necessária |
| Dapper | Versão compatível com .NET 10, a definir | Execução e mapeamento das consultas SQL |
| Docker e Docker Compose | Conforme ambiente fornecido | Inicialização do banco, schema e carga de dados |
| Node.js | 20 ou superior | Apenas para o gerador de dados sintéticos fornecido |

O .NET 8 é utilizado exclusivamente pela aplicação legada de referência, não pela nova implementação. A escolha das versões das bibliotecas e das demais ferramentas ainda não especificadas deverá respeitar as diretrizes de decisão técnica deste documento.

## 3. Projeto `CRDigital`

Responsável pela exposição da API.

- Os controllers de consulta, como `ConsultasController`, devem herdar de `MainController`. Cada ação define a rota, recebe os parâmetros e chama `Executar<T>` com a query e o token de cancelamento.
- `MainController` envia a query pelo MediatR e converte `Resultado<T>` em HTTP 200 com os dados, 400 com `erros` ou 404 com `erro`. Reutilizar `Erros` para formatar falhas e tratar exceções de infraestrutura, incluindo HTTP 503.
- Utilizar uma API convencional, com configuração para OpenAPI.
- Criar uma pasta `Infrastructure` para organizar as configurações, métodos de extensão e demais configurações necessárias à API.
- Configurar a injeção de dependências no container de DI, incluindo MediatR, FluentValidation e os demais componentes necessários à implementação.

## 4. Projeto `CRDigital.Application`

Responsável pelas regras de orquestração da aplicação.

- Manter o tipo de retorno compartilhado `Resultado<T>` em `Common/Resultado.cs`, no namespace `CRDigital.Application.Common`.
- Utilizar CQRS, implementando somente o lado de leitura (`Queries`), sem implementar Commands.
- Organizar as funcionalidades na estrutura `Features/{NomeDoContexto}/Queries`, em que o nome do contexto representa uma ação ou um agregado.
- Quando houver várias consultas no mesmo contexto, criar uma subpasta por operação dentro de `Queries`. Em `Reunioes/Queries`, reunir a query, o handler e o eventual validator em `ListarReunioes/` ou `ResumirReuniao/`.
- O handler de cada consulta deve executar as validações aplicáveis e devolver `Resultado<T>` com os dados ou as mensagens de validação ou de recurso ausente. Manter essas mensagens na Application, sem dependência de HTTP.
- Criar arquivos com os sufixos `Query` e `Handler` para cada consulta:
  - `{Nome}Query.cs`: deve ser um `record`.
  - `{Nome}Handler.cs`: deve ser uma `class`.
  - `{Nome}Validator.cs`: opcional, quando houver necessidade de validação.
- Utilizar MediatR para o processamento das consultas e FluentValidation para as validações necessárias.
- Criar uma pasta `Service`, fora de `Features`, para serviços auxiliares de orquestração que possam envolver mais de uma dependência de um agregado ou contexto.

## 5. Projeto `CRDigital.Core`

Responsável pelas definições de domínio e pelos DTOs compartilhados.

- Guardar as interfaces em `Interfaces/` e as entidades em `Entities/`, com namespaces correspondentes.
- Usar o sufixo `Aggregate` para modelos que agrupam dados relacionados em uma consulta, como `ReuniaoAggregate`, `ResumoAggregate` e `PiapAggregate`. Usar `ValueObject` para valores, projeções auxiliares e representações de apoio, como `PlantaValueObject`, `MedicaoValueObject` e `ListaValueObject<T>`.
- Preservar os nomes das propriedades serializadas. As interfaces em `Interfaces/` seguem o prefixo `I`, como `IConsultas.cs`.
- Definir as entidades de acordo com o mapa de contextos e os contextos delimitados, respeitando os limites e relacionamentos entre eles.
- Criar as entidades com base no modelo de dados definido em `resources/sql/schema.sql`, respeitando seus relacionamentos.
- Criar Domain Services quando necessário.
- Em `Entities/{Contexto}/` e em todas as suas subpastas, manter um tipo por arquivo. O nome do tipo e o nome do arquivo antes de `.cs` devem ser idênticos e terminar com o sufixo da responsabilidade, inclusive para classes estáticas e tipos compartilhados.

| Local no contexto | Sufixo obrigatório | Exemplo |
| --- | --- | --- |
| Raiz do agregado | `Aggregate` | `DashboardAggregate.cs` |
| `ValueObjects/` | `ValueObject` | `MedicaoValueObject.cs` |
| `DTOs/` | `Dto` | `SnapshotDto.cs` |
| `Service/` | `Service` | `IndicadoresService.cs` |

- Manter no Core também os DTOs usados pelo Dapper, sem dependências de infraestrutura. Reservar `Entities/Compartilhado/` para tipos comuns a vários contextos.
- Não possuir dependência de nenhum outro projeto da solução.

## 6. Projeto `CRDigital.Infrastructure`

Responsável pelo acesso aos dados.

- Organizar os métodos de acesso em `Queries/{Contexto}/`. Em `Sql/`, criar um arquivo C# por consulta com nome específico e uma instrução por resultado. Manter subconsultas e CTEs junto da instrução que as utiliza. Manter a execução compartilhada dos lotes em `Consultas.cs`. Reutilizar fragmentos SQL do contexto que os define.
- Compor os lotes em `Consultas.{Operacao}.cs` pelas referências às consultas na ordem de leitura do Dapper. Por exemplo, o dashboard combina `BuscarPlanta.Sql`, `ListarSnapshots.Sql` e `ListarIndicadoresDoDashboard.Sql`.
- Priorizar SQL relacional simples, com colunas explícitas e parâmetros. Usar Multi-Mapping do Dapper para relacionamentos na mesma linha. Para coleções independentes, usar `QueryMultipleAsync` e associar os resultados por chave em C#, evitando consultas por registro.
- Restringir funções e operadores JSON às colunas JSON ou JSONB do esquema, atualmente `indicador_valor.payload` e `dashboard_snapshot.kpi_json`. A serialização da resposta HTTP cabe à API.
- Manter estruturas SQL mais complexas apenas quando houver motivo específico. Registrar a consulta, a justificativa e a alternativa em `tradeoffs.md` e resumir em `DECISOES.md`.
- Criar uma pasta para as configurações de comunicação com o banco de dados via Dapper.
- Disponibilizar essas configurações por meio de um método de extensão, para registro no container de DI do projeto da API.

## 7. Diretrizes gerais de implementação

- Remover todos os imports (`using`) não utilizados dos arquivos C# antes de concluir cada alteração. Verificar a solução com `dotnet format style CRDigital.slnx --diagnostics IDE0005 --severity info --verify-no-changes`.
- Desenvolver o código da forma mais simples possível, evitando complexidades desnecessárias.
- Priorizar simplicidade e performance nas consultas SQL, evitando relacionamentos, junções e complexidade desnecessários.
- Respeitar os contextos delimitados e não ultrapassar os limites de suas responsabilidades.
- Não implementar funcionalidades fora da especificação dos documentos oficiais.
- Consultar o responsável pelo projeto antes de tomar qualquer decisão complexa de arquitetura ou implementação.
- Registrar obrigatoriamente cada decisão técnica em um arquivo chamado `tradeoffs.md`, incluindo a decisão tomada, sua justificativa e os trade-offs avaliados.

## 8. Docker Compose e banco de dados

- Manter a API e o PostgreSQL como serviços permanentes. A preparação do banco termina antes da inicialização da API. O perfil opcional `testes` executa a suíte sob demanda.
- Aplicar o esquema e os índices em uma transação. Importar os 14 CSVs somente quando todas as tabelas do desafio estiverem vazias.
- Manter a execução isolada de `pgr-postgres` para os scripts manuais e a aplicação legada. Consulte o [guia de execução](../README.md#executar-com-docker).

## 9. Referências

- [Enunciado](desafio/README.md) com os requisitos e o escopo do desafio técnico.
- [Casos de uso](desafio/casos-de-uso.md) e regras de negócio.
- `resources/sql/schema.sql`: modelo de dados.
- `docker-compose.yml`: configuração do ambiente de banco de dados.
- `resources/legado`: base de referência de queries e regras de negócio não especificadas na documentação. Não reaproveite por reaproveitar, tenha critério, caso for possível otimizar dentro do que especificamos acima, faça.
