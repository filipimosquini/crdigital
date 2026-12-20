-- O psql executa todo o arquivo em uma transação. Serializa preparações concorrentes.
SELECT pg_advisory_xact_lock(20261130);
\i schema.sql

-- Uma base que já contém dados nunca recebe a massa de demonstração.
SELECT NOT EXISTS (
    SELECT 1 FROM planta
    UNION ALL SELECT 1 FROM pessoa
    UNION ALL SELECT 1 FROM pilar
    UNION ALL SELECT 1 FROM indicador
    UNION ALL SELECT 1 FROM reuniao
    UNION ALL SELECT 1 FROM reuniao_usuario
    UNION ALL SELECT 1 FROM reuniao_pilar
    UNION ALL SELECT 1 FROM indicador_valor
    UNION ALL SELECT 1 FROM meta_indicador
    UNION ALL SELECT 1 FROM dashboard_snapshot
    UNION ALL SELECT 1 FROM plano_acao
    UNION ALL SELECT 1 FROM piap
    UNION ALL SELECT 1 FROM escalonamento
    UNION ALL SELECT 1 FROM comentario
) AS carregar
\gset

\if :carregar
\echo Importando os dados do desafio...
\copy planta (id,nome,codigo,ativa) FROM 'dados/planta.csv' WITH (FORMAT csv, HEADER MATCH, NULL '')
\copy pessoa (id,nome,email,cargo,planta_id) FROM 'dados/pessoa.csv' WITH (FORMAT csv, HEADER MATCH, NULL '')
\copy pilar (id,descricao,ordem) FROM 'dados/pilar.csv' WITH (FORMAT csv, HEADER MATCH, NULL '')
\copy indicador (id,nome,unidade,meta,limite_verde,limite_amarelo) FROM 'dados/indicador.csv' WITH (FORMAT csv, HEADER MATCH, NULL '')
\copy reuniao (id,planta_id,nivel,data_reuniao,dia_semana,inicio,fim,status,campo_timer_segundos,resumo_texto) FROM 'dados/reuniao.csv' WITH (FORMAT csv, HEADER MATCH, NULL '')
\copy reuniao_usuario (reuniao_id,pessoa_id,presente,papel) FROM 'dados/reuniao_usuario.csv' WITH (FORMAT csv, HEADER MATCH, NULL '')
\copy reuniao_pilar (reuniao_id,pilar_id,timer_segundos,observacao) FROM 'dados/reuniao_pilar.csv' WITH (FORMAT csv, HEADER MATCH, NULL '')
\copy indicador_valor (id,planta_id,reuniao_id,indicador_id,periodo,real,acumulado,override_valor,origem,payload) FROM 'dados/indicador_valor.csv' WITH (FORMAT csv, HEADER MATCH, NULL '')
\copy meta_indicador (id,planta_id,indicador_id,periodo,valor,tipo_periodo) FROM 'dados/meta_indicador.csv' WITH (FORMAT csv, HEADER MATCH, NULL '')
\copy dashboard_snapshot (id,planta_id,periodo,delay,speed_loss,waste,oee,kpi_json,recalculado) FROM 'dados/dashboard_snapshot.csv' WITH (FORMAT csv, HEADER MATCH, NULL '')
\copy plano_acao (id,reuniao_id,planta_id,dono_id,descricao,prazo,status,semaforo,concluido) FROM 'dados/plano_acao.csv' WITH (FORMAT csv, HEADER MATCH, NULL '')
\copy piap (id,planta_id,reuniao_id,criado_por,problema,impacto,acao_imediata,top3,go_and_see,suporte_solicitado,status,criado_em) FROM 'dados/piap.csv' WITH (FORMAT csv, HEADER MATCH, NULL '')
\copy escalonamento (id,piap_id,nivel_origem,nivel_destino,campo_escalonado_id,motivo,criado_em) FROM 'dados/escalonamento.csv' WITH (FORMAT csv, HEADER MATCH, NULL '')
\copy comentario (id,entidade_tipo,entidade_id,pessoa_id,texto,criado_em) FROM 'dados/comentario.csv' WITH (FORMAT csv, HEADER MATCH, NULL '')
\else
\echo Dados existentes preservados.
\endif

\i indices.sql
