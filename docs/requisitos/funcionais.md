# Requisitos funcionais — CR Digital

## Escopo
Backend de consulta para gestão de rotinas industriais. As respostas devem ser estruturadas em JSON.

| ID | Endpoint | Requisitos |
|---|---|---|
| RF01 | `GET /health` | Verificar a disponibilidade do serviço e a conexão com o banco. Retornar HTTP 200 com status operacional e identificador do componente quando disponível. |
| RF02 | `GET /api/reunioes` | Listar reuniões com filtros opcionais por planta (`plantaId`) e nível (`nivel`, N1 a N5). Apresentar data, dia da semana, início, fim, status, cronômetro e resumo de presença, PIAPS e planos de ação em aberto. |
| RF03 | `GET /api/dashboard/{plantaId}` | Consultar snapshots da planta, com Delay, Speed Loss, Waste e OEE, período, realizado, acumulado, meta, override, semáforo e metadados de apuração. |
| RF04 | `GET /api/piaps` | Listar anomalias com autor, problema, impacto, ação imediata, marcadores Top 3, Go & See e suporte solicitado, status, escalonamentos e comentários recentes. |
| RF05 | `GET /api/escalonamentos` | Listar eventos com nível de origem, destino, justificativa, resumo do PIAP e vínculo com o escalonamento anterior (`campo_escalonado_id`). |
| RF06 | `GET /api/reunioes/{id}/resumo` | Apresentar dados da reunião e da planta, síntese textual, participantes e presença, pilares ordenados com tempo e observações, indicadores com realizado, acumulado, override, meta e semáforo, planos de ação com responsável e comentários, PIAPS, escalonamentos e comentários da reunião. Retornar HTTP 404 com mensagem descritiva se a reunião não existir. |

## Regras de negócio aplicáveis às consultas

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

## Fontes
- README.md — seções 3 e 4.
- docs/desafio/casos-de-uso.md — seções 2 e 3.
