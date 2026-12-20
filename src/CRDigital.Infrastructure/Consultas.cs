using System.Data;
using CRDigital.Core.Entities.Compartilhado.ValueObjects;
using CRDigital.Core.Interfaces;
using Dapper;
using Npgsql;

namespace CRDigital.Infrastructure;

public partial class Consultas(NpgsqlDataSource source) : IConsultas
{
    private Task<ListaValueObject<T>> LerPaginaAsync<T>(string sql, object parametros,
        PaginacaoValueObject paginacao, Func<SqlMapper.GridReader, Task<T[]>> lerItens, CancellationToken ct)
    {
        return LerConjuntosAsync(sql, parametros, async conjuntos =>
        {
            var total = await conjuntos.ReadSingleAsync<int>();
            var itens = await lerItens(conjuntos);
            return new ListaValueObject<T>(itens, total, paginacao.Pagina, paginacao.TamanhoPagina);
        }, ct);
    }

    private async Task<T> LerConjuntosAsync<T>(string sql, object? parametros,
        Func<SqlMapper.GridReader, Task<T>> mapear, CancellationToken ct)
    {
        await using var connection = await source.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(IsolationLevel.RepeatableRead, ct);
        var command = new CommandDefinition(sql, parametros, transaction, cancellationToken: ct);
        T resultado;
        using (var conjuntos = await connection.QueryMultipleAsync(command))
        {
            resultado = await mapear(conjuntos);
        }

        await transaction.CommitAsync(ct);
        return resultado;
    }
}
