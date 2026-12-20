using CRDigital.Core.Entities.Saude.ValueObjects;
using Dapper;

namespace CRDigital.Infrastructure;

public partial class Consultas
{
    public async Task<SaudeValueObject> VerificarSaudeAsync(CancellationToken ct)
    {
        await using var connection = await source.OpenConnectionAsync(ct);
        await connection.ExecuteScalarAsync<int>(new CommandDefinition(VerificarConexao.Sql, cancellationToken: ct));
        return new SaudeValueObject("ok");
    }
}
