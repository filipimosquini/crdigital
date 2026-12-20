# CR Digital | Gestão de rotinas industriais

O CR Digital reúne em uma API de consulta os dados usados nas reuniões de desempenho das plantas industriais. A partir de uma reunião, é possível verificar quem participou, quanto tempo cada pilar consumiu, quais indicadores ficaram fora da faixa esperada e quais ações ou escalonamentos decorreram das ocorrências.

O projeto moderniza a [aplicação de referência em .NET 8](resources/legado/README.md). O objetivo é reduzir consultas repetidas ao PostgreSQL, limitar o volume das respostas e tornar as regras de negócio verificáveis. A solução cobre as seis rotas GET do [desafio técnico](docs/desafio/README.md). Cadastro, edição e notificações ficam fora do escopo. Os dados são sintéticos.

[Executar com Docker](#executar-com-docker) · [API](#consultas-da-api) · [Stack](#stack) · [Arquitetura](#arquitetura) · [DER](#modelo-de-dados) · [Regras](#regras-de-negócio) · [Comparativo](#do-legado-ao-projeto-refatorado) · [Documentação](#documentação) · [Como desenvolvi o projeto com IA](#como-desenvolvi-o-projeto-com-ia)

## Executar com Docker

### 1. Obter e iniciar o projeto

Use Git e Docker com contêineres Linux e Compose v2 ou superior. A construção das imagens inclui o SDK .NET e o gerador de dados em Node.js. Se já tiver o repositório, execute os dois últimos comandos na raiz.

```sh
git clone https://github.com/filipimosquini/crdigital.git
cd crdigital
docker compose up -d --build
docker compose ps -a
```

O [Compose](docker-compose.yml) inicia o PostgreSQL 16 e aguarda a verificação de saúde. O serviço temporário `preparar-banco` aplica o [esquema](resources/sql/schema.sql), importa os 14 CSVs se todas as tabelas estiverem vazias e cria os [índices](src/CRDigital.Infrastructure/indices.sql). Quando ele termina com `Exited (0)`, a API pode iniciar. Esse estado é esperado.

> **Dados existentes** — A carga automática preserva uma base que já tenha registros, mesmo que esteja incompleta. Os scripts manuais de carga esvaziam as tabelas e são dispensáveis para esta execução.

### 2. Conferir a API

| Acesso local | Como verificar |
| --- | --- |
| [Health](http://localhost:8080/health) | Confirma a comunicação da API com o PostgreSQL. Uma falha de conexão retorna HTTP 503. |
| [Swagger UI](http://localhost:8080/swagger) | Abra `GET /api/dashboard/{plantaId}`, clique em **Try it out**, informe `2` em `plantaId` e clique em **Execute**. |
| [OpenAPI](http://localhost:8080/openapi/v1.json) | Consulte o contrato JSON com parâmetros e tipos de resposta. |

```sh
curl -i http://localhost:8080/health
```

Com o banco disponível, o resultado esperado é HTTP 200 com o seguinte corpo.

```json
{"status":"ok","servico":"cr-digital","banco":"postgres"}
```

As portas locais padrão são `8080` para a API e `55432` para o banco. Para alterá-las, defina `API_PORT` e `PGR_DB_PORT` antes de subir o ambiente. Dentro da rede do Compose, a aplicação acessa `pgr-postgres:5432`.

### 3. Executar os testes

Com o ambiente iniciado, rode a suíte em um contêiner descartável.

```sh
docker compose --profile testes run --rm --build --no-deps testes
```

A [integração](src/CRDigital.Tests/PostgresTests.cs) verifica a massa da semente padrão `20261130`, incluindo 20.000 reuniões. Alterar `SEED` e reconstruir a imagem só afeta uma nova carga em base vazia. Na [validação registrada](docs/DECISOES.md#inicialização-com-docker-compose), os 39 testes passaram e as seis rotas responderam HTTP 200.

### 4. Diagnosticar e encerrar

Consulte os logs se o banco não ficar saudável, a preparação falhar ou a API não responder. O comando `down` preserva o volume nomeado.

```sh
docker compose logs pgr-postgres preparar-banco api
docker compose down
```

## Consultas da API

Os exemplos usam a massa padrão. Para acompanhar um caso, abra a lista de reuniões, localize o ID `2` e consulte o resumo. Compare os totais da lista com os participantes, os planos e os PIAPs do resumo.

| Requisito | Rota GET | Exemplo e resultado |
| --- | --- | --- |
| RF01 | `/health` | [Estado da API e do banco](http://localhost:8080/health) |
| RF02 | `/api/reunioes` | [Planta 5, nível N2](http://localhost:8080/api/reunioes?plantaId=5&nivel=N2&pagina=1&tamanhoPagina=20) com presença e totais de ocorrências e ações abertas |
| RF03 | `/api/dashboard/{plantaId}` | [Planta 2](http://localhost:8080/api/dashboard/2) com histórico, valores, metas e semáforos |
| RF04 | `/api/piaps` | [Ocorrências](http://localhost:8080/api/piaps) com autor, sinalizações, eventos e comentários recentes |
| RF05 | `/api/escalonamentos` | [Trilha de eventos](http://localhost:8080/api/escalonamentos) com origem, destino, motivo, PIAP e antecessor |
| RF06 | `/api/reunioes/{id}/resumo` | [Reunião 2](http://localhost:8080/api/reunioes/2/resumo) com participantes, pilares, indicadores, ações, PIAPs e comentários |

**Paginação.** As cinco consultas de negócio aceitam `pagina` a partir de 1 e `tamanhoPagina` entre 1 e 100. O padrão é a primeira página com até 50 itens. Mantenha os filtros e avance enquanto `pagina × tamanho_pagina < total`. No resumo, a página se aplica a cada coleção e `totais` informa as contagens individuais. Uma página excedente devolve coleções vazias. Filtros inválidos de reunião ou paginação inválida geram HTTP 400. Planta ausente no dashboard ou reunião ausente no resumo gera HTTP 404.

**Leitura do dashboard.** Para evitar repetir um KPI idêntico em vários snapshots da mesma página, a resposta contém uma coleção `kpis` na raiz. Cada snapshot informa as posições de seus indicadores em `indices_kpis`. Os índices começam em zero e valem apenas naquela resposta. Resolva as referências antes de combinar páginas.

```js
const indicadores = snapshot.indices_kpis.map(indice => painel.kpis[indice]);
```

## Stack

| Componente | Tecnologias | Uso |
| --- | --- | --- |
| API | C#, .NET 10, ASP.NET Core, OpenAPI e Swagger UI | Rotas HTTP, serialização JSON e exploração do contrato |
| Aplicação | MediatR 12 e FluentValidation 11 | Encaminhamento das consultas e validação dos filtros de reuniões |
| Persistência | PostgreSQL 16, Npgsql 7 e Dapper 2 | Conexões, SQL parametrizado e mapeamento dos resultados |
| Testes | xUnit e Moq | Testes de regras, erros, paginação e integração com PostgreSQL |
| Ambiente | Docker Compose e Node.js 22 | Construção das imagens, geração da massa sintética e execução da suíte |

## Arquitetura

A [solução .NET](src/CRDigital.slnx) implementa o lado de leitura do CQRS. O diagrama mostra o caminho de uma consulta e como a implementação de acesso a dados se liga ao contrato definido no Core.

```mermaid
flowchart LR
    U["Cliente ou Swagger"] -->|GET| A["CRDigital · API"]
    A -->|MediatR| B["Application · Handler"]
    B -->|consulta| C["Core · IConsultas"]
    D["Infrastructure · Consultas"] -. implementa .-> C
    D -->|Dapper e Npgsql| E[("PostgreSQL")]
    B --> F["Core · Modelos e regras"]
    D --> F
```

| Projeto | Responsabilidade | Onde começar |
| --- | --- | --- |
| [CRDigital](src/CRDigital) | Recebe a requisição, registra as dependências e traduz resultados e exceções em respostas HTTP. | [Program](src/CRDigital/Program.cs), [rotas](src/CRDigital/Controllers/ConsultasController.cs) e [respostas](src/CRDigital/Controllers/MainController.cs) |
| [CRDigital.Application](src/CRDigital.Application) | Organiza cada caso de uso em uma consulta e um handler. Coordena validações e resultados de sucesso, entrada inválida ou recurso ausente. | [Casos de uso](src/CRDigital.Application/Features) e [Resultado](src/CRDigital.Application/Common/Resultado.cs) |
| [CRDigital.Core](src/CRDigital.Core) | Define contratos, agregados e regras de cálculo sem depender do ASP.NET Core ou de SQL. | [IConsultas](src/CRDigital.Core/Interfaces/IConsultas.cs) e [entidades](src/CRDigital.Core/Entities) |
| [CRDigital.Infrastructure](src/CRDigital.Infrastructure) | Implementa as consultas, controla a conexão e a transação e monta os modelos de leitura. | [Registro](src/CRDigital.Infrastructure/Configuration/Registro.cs), [leitura dos lotes](src/CRDigital.Infrastructure/Consultas.cs) e [SQL por contexto](src/CRDigital.Infrastructure/Queries) |
| [CRDigital.Tests](src/CRDigital.Tests) | Verifica regras isoladas, contratos HTTP e resultados sobre a massa de referência. | [Regras](src/CRDigital.Tests/RegrasTests.cs), [paginação](src/CRDigital.Tests/PaginacaoTests.cs) e [integração](src/CRDigital.Tests/PostgresTests.cs) |

## Modelo de dados

O diagrama entidade-relacionamento (DER) mostra as 14 tabelas do [esquema PostgreSQL](resources/sql/schema.sql) em duas vistas. `planta` e `reuniao` aparecem nas duas. Os atributos foram reduzidos às chaves e aos campos necessários para entender as consultas. As cardinalidades seguem a nulabilidade do esquema físico.

### Reuniões, pessoas e ocorrências

```mermaid
erDiagram
    planta |o--o{ pessoa : vincula
    planta |o--o{ reuniao : realiza
    reuniao ||--o{ reuniao_usuario : registra
    pessoa ||--o{ reuniao_usuario : participa
    reuniao ||--o{ reuniao_pilar : organiza
    pilar ||--o{ reuniao_pilar : compoe
    planta |o--o{ plano_acao : acompanha
    reuniao |o--o{ plano_acao : origina
    pessoa |o--o{ plano_acao : assume
    planta |o--o{ piap : registra
    reuniao |o--o{ piap : identifica
    pessoa |o--o{ piap : cria
    piap |o--o{ escalonamento : gera
    pessoa |o--o{ comentario : escreve
    planta {
        int id PK
        string codigo UK
    }
    pessoa {
        int id PK
        int planta_id FK
    }
    reuniao {
        bigint id PK
        int planta_id FK
        string nivel
        date data_reuniao
    }
    reuniao_usuario {
        bigint reuniao_id PK, FK
        int pessoa_id PK, FK
        boolean presente
        string papel
    }
    pilar {
        int id PK
        int ordem
    }
    reuniao_pilar {
        bigint reuniao_id PK, FK
        int pilar_id PK, FK
        int timer_segundos
    }
    plano_acao {
        bigint id PK
        bigint reuniao_id FK
        int planta_id FK
        int dono_id FK
        date prazo
    }
    piap {
        bigint id PK
        bigint reuniao_id FK
        int planta_id FK
        int criado_por FK
        string status
    }
    escalonamento {
        bigint id PK
        bigint piap_id FK
        bigint campo_escalonado_id
    }
    comentario {
        bigint id PK
        int pessoa_id FK
        string entidade_tipo
        bigint entidade_id
    }
```

**Vínculos lógicos.** O par `(entidade_tipo, entidade_id)` direciona um comentário para uma reunião, um plano ou um PIAP. O campo `campo_escalonado_id` aponta para o evento anterior. O esquema não declara chaves estrangeiras para essas referências. Um plano e um PIAP podem compartilhar uma reunião sem que exista uma relação direta entre eles.

### Indicadores, metas e histórico

```mermaid
erDiagram
    planta |o--o{ dashboard_snapshot : consolida
    planta |o--o{ indicador_valor : mede
    reuniao |o--o{ indicador_valor : apresenta
    indicador |o--o{ indicador_valor : identifica
    planta |o--o{ meta_indicador : define
    indicador |o--o{ meta_indicador : possui
    planta {
        int id PK
    }
    reuniao {
        bigint id PK
    }
    indicador {
        int id PK
        string nome
        float meta
        float limite_verde
        float limite_amarelo
    }
    indicador_valor {
        bigint id PK
        int planta_id FK
        bigint reuniao_id FK
        int indicador_id FK
        date periodo
        float real
        float acumulado
        string override_valor
        jsonb payload
    }
    meta_indicador {
        bigint id PK
        int planta_id FK
        int indicador_id FK
        date periodo
        string valor
        string tipo_periodo
    }
    dashboard_snapshot {
        bigint id PK
        int planta_id FK
        date periodo
        float delay
        float speed_loss
        float waste
        float oee
        jsonb kpi_json
    }
```

O dashboard cruza a planta e o período do snapshot com cada indicador. Quando há várias medições ou metas para a mesma chave, a consulta escolhe o maior ID. Esse critério resolve empates de forma determinística, sem garantir a ordem cronológica das medições.

## Regras de negócio

| Regra | Comportamento da API |
| --- | --- |
| RN01 · Governança | A reunião pertence a uma planta e a um nível de N1 a N5. A listagem aceita os dois filtros isolados ou combinados. |
| RN02 · Presença | Cada vínculo entre reunião e pessoa registra papel e presença. A listagem separa inscritos de presentes. |
| RN03 · Pilares | O resumo ordena os pilares e soma o tempo em segundos de todos eles, independentemente da página e do cronômetro geral. |
| RN04 · Semáforo | Para OEE, valores maiores são melhores. Para Delay, Speed Loss e Waste, valores menores são melhores. As faixas incluem os limites. Vermelho sinaliza necessidade de tratativa. |
| RN05 · Medições | Um override numérico finito prevalece sobre o realizado. O retorno preserva o valor registrado, o acumulado e os dados de auditoria disponíveis. |
| RN06 · PIAP | Cada ocorrência descreve problema, impacto e ação imediata. A consulta inclui autor, status, Top 3, Go & See, suporte solicitado, eventos e até cinco comentários recentes. |
| RN07 · Escalonamento | Cada evento identifica o PIAP, os níveis de origem e destino, o motivo e o antecessor quando disponível. |
| RN08 · Plano de ação | O resumo exibe responsável, descrição, prazo, status, conclusão, semáforo armazenado e comentários. Planos cancelados ou concluídos ficam fora da contagem de abertos. |

## Do legado ao projeto refatorado

A referência em .NET 8 atende na porta `3300` e pode ser executada pelo [guia do legado](resources/legado/README.md). Para comparar resultados, use a mesma base e confira os registros pelo ID. Os limites, os campos e a estrutura das respostas mudaram.

| Aspecto | Legado | Projeto refatorado |
| --- | --- | --- |
| Entrada HTTP | [HttpListener e roteamento manual](resources/legado/Program.cs#L250) | [Controllers ASP.NET Core](src/CRDigital/Controllers/ConsultasController.cs), MediatR e contrato OpenAPI |
| Acesso a dados | SQL montado em texto e consultas adicionais dentro de laços | [Dapper e Npgsql](src/CRDigital.Infrastructure/Consultas.cs) com parâmetros, lotes e agrupamento por chave |
| Consistência | Leituras independentes durante a montagem da resposta | Contagens e itens da mesma chamada compartilham uma transação `RepeatableRead`. Páginas diferentes podem observar mudanças entre requisições. |
| Volume | [Limites padrão](resources/legado/Program.cs#L38) de 12 reuniões, 10 snapshots, 12 PIAPs e 15 escalonamentos | [Paginação](src/CRDigital.Core/Entities/Compartilhado/ValueObjects/PaginacaoValueObject.cs) no banco, ordenação determinística e total filtrado |
| Saída | Dicionários com campos de diagnóstico como `tempo_ms` e `consultas_sql` | Modelos tipados em JSON, metadados de paginação e [tratamento centralizado de erros](src/CRDigital/Infrastructure/Erros.cs) |

### Rastreabilidade das regras

A coluna central aponta para a implementação que serviu de referência. A última coluna identifica o destino da regra e as mudanças observáveis. As regras RN01–RN08 seguem a numeração dos [requisitos funcionais](docs/requisitos/funcionais.md).

#### Saúde, reuniões e resumo

| Regra | Origem no legado | Implementação atual |
| --- | --- | --- |
| RF01 · Conexão com o banco | [Verificação direta](resources/legado/Program.cs#L397) | [VerificarSaudeAsync](src/CRDigital.Infrastructure/Queries/Saude/Consultas.Saude.cs) executa a consulta escalar. [Erros](src/CRDigital/Infrastructure/Erros.cs) converte falha do banco ou timeout em 503. O legado usava 500. |
| RN01 · Planta e nível | [Filtros da listagem](resources/legado/GerenciadorCrDigital.cs#L99) | [Validador](src/CRDigital.Application/Features/Reunioes/Queries/ListarReunioes/ListarReunioesValidator.cs) exige planta positiva e nível N1–N5 quando informados. [SQL](src/CRDigital.Infrastructure/Queries/Reunioes/Sql/ListarReunioesComTotais.cs) filtra antes de paginar por ID. |
| RN01 · Cabeçalho e ausência | [Resumo por ID](resources/legado/GerenciadorCrDigital.cs#L449) | [BuscarReuniao](src/CRDigital.Infrastructure/Queries/Reunioes/Sql/BuscarReuniao.cs) reúne planta, horários, status, cronômetro e texto. O [handler](src/CRDigital.Application/Features/Reunioes/Queries/ResumirReuniao/ResumirReuniaoHandler.cs) sinaliza reunião inexistente para HTTP 404. |
| RN02 · Participantes | [Contagem](resources/legado/GerenciadorCrDigital.cs#L258) e [detalhes](resources/legado/GerenciadorCrDigital.cs#L531) | [ListarReunioesComTotais](src/CRDigital.Infrastructure/Queries/Reunioes/Sql/ListarReunioesComTotais.cs) conta vínculos e filtra presentes. [ListarParticipantes](src/CRDigital.Infrastructure/Queries/Reunioes/Sql/ListarParticipantes.cs) mantém pessoa, presença e papel. |
| RN03 · Ordem e tempo | [Acumulação de segundos](resources/legado/GerenciadorCrDigital.cs#L600) | [ListarPilares](src/CRDigital.Infrastructure/Queries/Reunioes/Sql/ListarPilares.cs) ordena por ordem e ID. [ContarResumo](src/CRDigital.Infrastructure/Queries/Reunioes/Sql/ContarResumo.cs) soma toda a reunião antes do recorte. |
| RN06 e RN08 · Totais | [PIAPs e planos abertos](resources/legado/GerenciadorCrDigital.cs#L283) | [Contagens em SQL](src/CRDigital.Infrastructure/Queries/Reunioes/Sql/ListarReunioesComTotais.cs) incluem todos os PIAPs. Um plano aberto exige `concluido = false` e status diferente de `CANCELADO` e `CONCLUIDO`. |
| RN08 · Responsável e prazo | [Planos e comentários](resources/legado/GerenciadorCrDigital.cs#L767) | [ListarPlanosComDono](src/CRDigital.Infrastructure/Queries/Reunioes/Sql/ListarPlanosComDono.cs) preserva planos sem dono. [ListarComentariosDosPlanos](src/CRDigital.Infrastructure/Queries/Reunioes/Sql/ListarComentariosDosPlanos.cs) associa os comentários aos planos da página. |
| RF06 · Composição | [Coleções do resumo](resources/legado/GerenciadorCrDigital.cs#L825) | [LerResumoAsync](src/CRDigital.Infrastructure/Queries/Reunioes/Consultas.Resumo.cs) associa as coleções, reutiliza a leitura de PIAPs e separa [comentários da reunião](src/CRDigital.Infrastructure/Queries/Reunioes/Sql/ListarComentariosDaReuniao.cs) por tipo e ID. |

#### Dashboard e indicadores

| Regra | Origem no legado | Implementação atual |
| --- | --- | --- |
| RF03 · Histórico da planta | [Busca de planta e snapshots](resources/legado/MotorIndicadoresLegado.cs#L112) | [Handler](src/CRDigital.Application/Features/Dashboard/Queries/ConsultarDashboardHandler.cs) mantém 404 para planta ausente. [ListarSnapshots](src/CRDigital.Infrastructure/Queries/Dashboard/Sql/ListarSnapshots.cs) ordena por período e ID decrescentes e lê `tendencia` do JSON. |
| RN04 · Semáforo | [Dashboard](resources/legado/MotorIndicadoresLegado.cs#L454) e [resumo](resources/legado/GerenciadorCrDigital.cs#L690) tinham condições diferentes para OEE. | [IndicadoresService.Cor](src/CRDigital.Core/Entities/Dashboards/Service/IndicadoresService.cs) unifica os critérios. OEE usa `>=` e perdas usam `<=`, primeiro no verde e depois no amarelo. Fora dessas faixas o resultado é vermelho. Sem valor ou limites, retorna nulo. |
| RN05 · Valor efetivo | [Conversão no resumo](resources/legado/GerenciadorCrDigital.cs#L661) e [no dashboard](resources/legado/MotorIndicadoresLegado.cs#L294) | [IndicadoresService.Numero](src/CRDigital.Core/Entities/Dashboards/Service/IndicadoresService.cs) aceita vírgula ou ponto. [MedicaoValueObject](src/CRDigital.Core/Entities/Dashboards/ValueObjects/MedicaoValueObject.cs) usa o realizado quando o override é inválido e extrai valor original e justificativa do payload. |
| RN04 e RN05 · Medições e metas | [Até oito leituras por período e uma meta sem desempate](resources/legado/MotorIndicadoresLegado.cs#L247) | [ListarIndicadoresDoDashboard](src/CRDigital.Infrastructure/Queries/Dashboard/Sql/ListarIndicadoresDoDashboard.cs) seleciona os maiores IDs por planta, período e indicador. Sem leitura, usa o snapshot. Sem meta do período, usa a do cadastro. O acumulado é o persistido. |
| RN05 · Medições da reunião | [Medições por reunião](resources/legado/GerenciadorCrDigital.cs#L647) e [meta auxiliar](resources/legado/GerenciadorCrDigital.cs#L725) | [ListarMedicoesDaReuniao](src/CRDigital.Infrastructure/Queries/Reunioes/Sql/ListarMedicoesDaReuniao.cs) mantém as medições individuais paginadas e seleciona a meta de maior ID para cada chave. |
| RF03 · Repetição de KPIs | [Objetos dentro de cada snapshot](resources/legado/MotorIndicadoresLegado.cs#L405) | [Consulta agrupada](src/CRDigital.Infrastructure/Queries/Dashboard/Sql/ListarIndicadoresDoDashboard.cs) compara todos os campos do KPI, inclusive IDs e payload. [LerDashboardAsync](src/CRDigital.Infrastructure/Queries/Dashboard/Consultas.Dashboard.cs) preserva os vínculos por índices na página. |

#### PIAPs e escalonamentos

| Regra | Origem no legado | Implementação atual |
| --- | --- | --- |
| RN06 · Ocorrência e autor | [PIAPs com cadeia](resources/legado/ProcessadorOcorrenciasRotina.cs#L179) | [ListarPiapsComAutor](src/CRDigital.Infrastructure/Queries/Piaps/Sql/ListarPiapsComAutor.cs) carrega o autor opcional e as sinalizações. [PiapAggregate](src/CRDigital.Core/Entities/Piaps/PiapAggregate.cs) reúne os dados da ocorrência. |
| RN06 · Comentários recentes | [Cinco por PIAP](resources/legado/ProcessadorOcorrenciasRotina.cs#L299) | [ListarComentariosRecentesDosPiaps](src/CRDigital.Infrastructure/Queries/Piaps/Sql/ListarComentariosRecentesDosPiaps.cs) mantém o limite de cinco por ocorrência e desempata pelo maior ID. |
| RN07 · Eventos do PIAP | [Histórico por ocorrência](resources/legado/ProcessadorOcorrenciasRotina.cs#L128) | [ListarEventosDosPiaps](src/CRDigital.Infrastructure/Queries/Piaps/Sql/ListarEventosDosPiaps.cs) consulta os eventos em ordem de ID. [LerPiapsAsync](src/CRDigital.Infrastructure/Queries/Piaps/Consultas.Piaps.cs) agrupa por PIAP para a lista e o resumo. |
| RN07 · Antecessor | [Trilha e consulta do evento anterior](resources/legado/ProcessadorOcorrenciasRotina.cs#L395) | [ListarEscalonamentosComOrigem](src/CRDigital.Infrastructure/Queries/Escalonamentos/Sql/ListarEscalonamentosComOrigem.cs) reúne evento, resumo do PIAP e antecessor imediato, inclusive se este ficar fora da página. |

### Diferenças para clientes do legado

- **Filtros.** O [roteador legado](resources/legado/Program.cs#L288) aceitava `turno` em reuniões, `dias` no dashboard, `status` e `top3` em PIAPs e `nivelOrigem` e `nivelDestino` em escalonamentos. Esses parâmetros não filtram os resultados do [contrato atual](src/CRDigital/Controllers/ConsultasController.cs). No legado, `dias` ajustava o limite de snapshots de 1 a 30.
- **Tendência e periodicidade.** O [motor legado](resources/legado/MotorIndicadoresLegado.cs#L190) também procurava `trend`, adotava `ESTAVEL` como padrão e tentava inferir a tendência em caso de erro de leitura. A API atual expõe a chave `tendencia` e conserva o JSON original. Na ausência do tipo de período, o campo pode ser nulo em vez de assumir `DIA`.
- **Diagnósticos internos.** A classificação de [duração por nível](resources/legado/GerenciadorCrDigital.cs#L934), a [prioridade interna do PIAP](resources/legado/ProcessadorOcorrenciasRotina.cs#L600), os [alertas de OEE](resources/legado/MotorIndicadoresLegado.cs#L384) e os cálculos auxiliares de [saúde operacional e acumulado ponderado](resources/legado/MotorIndicadoresLegado.cs#L598) não têm equivalentes publicados nas seis rotas. A API consulta os dados armazenados e não dispara ações operacionais.

## Documentação

| Arquivo | Para que consultar |
| --- | --- |
| [Guia da aplicação](src/README.md) | Execução com o SDK, perfis do Visual Studio, carga manual e exemplos de consumo |
| [Índice da documentação](docs/README.md) | Navegação entre especificações, implementação e ambiente de referência |
| [Enunciado do desafio](docs/desafio/README.md) | Objetivo original, contratos de referência e critérios de entrega |
| [Casos de uso](docs/desafio/casos-de-uso.md) | Jornadas de governança industrial e regras operacionais |
| [Requisitos funcionais](docs/requisitos/funcionais.md) | Definições de RF01–RF06 e RN01–RN08 |
| [Requisitos não funcionais](docs/requisitos/nao-funcionais.md) | Desempenho, escalabilidade, qualidade e entrega |
| [Rastreabilidade](docs/rastreabilidade.md) | Relação entre fontes, requisitos e verificações |
| [Arquitetura](docs/arquitetura.md) | Limites das camadas, paginação e convenções de implementação |
| [Decisões técnicas](docs/DECISOES.md) | Estratégias de consulta, validação do ambiente e medições locais |
| [Trade-offs](docs/tradeoffs.md) | Alternativas avaliadas, custos e limitações das escolhas |
| [Guia do legado](resources/legado/README.md) | Execução da referência em .NET 8 e variáveis de ambiente |
| [Orientações de desenvolvimento](src/AGENTS.md) | Organização do código, comandos e critérios para alterações |

## Como desenvolvi o projeto com IA

Usei o Codex como agente de desenvolvimento. Parti do enunciado, dos casos de uso e do código legado para orientar a implementação. Defini prioridades, esclareci regras de negócio e pedi ajustes a partir do comportamento observado na aplicação. O agente analisou o código, implementou alterações, executou comandos no terminal e registrou os resultados dos testes.

Adotei princípios de **Spec-Driven Development (SDD)** sem usar um framework formal de SDD. As especificações evoluíram durante o trabalho. Por exemplo, ao solicitar a paginação das consultas, pedi que essa premissa também passasse a fazer parte da [arquitetura](docs/arquitetura.md#premissa-de-paginação-obrigatória).

### Práticas e termos utilizados

| Prática | Como foi aplicada no CR Digital |
| --- | --- |
| **Spec-Driven Development (SDD)** | Os [requisitos funcionais](docs/requisitos/funcionais.md) e os [casos de uso](docs/desafio/casos-de-uso.md) orientaram as seis rotas e os critérios de validação. |
| **AI-Assisted Development** | Usei IA para apoiar a implementação, investigar erros de execução e documentar as escolhas técnicas. |
| **Agentic Coding** | O agente editou arquivos, construiu imagens Docker e executou a suíte de testes e as medições de desempenho no ambiente do projeto. |
| **Context Engineering** | Reuni requisitos, arquitetura, [rastreabilidade](docs/rastreabilidade.md) e [orientações de desenvolvimento](src/AGENTS.md) para contextualizar as tarefas do agente. |
| **Prompt Engineering** | Refinei as instruções com critérios verificáveis. No dashboard, especifiquei que apenas nós integralmente iguais deveriam ser considerados duplicados. |
| **Human-in-the-Loop (HITL)** | Testei a aplicação, relatei falhas no Visual Studio e no Swagger e condicionei a adoção de novos índices à simplicidade da solução e à demonstração de ganho. |
| **AI-Assisted Reverse Engineering** | O agente comparou o legado com os requisitos e identificou regras preservadas, alteradas ou fora do escopo na [matriz de rastreabilidade](#rastreabilidade-das-regras). |
| **AI-Assisted Refactoring** | O agente reorganizou as consultas em lotes e ajustou a seleção de períodos do dashboard. As alternativas e os custos estão nos [trade-offs](docs/tradeoffs.md#índices-do-dashboard). |
| **AI-Assisted Testing** | O agente criou e executou testes automatizados e comparou as respostas das 244 páginas do dashboard antes e depois da otimização de SQL. O [experimento](docs/DECISOES.md#desempenho-do-dashboard-após-a-indexação) registra o método e os resultados. |

### Sugestão de commit para a entrega inicial

<details>
<summary>Ver mensagem no formato Conventional Commits</summary>

```text
feat: moderniza o backend do CR Digital com desenvolvimento orientado por especificações

- Implementa API REST em .NET 10 com arquitetura em camadas e CQRS
- Migra as regras de negócio do legado aplicáveis às seis consultas
- Implementa consultas parametrizadas com Dapper e PostgreSQL
- Adiciona paginação, índices e otimizações de desempenho
- Implementa testes unitários e de integração
- Configura ambiente reproduzível com Docker Compose
- Documenta arquitetura, DER, decisões técnicas e trade-offs
- Relaciona requisitos e regras do legado à implementação atual

Desenvolvimento orientado por especificações (SDD), com apoio do Codex,
Agentic Coding, Context Engineering e supervisão humana (Human-in-the-Loop).

Validação com 39 testes automatizados aprovados, comparação de integridade
das respostas e medições de desempenho do dashboard.
```

</details>
