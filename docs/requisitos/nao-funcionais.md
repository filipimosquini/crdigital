# Requisitos não funcionais — CR Digital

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

## Observações
- Testes de integração são recomendados, mas não obrigatórios.
- Frontend é opcional para candidatos com foco em backend.
- Os documentos não estabelecem metas numéricas de latência, throughput, concorrência, consumo de recursos ou cobertura de testes. Não são definidos limites adicionais neste documento.

## Fontes
- README.md — seções 1 e 4.
- docs/desafio/casos-de-uso.md — seção 4.
