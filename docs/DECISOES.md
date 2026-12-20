# Implementação e verificação

## Inicialização com Docker Compose

Adotamos o [Docker Compose](../docker-compose.yml) para que o avaliador possa compilar, executar e testar a solução sem instalar .NET, Node.js ou PostgreSQL na máquina. O projeto mantém o nome `assets` para reutilizar o volume `assets_pgr_postgres_data` após a reorganização do repositório.

1. O serviço `pgr-postgres` executa o PostgreSQL 16. O Compose aguarda o sucesso de `pg_isready` antes de iniciar a preparação.
2. A [imagem de preparação](../resources/Dockerfile) gera 14 CSVs com Node.js 22 durante a construção, usando a semente padrão `20261130`. O serviço `preparar-banco` executa o [lote SQL](../resources/sql/preparar-banco.sql) em uma transação com bloqueio contra preparações concorrentes. Aplica o esquema, importa os CSVs somente se todas as tabelas estiverem vazias e cria os índices. A importação confere os cabeçalhos e respeita a ordem das chaves estrangeiras.
3. A API inicia somente após a saída bem-sucedida de `preparar-banco`. A imagem `crdigital-api:local` usa o estágio `final` do [Dockerfile da API](../src/CRDigital/Dockerfile). O perfil opcional `testes` usa o estágio com o SDK e habilita a integração com PostgreSQL.

