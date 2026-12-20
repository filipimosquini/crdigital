# Documentação do CR Digital

Para configurar o PostgreSQL, executar a API e rodar os testes, consulte o [guia da aplicação](../src/README.md).

## Especificação e requisitos

| Documento | Conteúdo |
| --- | --- |
| [Desafio técnico](desafio/README.md) | Escopo, ambiente de referência e critérios de entrega |
| [Casos de uso](desafio/casos-de-uso.md) | Jornadas e regras de negócio |
| [Requisitos funcionais](requisitos/funcionais.md) | Consultas RF01–RF06 e regras RN01–RN08 |
| [Requisitos não funcionais](requisitos/nao-funcionais.md) | Qualidade e entrega RNF01–RNF08 |
| [Rastreabilidade](rastreabilidade.md) | Correspondência entre requisitos, fontes e verificações |

## Implementação

A [arquitetura](arquitetura.md) descreve as camadas, os contratos e as regras de paginação. Consulte as [decisões técnicas](DECISOES.md) e os [trade-offs](tradeoffs.md) para entender as escolhas de implementação e os resultados das medições.

## Ambiente de referência

O [Docker Compose](../docker-compose.yml) inicia o PostgreSQL. Os scripts de carga para [PowerShell](../resources/scripts/carregar-dados.ps1) e [Bash](../resources/scripts/carregar-dados.sh) executam o [gerador de dados](../resources/scripts/gerar-dados.js), aplicam o [esquema SQL](../resources/sql/schema.sql) e importam 14 CSVs gerados localmente em `resources/sql/dados/`.

**Use uma base descartável.** A carga esvazia as tabelas antes de importar os dados. A [aplicação legada](../resources/legado/README.md) usa essa mesma base para comparação.
