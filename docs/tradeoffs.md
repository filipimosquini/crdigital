# Registro de decisões técnicas

## Execução em contêineres

A [configuração do Compose](DECISOES.md#inicialização-com-docker-compose) prioriza a reprodução do desafio e a preservação da base local.

| Escolha | Benefício | Custo e alternativa |
| --- | --- | --- |
| [Manter dois Dockerfiles](DECISOES.md#divisão-de-responsabilidades-entre-os-dockerfiles) | A aplicação pode ser compilada a partir de `src/` sem depender do gerador de dados. A preparação pode evoluir sem alterar os estágios da API e dos testes. | É preciso manter os dois contextos e suas regras de exclusão alinhados ao Compose. Um único Dockerfile com múltiplos estágios também isolaria as dependências finais, mas exigiria um contexto comum ou contextos adicionais para acessar os arquivos das duas árvores. |
| Preparar o banco em um contêiner temporário | Permite aplicar o esquema e os índices também em volumes existentes. Uma falha impede a inicialização da API com a preparação incompleta. | A inicialização aguarda a transação. Usar apenas `/docker-entrypoint-initdb.d` simplificaria o Compose, mas esses scripts só executam ao inicializar o diretório de dados do PostgreSQL. |
| Gerar os CSVs na construção da imagem | A semente permite reproduzir a massa sem instalar Node.js no hospedeiro nem versionar os CSVs. | Os CSVs ocupam espaço na imagem. Alterar a semente exige reconstruí-la. Gerar os dados a cada execução repetiria o trabalho mesmo com a base preenchida. |
| Preservar qualquer base com registros | Reiniciar o ambiente mantém os dados locais. | Uma carga parcial exige intervenção explícita. Recriar a massa automaticamente garantiria as contagens esperadas pelos testes, mas apagaria dados existentes. |
| Separar a imagem de execução do estágio de testes | A API roda sem o SDK e a suíte pode ser executada sob demanda. | O perfil de testes requer uma construção adicional. Compartilhar uma única imagem com o SDK aumentaria o tamanho da imagem da API. |

## Decisões da aplicação

| Decisão | Justificativa | Alternativa e custo |
| --- | --- | --- |
| Controllers, MediatR, FluentValidation e Core independente | Seguir a arquitetura solicitada e validar filtros antes da leitura | Acesso direto do controller ao banco reduziria arquivos e acoplaria os contratos ao SQL |
| Dapper com NpgsqlDataSource compartilhado e conexão por operação | Reusar conexões e propagar cancelamento sem compartilhar estado da requisição | Abrir conexão física a cada chamada aumentaria o custo de conexão |
| Multi-Mapping do Dapper e colunas explícitas | Associar reunião e planta, PIAP e autor, plano e dono, evento e antecessor diretamente em C# | Projetar JSON no banco exigia desserializar cada objeto e serializá-lo novamente na API. O mapeamento exige manter a ordem das colunas e os limites de cada objeto |
| Agregar presença, PIAPs e ações separadamente | Evitar multiplicação de linhas das relações um para muitos | Uma junção única com DISTINCT aumentaria o volume intermediário |
| Paginar no PostgreSQL com ordem determinística | Limitar transferência e materialização por chamada | Consumidores que precisam do histórico inteiro fazem várias requisições |
| Cinco comentários mais recentes por PIAP | Seguir a referência e desempatar pela identificação | Expor todo o histórico ampliaria a resposta. Os comentários dos planos selecionados são integrais e os da reunião são paginados |
| Preservar a [regra do legado](../resources/legado/GerenciadorCrDigital.cs#L310) para planos abertos | Planos cancelados também aparecem com `concluido = false` nos CSVs | Filtrar apenas pelo booleano incluiria ações canceladas ou com status de conclusão |
| Maior ID por planta, dia e KPI para medição e meta do dashboard | O esquema não registra a hora de cada medição. O ID dá um desempate estável, sem garantir ordem cronológica | Média das leituras alteraria valores de contingência. O resumo preserva todas as medições da reunião e usa a meta de maior ID da chave |
| Usar o snapshot quando faltar leitura e a meta do cadastro quando faltar meta do período | Manter os quatro KPIs e explicitar origem SNAPSHOT | Inventar acumulado ou período de meta ocultaria lacunas. Esses campos ficam nulos quando ausentes |
| Aplicar override numérico finito e classificar pelos limites inclusivos do cadastro | Preservar real, valor original, justificativa e payload. OEE cresce com desempenho, perdas seguem sentido inverso | Sobrescrever o realizado perderia a auditoria. Override inválido mantém o realizado |
| Expor acumulado armazenado e tipo de período disponível | A base não define pesos ou fórmula de consolidação para índices diários, mensais, trimestrais e anuais | Somar percentuais ou recalcular o OEE com médias simples alteraria o indicador |
| Resumo com LEFT JOIN LATERAL e LIMIT 1 | Selecionar a meta de maior ID para cada medição usando o índice por planta, período e indicador | Uma junção direta poderia repetir medições quando há várias metas |
| QueryMultipleAsync nas cinco consultas de negócio | Ler conjuntos independentes num lote e associá-los por chave sem multiplicar linhas | Os agrupamentos ocupam memória na API. Consultar cada filho individualmente multiplicaria as chamadas |
| Repeatable Read nos lotes | Manter a mesma visão dos dados entre os SELECTs | Read Committed permite leituras divergentes. A transação exige encerramento explícito e mantém a visão até o fim da leitura |
| Dashboard com WITH e DISTINCT ON | Selecionar uma leitura e uma meta por período e indicador antes da junção. CROSS JOIN fornece os quatro indicadores mesmo quando falta leitura | Subconsultas correlacionadas repetiriam buscas por snapshot |
| CROSS JOIN LATERAL com LIMIT 5 por PIAP | Limitar os comentários no servidor com desempate por ID | Limitar em C# transferiria também o histórico descartado |
| Atualizar Npgsql de 7.0.4 para 7.0.10 | Resolver o aviso NU1903 na mesma série | Uma mudança de versão principal exigiria revisar compatibilidade |

## Custos dos índices adicionais

Os [seis índices iniciais](DECISOES.md#índices-por-caminho-de-consulta) ocupavam juntos **5.792 KiB** na base local em 20/12/2026, medidos com `pg_relation_size`. Esse valor exclui tabelas e índices do esquema original. Inserções, exclusões e alterações das chaves indexadas também exigem manutenção. Na primeira carga, criar os índices depois da importação evita atualizá-los a cada linha inserida.

| Escolha | Benefício | Alternativa e limite |
| --- | --- | --- |
| Índices simples por reunião em medições, PIAPs e planos | Atendem tanto contagens quanto consultas de detalhe com chaves pequenas. | Acrescentar `id` poderia reduzir ordenações dentro de reuniões grandes, ao custo de ampliar três índices. Um índice parcial só de planos abertos deixaria de atender o resumo completo. |
| Meta por planta, período, indicador e ID decrescente | A mesma estrutura atende a busca de uma meta no resumo e a seleção por período no dashboard. | Indexar só a planta exigiria examinar mais metas. Impor unicidade às três primeiras colunas impediria manter várias metas para a mesma chave. |
| Eventos por PIAP e ID | A chave primária do evento atende o antecessor por ID. O índice composto atende o histórico de um PIAP. | Para vários PIAPs, a ordem global por ID ainda pode exigir ordenação adicional. |
| Comentários por tipo, entidade, data e ID | Favorece a busca dos cinco mais recentes, inclusive em empates, e atende os três tipos de entidade. | Um índice parcial de PIAPs seria menor, mas não atenderia reuniões e planos. Incluir o texto aumentaria o espaço ocupado por uma coluna de tamanho variável. |

**Aplicação em bases existentes.** O uso de `CREATE INDEX IF NOT EXISTS` permite repetir o script sem recriar índices de mesmo nome. Ele não compara as definições. Uma mudança na ordem das colunas exige uma migração explícita. A criação convencional pode bloquear escritas durante a construção. A alternativa `CREATE INDEX CONCURRENTLY` exigiria uma etapa fora da transação atual de preparação.

### Índices do dashboard

O esquema fornecido já carecia de índices para planta e período. A consulta em lote da nova API também influenciou o plano. O [teste em três configurações](DECISOES.md#desempenho-do-dashboard-após-a-indexação) separou o efeito da indexação do ajuste no filtro.

| Escolha | Benefício | Custo e alternativa |
| --- | --- | --- |
| Snapshots por planta, período decrescente e ID decrescente | Atende a ordem da página e o desempate de snapshots do mesmo dia. | Acrescentou 384 KiB. Páginas profundas ainda percorrem os registros descartados por `OFFSET`. |
| Medições por planta e período | A chave curta atende a seleção de datas e ocupa 528 KiB. | A alternativa com `indicador_id` e `id DESC` ocupou 2.560 KiB sem vantagem clara na triagem da primeira página da planta 5. A chave curta deixa a ordenação das medições selecionadas para o banco. |
| Usar `ANY` com as datas da página nas leituras e metas | O plano medido restringiu as buscas às datas pedidas. A mediana global caiu mais 8,5% em relação à versão só com índices. | O PostgreSQL materializa um array limitado pelo máximo de 100 snapshots da página. A escolha do plano depende da distribuição dos dados e das estatísticas. |

Os dois índices somam 912 KiB adicionais e elevam o total dos oito índices para 6.704 KiB na base local. Mantivemos a leitura sequencial da tabela `indicador`, com quatro linhas. A meta é reduzir o custo da consulta, e uma varredura pequena pode ser a opção mais barata.

## Organização das consultas e respostas

- Separar `Interfaces` e `Entities` no Core facilita localizar contratos e modelos. Mantê-los na raiz reduziria os imports, mas misturaria as responsabilidades.
- Agrupar query, handler e validator por operação quando há várias consultas no mesmo contexto mantém os arquivos relacionados juntos. A pasta única teria um nível a menos de navegação.
- Usar `Resultado<T>` nos handlers mantém as mensagens na Application e concentra o mapeamento HTTP no `MainController`. Isso exige um tipo adicional, mas evita repetir verificações de nulo nos controllers e lançar exceções para filtros inválidos. A classe `Erros` preserva os formatos JSON.
- Dividir `Consultas` em arquivos parciais por contexto preserva o registro de DI e o acesso comum via Dapper. Os arquivos parciais compartilham os membros privados da classe. Implementações independentes isolariam melhor os contextos, com o custo de explicitar as dependências compartilhadas de execução e mapeamento.

## Nomes e dependências dos modelos de leitura

- Os sufixos `Aggregate` e `ValueObject` distinguem modelos compostos e valores auxiliares. Os nomes anteriores eram mais curtos, mas omitiam essa distinção. A classificação é local às consultas e preserva as propriedades JSON. Consumidores C# devem atualizar referências aos tipos.
- Manter `Resultado<T>` em `Application/Common` agrupa o contrato compartilhado fora das funcionalidades. Em relação à raiz da Application, exige importar o namespace específico.
- Conferir imports com IDE0005 permite detectar dependências de namespace obsoletas após refatorações. A revisão exclusivamente manual dispensaria o comando, mas facilitaria omissões.
- O sufixo `Service` distingue `IndicadoresService` da propriedade `Indicadores` do resumo. O nome anterior era mais curto e deixava essa responsabilidade implícita.

## Projeções e consultas especializadas

- Organizar os DTOs e objetos de valor no Core por contexto e por tipo. Os records privados em Infrastructure reduziam a superfície pública, mas escondiam os contratos de leitura. Os novos namespaces exigem atualizar imports dos consumidores C#.
- Separar cada resultado em um arquivo SQL C# nomeado e compor os lotes por constantes. Uma string única dificultava identificar qual trecho alimentava cada leitura. Executar comandos isolados aumentaria as chamadas ao banco. A ordem das constantes precisa acompanhar o consumo pelo GridReader.

### Interações entre as classes e o SQL

| Decisão | Justificativa | Alternativa e custo |
| --- | --- | --- |
| Mapear projeções na Infrastructure e calcular indicadores no Core | `MapearMedicao` converte datas e o JSONB de `payload`. `MedicaoValueObject` usa `IndicadoresService` para interpretar valores e calcular o semáforo no dashboard e no resumo. | Calcular em cada SQL duplicaria regras. O mapeamento em C# requer manter os aliases e tipos das colunas compatíveis com os DTOs. |
| Reutilizar `LotePiaps` e `LerPiapsAsync` no resumo | A listagem e o resumo aplicam a mesma ordenação e o mesmo limite de comentários. O parâmetro `id` restringe a leitura à reunião quando informado. | Consultas independentes permitiriam ajustar cada rota isoladamente. Com o lote compartilhado, mudanças na ordem dos resultados precisam ser verificadas nas duas rotas. |
| Associar coleções por chave com `ToLookup` | Indexar os filhos uma vez evita percorrê-los novamente para cada pai. A ausência de filhos produz uma coleção vazia. | Uma junção única pode multiplicar linhas. Os índices em memória ocupam espaço durante a montagem das respostas. |

A [medição local](DECISOES.md#rastreabilidade) registrou menor latência mediana nos oito cenários de negócio após a refatoração. O teste HTTP avalia o conjunto das mudanças e não permite atribuir o ganho a uma classe específica ou estimar a variação de memória da API.

## Custos da paginação por contexto

A [decisão de paginação](DECISOES.md) prioriza o tempo da primeira resposta e o acesso direto a páginas numeradas. O PostgreSQL ainda percorre linhas descartadas por `OFFSET` em páginas profundas. Um cursor reduziria esse custo em navegação sequencial e exigiria transportar a última chave de ordenação. Inserções ou exclusões entre chamadas podem deslocar itens. O isolamento `RepeatableRead` garante consistência somente dentro de cada chamada.

| Contexto | Benefício | Custo ou limite |
| --- | --- | --- |
| Listagens | O total filtrado permite calcular a última página, mesmo quando a página pedida está vazia | A contagem exata percorre o conjunto elegível. Buscar um item extra seria mais barato, mas só indicaria se existe próxima página |
| Reuniões | A página restringe as contagens de vínculos | As buscas por reunião dependem dos índices das chaves relacionadas |
| PIAPs | O lote evita trazer eventos e comentários de pais fora da página | Os três conjuntos repetem a seleção de IDs. Um PIAP com muitos eventos ainda pode gerar um item grande |
| Escalonamentos | O antecessor acompanha o evento e dispensa uma segunda chamada | Eventos relacionados podem aparecer novamente como itens de outra página |
| Dashboard | Paginar snapshots preserva os vínculos com os quatro KPIs | A seleção dos períodos é repetida no lote. O custo depende da quantidade de leituras desses períodos |
| Resumo | Um par de parâmetros mantém a navegação simples e preserva a soma global dos pilares | Coleções curtas se esgotam antes das demais. O cabeçalho e os totais se repetem e podem aumentar o custo em reuniões pequenas |
| Saúde | A consulta escalar mantém o contrato da sonda | Não há histórico de verificações a percorrer |

## Reutilização de KPIs no dashboard

Agrupar KPIs integralmente iguais na página reduz o volume de JSON e mantém os quatro vínculos por snapshot. Usar apenas período ou ID de medição descartaria diferenças, especialmente quando a origem é o próprio snapshot e a medição não tem ID. A comparação completa custa agrupamento no PostgreSQL e exige incluir novos campos de medição na chave se a projeção mudar.

A mudança exige migrar clientes que liam `snapshots[].kpis` para a resolução de `indices_kpis` na coleção `kpis` da página. Um KPI pode aparecer novamente em outra página para que cada requisição seja independente. Eliminar repetições entre páginas exigiria estado compartilhado ou uma consulta adicional.
