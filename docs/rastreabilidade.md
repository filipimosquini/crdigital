# CR Digital — Guia de rastreabilidade

Antes de implementar ou revisar uma funcionalidade, releia todos os arquivos Markdown de docs, inclusive os adicionados posteriormente. Confira também resources/legado/README.md. Os caminhos partem da raiz do repositório.

Este guia reúne os requisitos para revisão. As fontes integrais continuam aplicáveis. Ao alterar uma fonte, confira os trechos transcritos abaixo e registre divergências antes de decidir como resolvê-las.

Neste guia, README.md e casos-de-uso.md identificam o [enunciado](desafio/README.md) e os [casos de uso](desafio/casos-de-uso.md). Consulte as [decisões técnicas](DECISOES.md) e os [trade-offs](tradeoffs.md).

## Como verificar cada entrega

1. Identifique os RF, RN e RNF relevantes. Confira os campos da resposta em casos-de-uso.md §3 e no contrato de referência em resources/legado/Program.cs.
2. Confronte as consultas com resources/sql/schema.sql e os CSVs. Verifique se agregações preservam contagens quando há vários participantes, comentários e planos.
3. Registre o teste, o resultado observado e eventuais lacunas para cada requisito afetado. Os itens abaixo descrevem o comportamento esperado, sem afirmar que já foi implementado.

## Contratos e regras

Fonte dos requisitos abaixo em [requisitos funcionais](requisitos/funcionais.md).


### Escopo
Backend de consulta para gestão de rotinas industriais. As respostas devem ser estruturadas em JSON.

| ID | Endpoint | Requisitos |
|---|---|---|
| RF01 | `GET /health` | Verificar a disponibilidade do serviço e a conexão com o banco. Retornar HTTP 200 com status operacional e identificador do componente quando disponível. |
| RF02 | `GET /api/reunioes` | Listar reuniões com filtros opcionais por planta (`plantaId`) e nível (`nivel`, N1 a N5). Apresentar data, dia da semana, início, fim, status, cronômetro e resumo de presença, PIAPS e planos de ação em aberto. |
| RF03 | `GET /api/dashboard/{plantaId}` | Consultar snapshots da planta, com Delay, Speed Loss, Waste e OEE, período, realizado, acumulado, meta, override, semáforo e metadados de apuração. |
| RF04 | `GET /api/piaps` | Listar anomalias com autor, problema, impacto, ação imediata, marcadores Top 3, Go & See e suporte solicitado, status, escalonamentos e comentários recentes. |
| RF05 | `GET /api/escalonamentos` | Listar eventos com nível de origem, destino, justificativa, resumo do PIAP e vínculo com o escalonamento anterior (`campo_escalonado_id`). |
| RF06 | `GET /api/reunioes/{id}/resumo` | Apresentar dados da reunião e da planta, síntese textual, participantes e presença, pilares ordenados com tempo e observações, indicadores com realizado, acumulado, override, meta e semáforo, planos de ação com responsável e comentários, PIAPS, escalonamentos e comentários da reunião. Retornar HTTP 404 com mensagem descritiva se a reunião não existir. |

### Regras de negócio aplicáveis às consultas

| ID | Regra |
|---|---|
| RN01 | Cada reunião está associada a uma planta e a um nível de governança N1 a N5. |
| RN02 | A presença é registrada por participante, considerando seu papel na reunião. |
| RN03 | Os pilares têm ordem definida e tempo registrado em segundos. |
| RN04 | Os indicadores possuem metas e faixas de tolerância verde, amarela e vermelha. Verde representa condição adequada, amarelo alerta e vermelho violação da meta, exigindo tratativa e plano de ação. |
| RN05 | Os indicadores possuem valores realizados e acumulados temporais. Overrides de contingência devem preservar o valor original e a justificativa. |
| RN06 | PIAPS representam problema, impacto e ação imediata, com marcadores de prioridade e acompanhamento do status. |
| RN07 | Escalonamentos devem preservar a rastreabilidade do problema original por meio do vínculo encadeado entre eventos. |
| RN08 | Os planos de ação possuem responsável nominal, prazo, descrição, vínculo com a reunião, status e semáforo de cumprimento de prazo. |

As jornadas de cadastro, alteração, cronometragem em tempo real, notificações e reprocessamento histórico são descritas no domínio, mas não possuem rotas de escrita exigidas no escopo de consulta.

