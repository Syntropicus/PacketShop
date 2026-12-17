using System.Data;
using Microsoft.Data.SqlClient;
using SoapService.Contracts;

namespace SoapService.Data;

public sealed class FruitRepository(string connectionString)
{
    private readonly string _connectionString = !string.IsNullOrWhiteSpace(connectionString)
        ? connectionString
        : throw new ArgumentException("La cadena de conexion no puede estar vacia.", nameof(connectionString));

    public async Task<List<FruitDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cts.CancelAfter(TimeSpan.FromSeconds(15));

        const string sql = """
                           SELECT
                               Id_Fruta,
                               Nombre_Fruta,
                               Existencias,
                               Precio_Caja,
                               Suspendido
                           FROM dbo.Frutas
                           ORDER BY Nombre_Fruta ASC, Id_Fruta ASC;
                           """;

        List<FruitDto> fruits = [];
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cts.Token);

        await using var command = new SqlCommand(sql, connection);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cts.Token);

        while (await reader.ReadAsync(cts.Token))
        {
            fruits.Add(new FruitDto
            {
                IdFruta = reader.GetInt32(0),
                NombreFruta = reader.GetString(1),
                Existencias = reader.GetInt32(2),
                PrecioCaja = reader.GetDecimal(3),
                IsSuspended = reader.GetBoolean(4)
            });
        }

        return fruits;
    }

    public async Task<FruitDto?> GetByIdAsync(int fruitId, SqlConnection connection, SqlTransaction transaction, CancellationToken cancellationToken)
    {
        const string sql = """
                           SELECT TOP (1)
                               Id_Fruta,
                               Nombre_Fruta,
                               Existencias,
                               Precio_Caja,
                               Suspendido
                           FROM dbo.Frutas
                           WHERE Id_Fruta = @Id_Fruta;
                           """;

        await using var command = new SqlCommand(sql, connection, transaction);
        command.Parameters.Add("@Id_Fruta", SqlDbType.Int).Value = fruitId;

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
            return null;

        return new FruitDto
        {
            IdFruta = reader.GetInt32(0),
            NombreFruta = reader.GetString(1),
            Existencias = reader.GetInt32(2),
            PrecioCaja = reader.GetDecimal(3),
            IsSuspended = reader.GetBoolean(4)
        };
    }

    public async Task<bool> AdjustStockAsync(
        int fruitId,
        int deltaExistencias,
        SqlConnection connection,
        SqlTransaction transaction,
        CancellationToken cancellationToken)
    {
        const string sql = """
                           UPDATE dbo.Frutas
                           SET Existencias = Existencias + @Delta
                           WHERE Id_Fruta = @Id_Fruta
                             AND (Existencias + @Delta) >= 0;
                           """;

        await using var command = new SqlCommand(sql, connection, transaction);
        command.Parameters.Add("@Id_Fruta", SqlDbType.Int).Value = fruitId;
        command.Parameters.Add("@Delta", SqlDbType.Int).Value = deltaExistencias;

        int rows = await command.ExecuteNonQueryAsync(cancellationToken);
        return rows > 0;
    }
    
    public async Task<int> CreateAsync(
        string nombreFruta,
        decimal precioCaja,
        int existenciasIniciales,
        CancellationToken cancellationToken = default)
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cts.CancelAfter(TimeSpan.FromSeconds(15));

        const string sql = """
                           INSERT INTO dbo.Frutas
                               (Nombre_Fruta, Existencias, Precio_Caja, Suspendido)
                           OUTPUT INSERTED.Id_Fruta
                           VALUES
                               (@Nombre_Fruta, @Existencias, @Precio_Caja, 0);
                           """;

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cts.Token);

        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@Nombre_Fruta", SqlDbType.NVarChar, 64).Value = nombreFruta.Trim();
        command.Parameters.Add("@Existencias", SqlDbType.Int).Value = existenciasIniciales;
        command.Parameters.Add("@Precio_Caja", SqlDbType.Decimal, 10).Value = decimal.Round(precioCaja, 2);

        object? result = await command.ExecuteScalarAsync(cts.Token);
        return Convert.ToInt32(result);
    }
    
    public async Task<bool> UpdatePriceAsync(
        int fruitId,
        decimal newPrecioCaja,
        CancellationToken cancellationToken = default)
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cts.CancelAfter(TimeSpan.FromSeconds(15));

        const string sql = """
                           UPDATE dbo.Frutas
                           SET Precio_Caja = @Precio_Caja
                           WHERE Id_Fruta = @Id_Fruta;
                           """;

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cts.Token);

        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@Id_Fruta", SqlDbType.Int).Value = fruitId;
        command.Parameters.Add("@Precio_Caja", SqlDbType.Decimal, 10).Value = decimal.Round(newPrecioCaja, 2);

        int rows = await command.ExecuteNonQueryAsync(cts.Token);
        return rows > 0;
    }

    public async Task<bool> SetSuspendedAsync(
        int fruitId,
        bool isSuspended,
        CancellationToken cancellationToken = default)
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cts.CancelAfter(TimeSpan.FromSeconds(15));

        const string sql = """
                           UPDATE dbo.Frutas
                           SET Suspendido = @Suspendido
                           WHERE Id_Fruta = @Id_Fruta;
                           """;

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cts.Token);

        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@Id_Fruta", SqlDbType.Int).Value = fruitId;
        command.Parameters.Add("@Suspendido", SqlDbType.Bit).Value = isSuspended;

        int rows = await command.ExecuteNonQueryAsync(cts.Token);
        return rows > 0;
    }
}