FROM node:22-alpine AS dados
WORKDIR /resources
COPY resources/scripts/gerar-dados.js scripts/
ARG SEED=20261130
RUN node scripts/gerar-dados.js "$SEED"

FROM postgres:16-alpine
WORKDIR /carga
COPY --from=dados /resources/sql/dados/ dados/
COPY resources/sql/schema.sql resources/sql/preparar-banco.sql src/CRDigital.Infrastructure/indices.sql ./
USER postgres
ENTRYPOINT ["psql", "-X", "--no-password", "--set=ON_ERROR_STOP=1", "--single-transaction", "--file=preparar-banco.sql"]