### Fontes
- README.md — seções 3 e 4.
- docs/desafio/casos-de-uso.md — seções 2 e 3.

## Jornadas a considerar nas consultas

Consulte casos-de-uso.md §§1–2 para o contexto completo. Preserve as informações das jornadas sem criar operações de escrita.

| Fonte | Verificação sugerida |
| --- | --- |
| §1 e §2.1 | Teste N1 a N5, planta e nível separados e combinados. Confira frequência, papéis, duração total, ordem dos pilares, observações e síntese. |
| §2.2 | Confira as faixas de tolerância por KPI, acumulados diários, mensais, trimestrais e anuais, apuração retroativa e impacto entre níveis. Para overrides, verifique `indicador_valor.payload`, que pode conter justificativa e valor original. |
| §2.3 | Diferencie Top 3, Go & See e suporte solicitado. Confira o status, o autor e os comentários recentes. |
| §2.4 | Siga a cadeia até o PIAP de origem. Considere prazo vencido, necessidade de aprovação e reincidência. A notificação de encerramento pertence à jornada de domínio. |
| §2.5 | Confira responsável único, vínculo com a reunião, prazo, status e semáforo. Não presuma uma chave de PIAP em plano_acao sem confirmar a relação no esquema. |

## Qualidade e entrega

Fonte dos requisitos abaixo em [requisitos não funcionais](requisitos/nao-funcionais.md).


| ID | Categoria | Requisito | Fonte |
|---|---|---|---|
| RNF01 | Performance | Executar consultas e agregações de forma eficiente, mitigando tempos de resposta elevados. | README.md §4; casos-de-uso.md §4 |
| RNF02 | Escalabilidade | Suportar de forma escalável a volumetria histórica da base disponibilizada. | README.md §4; casos-de-uso.md §4 |
| RNF03 | Consistência | Manter tempos de resposta consistentes. | casos-de-uso.md §4 |
| RNF04 | Eficiência de recursos | Reduzir o consumo de recursos e a sobrecarga do PostgreSQL, eliminando varreduras redundantes e processamentos repetitivos desnecessários. | README.md §4; casos-de-uso.md §4 |
| RNF05 | Testabilidade | Implementar testes unitários automatizados para as regras de negócio centrais e o tratamento de erros. | README.md §4 |
| RNF06 | Documentação | Documentar decisões técnicas, estratégias de otimização e trade-offs em DECISOES.md ou seção dedicada do README. | README.md §4 |
| RNF07 | Reprodutibilidade | Fornecer instruções claras para compilação, execução da aplicação e execução dos testes. | README.md §4 |
| RNF08 | Tecnologia | Utilizar .NET 10 LTS (C#), conforme a stack escolhida, com o PostgreSQL 16 fornecido. | README.md §§1 e 4 |

### Observações
- Testes de integração são recomendados, mas não obrigatórios.
- Frontend é opcional para candidatos com foco em backend.
- Os documentos não estabelecem metas numéricas de latência, throughput, concorrência, consumo de recursos ou cobertura de testes. Não são definidos limites adicionais neste documento.

### Fontes
- README.md — seções 1 e 4.
- docs/desafio/casos-de-uso.md — seção 4.

## Arquitetura e ambiente

- Consulte [arquitetura](arquitetura.md) §§1–6 e src/AGENTS.md para os limites dos projetos, registros de dependências e convenções. Use CRDigital.Infrastructure conforme correção do responsável. As versões de MediatR, FluentValidation e Dapper devem ser compatíveis com .NET 10.
- Siga [arquitetura](arquitetura.md) §§7–9 e README.md §4. Consulte o responsável antes de decisões complexas. Registre decisão, justificativa e trade-offs em tradeoffs.md. Documente também escolhas e otimizações em DECISOES.md ou em seção do README. Inclua comandos reproduzíveis de compilação, execução e testes.
- Execute os exemplos do README.md §§1–3 a partir da raiz do repositório. Use Docker Compose com apenas pgr-postgres. Os scripts carregar-dados.ps1 e carregar-dados.sh apagam os registros existentes antes de importar os 14 CSVs. Node.js 20+ só é necessário para regenerar os dados. O legado usa .NET 8 na porta 3300.
- Compare resultados com a mesma massa sintética. Confira o custo das consultas com as 20 mil reuniões e 120 mil vínculos de pilares fornecidos. Os limites internos do legado não estabelecem requisitos de paginação.