A API e os testes acessam `pgr-postgres:5432` na rede interna. Por padrão, a máquina hospedeira acessa o banco na porta `55432` e o Swagger em `http://localhost:8080/swagger`. Os comandos de execução e teste estão no [guia do repositório](../README.md#executar-com-docker). As [alternativas avaliadas](tradeoffs.md#execução-em-contêineres) detalham os custos dessa configuração.

### Divisão de responsabilidades entre os Dockerfiles

Mantemos dois Dockerfiles porque a preparação dos dados e a aplicação .NET usam ferramentas e arquivos de origem distintos. A API e os testes compartilham a mesma compilação. O serviço `pgr-postgres` usa diretamente a imagem oficial `postgres:16-alpine`.

| Dockerfile | Contexto de construção | Responsabilidade |
| --- | --- | --- |
| [resources/Dockerfile](../resources/Dockerfile) | Raiz do repositório, com arquivos limitados por [Dockerfile.dockerignore](../resources/Dockerfile.dockerignore) | Reúne o gerador e o esquema de `resources/` com os [índices](../src/CRDigital.Infrastructure/indices.sql) de `src/`. O estágio `dados` gera os CSVs. A imagem de preparação executa `psql` contra o banco do serviço `pgr-postgres` e encerra. |
| [src/CRDigital/Dockerfile](../src/CRDigital/Dockerfile) | Diretório `src/`, com as regras de [src/.dockerignore](../src/.dockerignore) | O estágio `build` compila e publica a API. O estágio `testes` reutiliza o SDK para executar a suíte. O estágio `final` copia os arquivos publicados para a imagem do runtime ASP.NET Core. |

### Validação em 20/12/2026

- **Base vazia em tabelas temporárias** — a importação produziu 20.000 reuniões e 120.000 vínculos de pilares. Após a carga, a condição de importação passou a ser falsa.
- **Docker Engine com volume existente** — as três imagens foram construídas. O serviço de preparação registrou a preservação dos dados e terminou com código 0. Os seis endpoints, o Swagger e o documento OpenAPI retornaram HTTP 200. Os 39 testes executados no contêiner passaram, incluindo a integração com PostgreSQL.

## Organização das consultas

A API expõe somente consultas. Application encaminha as queries e valida os filtros, Core define os contratos e calcula os semáforos, Infrastructure concentra as consultas. Cada consulta usa um comando Dapper parametrizado ou uma verificação escalar. As coleções independentes são lidas em conjuntos separados no mesmo lote. Os identificadores de entidade dos comentários são interpretados junto com o tipo, pois diferentes entidades podem ter o mesmo ID.

As consultas de negócio retornam páginas com totais explícitos. O painel lê os acumulados persistidos. O resumo soma segundos dos pilares independentemente do cronômetro geral. Não existe chave entre plano e PIAP no esquema. A associação de ambos é feita pela reunião. Veja [justificativas e alternativas](tradeoffs.md).

## Evolução incremental do SQL

O [esquema de referência](../resources/sql/schema.sql) define as tabelas e as restrições do desafio. A solução mantém os oito índices adicionais em [indices.sql](../src/CRDigital.Infrastructure/indices.sql), separados do esquema original. O [lote de preparação](../resources/sql/preparar-banco.sql) aplica esse arquivo após a etapa de importação, inclusive quando preserva uma base já preenchida. Para execução manual, use o [comando de aplicação dos índices](../src/README.md#banco-e-integração).

### Índices por caminho de consulta

| Índice B-tree | Tabela e colunas na ordem de busca | Consulta atendida |
| --- | --- | --- |
| `ix_indicador_valor_reuniao` | `indicador_valor (reuniao_id)` | [Medições do resumo](../src/CRDigital.Infrastructure/Queries/Reunioes/Sql/ListarMedicoesDaReuniao.cs). Localiza as leituras da reunião antes de associar indicadores e metas. |
| `ix_meta_periodo` | `meta_indicador (planta_id, periodo, indicador_id, id DESC)` | [Resumo](../src/CRDigital.Infrastructure/Queries/Reunioes/Sql/ListarMedicoesDaReuniao.cs) e [dashboard](../src/CRDigital.Infrastructure/Queries/Dashboard/Sql/ListarIndicadoresDoDashboard.cs). As três primeiras colunas identificam a chave de negócio. A última favorece a escolha do maior ID com `LIMIT 1` ou `DISTINCT ON`. |
| `ix_piap_reuniao` | `piap (reuniao_id)` | [Totais da listagem](../src/CRDigital.Infrastructure/Queries/Reunioes/Sql/ListarReunioesComTotais.cs) e [PIAPs do resumo](../src/CRDigital.Infrastructure/Queries/Piaps/Sql/ListarPiapsComAutor.cs). Restringe a contagem e a seleção de ocorrências à reunião. |
| `ix_plano_reuniao` | `plano_acao (reuniao_id)` | [Contagem de abertos](../src/CRDigital.Infrastructure/Queries/Reunioes/Sql/ListarReunioesComTotais.cs) e [planos com responsável](../src/CRDigital.Infrastructure/Queries/Reunioes/Sql/ListarPlanosComDono.cs). O filtro de conclusão e status é aplicado somente na contagem de abertos. |
| `ix_escalonamento_piap` | `escalonamento (piap_id, id)` | [Eventos dos PIAPs](../src/CRDigital.Infrastructure/Queries/Piaps/Sql/ListarEventosDosPiaps.cs). Localiza a cadeia de cada PIAP com os eventos em ordem de ID dentro da ocorrência. |
| `ix_comentario_entidade` | `comentario (entidade_tipo, entidade_id, criado_em DESC, id DESC)` | [Comentários recentes](../src/CRDigital.Infrastructure/Queries/Piaps/Sql/ListarComentariosRecentesDosPiaps.cs). A busca combina tipo e ID e permite parar nos cinco primeiros comentários de cada PIAP. A mesma chave atende [planos](../src/CRDigital.Infrastructure/Queries/Reunioes/Sql/ListarComentariosDosPlanos.cs) e [reuniões](../src/CRDigital.Infrastructure/Queries/Reunioes/Sql/ListarComentariosDaReuniao.cs). |
| `ix_snapshot_planta_periodo` | `dashboard_snapshot (planta_id, periodo DESC, id DESC)` | [Página de snapshots](../src/CRDigital.Infrastructure/Queries/Dashboard/Sql/ListarSnapshots.cs) e seleção dos períodos para os KPIs, na ordem de exibição. |
| `ix_valor_planta_periodo` | `indicador_valor (planta_id, periodo)` | [Leituras do dashboard](../src/CRDigital.Infrastructure/Queries/Dashboard/Sql/ListarIndicadoresDoDashboard.cs) para os períodos da página. |

As chaves primárias de `reuniao_usuario` e `reuniao_pilar` já começam por `reuniao_id`. A solução aproveita esses índices para localizar participantes e pilares. A ordenação dos pilares segue o campo `ordem` do cadastro.

### Verificação dos planos em 20/12/2026

Antes da inclusão dos dois índices do dashboard, no PostgreSQL 16 local, conferimos as cinco consultas abaixo com `EXPLAIN (ANALYZE, BUFFERS)` em transações somente de leitura. Usamos página 1 com 50 itens e substituímos os parâmetros por valores literais. Na listagem, analisamos a seleção dos itens separadamente da contagem total.

| Consulta e recorte | Índices adicionais observados |
| --- | --- |
| Reuniões sem filtros | `ix_piap_reuniao`, `ix_plano_reuniao` |
| Medições da reunião 2 | `ix_indicador_valor_reuniao`, `ix_meta_periodo` |
| Eventos dos PIAPs da reunião 2 | `ix_piap_reuniao`, `ix_escalonamento_piap` |
| Comentários recentes dos PIAPs da reunião 2 | `ix_piap_reuniao`, `ix_comentario_entidade` |
| Indicadores do dashboard da planta 5 | `ix_meta_periodo`. O plano também fez leituras sequenciais de `dashboard_snapshot`, `indicador` e `indicador_valor`. |

Na configuração inicial, os seis índices estavam válidos. A verificação mostra quais acessos o otimizador escolheu nessa massa. Para atribuir uma redução de latência a um índice específico, seria necessário comparar a mesma consulta com e sem esse índice em uma base descartável. Veja os [custos e alternativas](tradeoffs.md#custos-dos-índices-adicionais).

### Desempenho do dashboard após a indexação

O [legado](../resources/legado/MotorIndicadoresLegado.cs#L169) já ordenava snapshots por planta, período e ID e [buscava medições por planta e data](../resources/legado/MotorIndicadoresLegado.cs#L247). O esquema original não indexava esses caminhos. A refatoração reuniu os períodos da página em uma consulta. No plano inicial, o PostgreSQL ainda percorria as duas tabelas sequencialmente.

Acrescentamos os dois últimos índices da tabela e trocamos `periodo IN (SELECT periodo FROM pagina)` por `periodo = ANY(ARRAY(SELECT periodo FROM pagina))` nas leituras e metas. No plano observado, o banco passou a usar as datas da página na busca por índice. O desempate pelo maior ID, a paginação e o contrato HTTP permaneceram iguais.

**Medição em 20/12/2026.** Usamos PostgreSQL 16.16 em um contêiner isolado, com cópia da base de 12.000 snapshots e 64.000 medições, após `VACUUM ANALYZE`. Comparamos três configurações da API .NET 10 em Release. A usou os seis índices iniciais e o filtro original. B acrescentou só os dois índices. C acrescentou também o filtro com `ANY`.

Executamos `GET /api/dashboard/{plantaId}?pagina={pagina}&tamanhoPagina=50` em seis rodadas na ordem A, B, C, C, B, A. A cada rodada, por cenário, descartamos cinco chamadas de aquecimento e medimos 25. As requisições foram sequenciais, em conexão HTTP persistente local, até a leitura integral do corpo. Cada configuração teve 200 medições, 50 por cenário.

| Planta e página | A · mediana | B · mediana | C · mediana |
| --- | ---: | ---: | ---: |
| 5, página 1 | 12,276 ms | 8,421 ms | 7,384 ms |
| 2, página 1 | 12,085 ms | 8,316 ms | 7,328 ms |
| 3, página 10 | 12,605 ms | 9,552 ms | 8,977 ms |
| 10, página 20 | 13,041 ms | 9,985 ms | 9,244 ms |
| **Mediana global** | **12,522 ms** | **9,204 ms** | **8,419 ms** |
| **Percentil 95 global** | **13,538 ms** | **10,895 ms** | **9,704 ms** |

A mediana caiu 26,5% com os índices e 32,8% com a mudança completa em relação a A. O percentil 95 caiu 28,3%. A comparação é entre versões da API refatorada, em ambiente local e sem concorrência. Não mede o tempo do executável legado.

Para a planta 5, página 1, o plano da consulta dos KPIs com `EXPLAIN (ANALYZE, BUFFERS)` passou de 2.296 para 683 acessos a blocos encontrados no cache compartilhado. O plano final usou os dois índices novos e `ix_meta_periodo`. A leitura sequencial do cadastro de quatro indicadores foi mantida.

Comparamos os corpos HTTP de A e C nas 244 páginas das 12 plantas. Todos coincidiram byte a byte. Após aplicar a configuração C no ambiente Docker local, os 39 testes passaram. Consulte os [custos e alternativas](tradeoffs.md#índices-do-dashboard).

## Paginação das consultas de negócio · 20/12/2026

A decisão substitui o retorno integral em uma única chamada. Clientes que consumiam todas as linhas precisam navegar pelas páginas. O [contrato de uso](../src/README.md#paginação-das-consultas) adota 50 itens por padrão e máximo de 100 para limitar o volume inicial sem perder acesso ao histórico. Esses valores são escolhas de implementação. O OpenAPI expõe os dois parâmetros e seus limites.

| Contexto | Unidade e ordem | Dados preservados |
| --- | --- | --- |
| Reuniões | Aplicar planta e nível antes de ordenar por ID crescente | Contar participantes, presentes, PIAPs e planos abertos apenas para as reuniões selecionadas, incluindo todos os vínculos de cada uma |
| PIAPs | Selecionar IDs crescentes e usar o mesmo recorte nos três conjuntos | Autor, eventos completos e cinco comentários mais recentes por PIAP, com desempate por ID |
| Escalonamentos | Paginar eventos por ID crescente antes das junções | Incluir o PIAP e o antecessor mesmo quando o antecessor está em outra página |
| Dashboard | Selecionar snapshots da planta por período e ID decrescentes | Buscar leituras e metas dos períodos selecionados e preservar os quatro KPIs por snapshot |
| Resumo | Aplicar a mesma página separadamente a participantes, pilares, indicadores, planos, PIAPs e comentários da reunião | Manter cabeçalho, contagens por coleção e tempo global dos pilares. Comentários de planos e eventos de PIAP acompanham os pais |
| Saúde | Retornar um estado único | Preservar a verificação escalar sem parâmetros de página |

### Medição local da primeira resposta

API em Release no loopback, mesma base PostgreSQL, uma chamada de aquecimento e mediana de três leituras HTTP sequenciais por rota, incluindo a leitura integral do corpo. A coluna anterior representa a resposta completa. A nova usa a página 1 de tamanho 50. Os tempos são observações locais e não medem a navegação pelo conjunto inteiro.

| Rota | Bytes antes | Bytes agora | Mediana antes | Mediana agora |
| --- | ---: | ---: | ---: | ---: |
| Reuniões sem filtro | 10.616.609 | 26.466 | 322,1 ms | 7,1 ms |
| PIAPs | 8.706.704 | 52.195 | 218,5 ms | 7,6 ms |
| Escalonamentos | 6.263.965 | 22.746 | 225,2 ms | 3,8 ms |
| Dashboard da planta 5 | 1.801.119 | 91.331 | 121,9 ms | 15,1 ms |
| Resumo da reunião 2 | 5.467 | 5.633 | 6,9 ms | 7,6 ms |

As coleções do resumo 2 já cabiam na página. A resposta ganhou metadados e a consulta passou a calcular totais. A amostra pequena não permite atribuir a diferença de latência a uma causa isolada.

## Dashboard com KPIs compartilhados · 20/12/2026

Vários snapshots de uma planta podem compartilhar período, leitura e meta. A consulta agrupa os KPIs da página por todos os campos projetados, incluindo IDs, período, valor, origem, limites e payload JSONB. Os demais campos da resposta derivam desses valores. O ID do snapshot identifica o vínculo e fica fora da comparação do KPI. O SQL reúne os IDs vinculados com `array_agg`. O mapeamento devolve um único objeto por grupo e índices por snapshot, conforme o [contrato do dashboard](../src/README.md#kpis-do-dashboard). Nenhum registro do banco é excluído.

Na base local, as 244 páginas de 50 itens das 12 plantas continham 12.000 snapshots distintos. A reconstrução por índices reproduziu o JSON anterior em todas as páginas, incluindo a ordem dos 48.000 vínculos. As páginas passaram a transmitir 19.681 objetos de KPI ao todo. Os corpos HTTP somados passaram de 21.696.979 para 10.560.395 bytes.

## Rastreabilidade

| Escopo | Evidência local | Verificação dependente do banco |
| --- | --- | --- |
| RF01 | HTTP 503 com banco indisponível | HTTP 200 e SELECT 1 |
| RF02, RN01–02 | Testes de filtros N1 a N5, combinações e rejeição antes de acessar o banco. HTTP 400 para N6 | Conferir as 20 mil reuniões e contagens com o resumo |
| RF03, RN04–05 | Testes dos quatro KPIs, limites inclusivos, ausência de valores, override e auditoria | Conferir snapshots, metas e períodos |
| RF04–05, RN06–07 | Revisão dos campos e vínculos do esquema | Conferir comentários recentes, marcadores e cadeia de eventos |
| RF06, RN03 e RN08 | Testes da soma de segundos e retorno 404. HTTP 400 para ID não numérico | Conferir ordem dos pilares, presença, indicadores, ações e comentários |
| RNF01–04 | Revisão das consultas por conjunto e uso do pool | Medir latência, memória e planos de execução |
| RNF05–08 | Build net10.0 com SDK 11.0.101, 28 testes unitários aprovados, OpenAPI HTTP 200, README e registro de decisões | Teste de integração optativo com PostgreSQL 16 |

Na validação com PostgreSQL 16, os 29 testes passaram, incluindo a integração. O resumo passou a buscar a última meta por chave e os comentários pelos IDs envolvidos. Os índices ficam em CRDigital.Infrastructure/indices.sql. O custo adicional é o armazenamento e a manutenção dos índices. Na medição local de 19/12/2026, a versão com Multi-Mapping apresentou medianas menores nos oito cenários de negócio em relação à versão com projeções JSON, tanto em série quanto com quatro chamadas simultâneas. Em três rodadas, as 1.080 chamadas medidas retornaram HTTP 200. Em série, a mediana de PIAPs caiu de 194,28 para 70,01 ms e a de escalonamentos, de 111,41 para 48,74 ms.

Para comparar com o legado, use a mesma carga com semente 20261130 e execute a referência conforme o [guia do legado](../resources/legado/README.md) na porta 3300. Compare por ID os itens comuns, considerando os limites do legado e as diferenças registradas. Meça as mesmas rotas após aquecimento, registre tamanho da resposta, mediana e percentil 95 e confira as consultas com EXPLAIN (ANALYZE, BUFFERS) em base descartável. Separe o custo de serialização da execução SQL.

## Mapeamento relacional

A refatoração retirou do PostgreSQL a montagem das respostas com `row_to_json`, `json_build_object` e `json_agg`. O Dapper recebe colunas relacionais e usa Multi-Mapping quando uma linha representa mais de um objeto. O ASP.NET Core serializa a resposta HTTP. A listagem de reuniões agrega as contagens por reunião antes das junções. A trilha de escalonamentos mantém o vínculo opcional com o evento anterior. Apenas `payload` e `kpi_json` são lidos como JSONB.

As cinco consultas de negócio usam `QueryMultipleAsync` com isolamento `RepeatableRead`. Cada lote lê uma visão consistente e associa as coleções por chave em memória. Isso exige memória na API e evita consultas por registro.

- O dashboard mantém duas CTEs com `DISTINCT ON` para escolher a leitura e a meta de maior ID. O `CROSS JOIN` garante os quatro KPIs por snapshot.
- O resumo usa `LEFT JOIN LATERAL` para buscar uma única meta por medição, inclusive quando não há meta cadastrada para o período.
- A listagem e o resumo de PIAPs usam `CROSS JOIN LATERAL` com `LIMIT 5` para limitar os comentários aos cinco mais recentes por PIAP.

Na refatoração anterior à paginação, os corpos HTTP coincidiram em tamanho e hash antes e depois da mudança nas seis rotas, incluindo reuniões sem filtro e com planta 5 e nível N2, dashboard da planta 5 e resumos 1 e 2.

## Organização por contexto

### Caminho de uma consulta

1. `ConsultasController` cria a query e chama `MainController.Executar<T>`. O MediatR encaminha a solicitação ao handler correspondente.
2. O handler aplica as validações da operação antes de chamar `IConsultas`, interface do Core. Por exemplo, `ListarReunioesHandler` devolve os erros de `ListarReunioesValidator` sem acessar o banco quando os filtros são inválidos.
3. A injeção de dependência resolve `IConsultas` para `Consultas`. Os arquivos parciais organizam a implementação por contexto. Para lotes, `LerConjuntosAsync` gerencia conexão, transação e execução, enquanto o método de leitura da operação monta os objetos do Core.
4. O handler devolve `Resultado<T>`. No dashboard, por exemplo, `ConsultarDashboardHandler` converte a ausência de planta em `NaoEncontrado` com a mensagem correspondente. O controller base retorna os dados com HTTP 200 ou usa `Erros` para formatar as respostas 400 e 404. Falhas de banco e timeouts são tratados por `Erros` com HTTP 503.

Os testes de RF02, RF03 e RF06 exercitam filtros inválidos, planta e reunião ausentes e o retorno do painel encontrado com o envio pelo MediatR simulado.

Os modelos do Core usam `Aggregate` para dados agrupados e `ValueObject` para valores auxiliares. A mudança afeta referências C# e pode alterar os nomes de esquemas OpenAPI. As propriedades JSON mantêm os nomes originais. O contrato de retorno fica em `CRDigital.Application/Common/Resultado.cs`.

## Projeções no Core e consultas especializadas

Cada agregado, DTO e objeto de valor ocupa um arquivo em `CRDigital.Core/Entities/{Contexto}`. As pastas `DTOs` e `ValueObjects` separam as projeções das consultas e os objetos de valor. Tipos de uso comum ficam em `Compartilhado`.

Em `CRDigital.Infrastructure/Queries/{Contexto}/Sql`, cada arquivo identifica um resultado. As classes SQL expõem instruções parametrizadas. A ordem no lote corresponde à ordem de leitura do `GridReader`.

| Operação | Interação entre SQL e classes |
| --- | --- |
| Reuniões | `ListarReunioesComTotais` entrega uma linha por reunião. O Dapper separa `ReuniaoDto`, `PlantaValueObject` e `TotaisReuniaoDto` para construir `ReuniaoListadaAggregate`. |
| Dashboard | `LoteDashboard` combina `BuscarPlanta`, `ListarSnapshots` e `ListarIndicadoresDoDashboard`. `LerDashboardAsync` associa as medições pelo ID do snapshot e monta `DashboardAggregate`. |
| PIAPs | `LerPiapsAsync` agrupa eventos e comentários por ID do PIAP e os associa ao `PiapAggregate` quando lê a ocorrência e seu autor. |
| Escalonamentos | O Multi-Mapping reúne o evento, o antecessor opcional e o resumo do PIAP em `EscalonamentoAggregate`. |
| Resumo | `LerResumoAsync` associa comentários aos planos e reutiliza `LotePiaps` e `LerPiapsAsync` com o ID da reunião. O dashboard e o resumo compartilham `MapearMedicao` para converter `MedicaoDto` em `MedicaoValueObject`. |

Nos contextos do Core, os nomes de arquivos e tipos terminam em `Aggregate`, `ValueObject`, `Dto` ou `Service`, conforme a responsabilidade. O cálculo dos indicadores fica em `Dashboards/Service/IndicadoresService.cs`.
