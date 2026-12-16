using System;
using System.Collections.Generic;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using Desktop.Models;
using Microsoft.Data.SqlClient;

namespace Desktop.Data;

public sealed class UserRepository(string connectionString)
{
    private readonly string _connectionString = !string.IsNullOrWhiteSpace(connectionString)
        ? connectionString
        : throw new ArgumentException("La cadena de conexion no puede estar vacia.", nameof(connectionString));

    public async Task<UserAuth?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cts.CancelAfter(TimeSpan.FromSeconds(15));

        const string sql = """
                           SELECT TOP (1)
                               Id_Usuario,
                               Correo,
                               Usuario,
                               PasswordHash,
                               Administrador,
                               Suspendido
                           FROM dbo.Usuarios
                           WHERE Correo = @Correo;
                           """;

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cts.Token);

        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@Correo", SqlDbType.NVarChar, 128).Value = email.Trim();

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cts.Token);
        if (!await reader.ReadAsync(cts.Token))
            return null;

        return new UserAuth(
            IdUsuario: reader.GetInt32(0),
            Email: reader.GetString(1),
            Username: reader.GetString(2),
            PasswordHash: reader.GetString(3),
            IsAdmin: reader.GetBoolean(4),
            IsSuspended: reader.GetBoolean(5)
        );
    }

    public async Task<int> CreateAsync(User user, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(user);

        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cts.CancelAfter(TimeSpan.FromSeconds(15));

        const string sql = """
                           INSERT INTO dbo.Usuarios
                               (Correo, PasswordHash, Usuario, Administrador, Suspendido)
                           OUTPUT INSERTED.Id_Usuario
                           VALUES
                               (@Correo, @PasswordHash, @Usuario, @Administrador, @Suspendido);
                           """;

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cts.Token);

        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@Correo", SqlDbType.NVarChar, 128).Value = user.Correo.Trim();
        command.Parameters.Add("@PasswordHash", SqlDbType.VarChar, 256).Value = user.PasswordHash;
        command.Parameters.Add("@Usuario", SqlDbType.NVarChar, 50).Value = user.Usuario.Trim();
        command.Parameters.Add("@Administrador", SqlDbType.Bit).Value = user.Administrador;
        command.Parameters.Add("@Suspendido", SqlDbType.Bit).Value = user.Suspendido;

        object? result = await command.ExecuteScalarAsync(cts.Token);
        return Convert.ToInt32(result);
    }

    public async Task<List<User>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cts.CancelAfter(TimeSpan.FromSeconds(15));

        const string sql = """
                           SELECT
                               Id_Usuario,
                               Correo,
                               Usuario,
                               Administrador,
                               Suspendido,
                               Fecha_Creacion
                           FROM dbo.Usuarios
                           ORDER BY Id_Usuario ASC;
                           """;

        List<User> users = [];
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cts.Token);

        await using var command = new SqlCommand(sql, connection);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cts.Token);

        while (await reader.ReadAsync(cts.Token))
        {
            users.Add(new User
            {
                Id_Usuario = reader.GetInt32(0),
                Correo = reader.GetString(1),
                Usuario = reader.GetString(2),
                Administrador = reader.GetBoolean(3),
                Suspendido = reader.GetBoolean(4),
                Fecha_Creacion = reader.GetDateTime(5)
            });
        }

        return users;
    }
}