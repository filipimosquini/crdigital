CREATE INDEX IF NOT EXISTS ix_indicador_valor_reuniao ON indicador_valor (reuniao_id);
CREATE INDEX IF NOT EXISTS ix_meta_periodo ON meta_indicador (planta_id, periodo, indicador_id, id DESC);
CREATE INDEX IF NOT EXISTS ix_piap_reuniao ON piap (reuniao_id);
CREATE INDEX IF NOT EXISTS ix_plano_reuniao ON plano_acao (reuniao_id);
CREATE INDEX IF NOT EXISTS ix_escalonamento_piap ON escalonamento (piap_id, id);
CREATE INDEX IF NOT EXISTS ix_comentario_entidade ON comentario (entidade_tipo, entidade_id, criado_em DESC, id DESC);

-- Dashboard: ordem da página e medições dos períodos selecionados.
CREATE INDEX IF NOT EXISTS ix_snapshot_planta_periodo ON dashboard_snapshot (planta_id, periodo DESC, id DESC);
CREATE INDEX IF NOT EXISTS ix_valor_planta_periodo ON indicador_valor (planta_id, periodo);
