using System.Data;
using Microsoft.Data.SqlClient;
using SoapService.Contracts;

namespace SoapService.Data;

public sealed class TransactionRepository(string connectionString, FruitRepository fruitRepository)
{
    private readonly string _connectionString = !string.IsNullOrWhiteSpace(connectionString)
        ? connectionString
        : throw new ArgumentException("La cadena de conexion no puede estar vacia.", nameof(connectionString));

    private readonly FruitRepository _fruitRepository = fruitRepository
        ?? throw new ArgumentNullException(nameof(fruitRepository));

    public async Task<List<TransactionDto>> GetTransactionsAsync(
        int? filterByUserId,
        CancellationToken cancellationToken = default)
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cts.CancelAfter(TimeSpan.FromSeconds(15));

        string sql = """
                     SELECT
                         t.Id_Transaccion,
                         t.Id_Usuario,
                         u.Usuario,
                         u.Correo,
                         u.Administrador,
                         t.Tipo_Movimiento,
                         t.Fecha_Hora,
                         t.Nota,
                         d.Id_Detalle,
                         d.Id_Fruta,
                         f.Nombre_Fruta,
                         d.Cantidad_Paquetes,
                         d.Precio_Unitario,
                         d.Subtotal
                     FROM dbo.Transacciones t
                     INNER JOIN dbo.Usuarios u ON u.Id_Usuario = t.Id_Usuario
                     LEFT JOIN dbo.Detalle_Transacciones d ON d.Id_Transaccion = t.Id_Transaccion
                     LEFT JOIN dbo.Frutas f ON f.Id_Fruta = d.Id_Fruta
                     """;

        if (filterByUserId.HasValue)
            sql += " WHERE t.Id_Usuario = @Id_Usuario";

        sql += " ORDER BY t.Fecha_Hora DESC, t.Id_Transaccion DESC, d.Id_Detalle ASC;";

        Dictionary<int, TransactionDto> grouped = new();
        HashSet<int> refundedOriginalIds = new();

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cts.Token);

        await using var command = new SqlCommand(sql, connection);
        if (filterByUserId.HasValue)
            command.Parameters.Add("@Id_Usuario", SqlDbType.Int).Value = filterByUserId.Value;

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cts.Token);
        while (await reader.ReadAsync(cts.Token))
        {
            int txId = reader.GetInt32(0);
            string tipo = reader.GetString(5);
            string? nota = reader.IsDBNull(7) ? null : reader.GetString(7);

            if (string.Equals(tipo, "REEMBOLSADO", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(nota))
            {
                int? parsedRef = TryExtractRefundedTxId(nota);
                if (parsedRef.HasValue)
                    refundedOriginalIds.Add(parsedRef.Value);
            }

            if (!grouped.TryGetValue(txId, out TransactionDto? tx))
            {
                tx = new TransactionDto
                {
                    IdTransaccion = txId,
                    IdUsuario = reader.GetInt32(1),
                    Username = reader.GetString(2),
                    Email = reader.GetString(3),
                    IsUserAdmin = reader.GetBoolean(4),
                    TipoMovimiento = tipo,
                    FechaHora = reader.GetDateTime(6),
                    Nota = nota,
                    Detalles = []
                };
                grouped[txId] = tx;
            }

            if (!reader.IsDBNull(8))
            {
                tx.Detalles.Add(new TransactionDetailDto
                {
                    IdDetalle = reader.GetInt32(8),
                    IdTransaccion = txId,
                    IdFruta = reader.GetInt32(9),
                    NombreFruta = reader.GetString(10),
                    CantidadPaquetes = reader.GetInt32(11),
                    PrecioUnitario = reader.GetDecimal(12),
                    Subtotal = reader.GetDecimal(13)
                });
            }
        }

        foreach (TransactionDto tx in grouped.Values)
        {
            tx.Total = tx.Detalles.Sum(d => d.Subtotal);
            tx.AlreadyRefunded = refundedOriginalIds.Contains(tx.IdTransaccion);
        }

        return grouped.Values
            .OrderByDescending(t => t.FechaHora)
            .ThenByDescending(t => t.IdTransaccion)
            .ToList();
    }

    public async Task<TransactionActionResult> ExecuteOperationAsync(
        int requesterUserId,
        bool requesterIsAdmin,
        string tipoMovimiento,
        string? note,
        List<TransactionItemInput> items,
        CancellationToken cancellationToken = default)
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cts.CancelAfter(TimeSpan.FromSeconds(15));

        string tipo = tipoMovimiento.Trim().ToUpperInvariant();
        if (tipo is not ("COMPRADO" or "VENDIDO" or "MERMADO"))
        {
            return new TransactionActionResult
            {
                Success = false,
                Message = "Tipo de movimiento no valido para operacion directa."
            };
        }

        if (tipo == "COMPRADO" && !requesterIsAdmin)
        {
            return new TransactionActionResult
            {
                Success = false,
                Message = "Solo un administrador puede registrar compras de surtidor."
            };
        }

        if (items.Count == 0)
        {
            return new TransactionActionResult
            {
                Success = false,
                Message = "Debes indicar al menos un paquete con cantidad mayor a cero."
            };
        }

        // Consolidar por IdFruta para respetar UQ_Detalle_Transaccion_Fruta (Id_Transaccion, Id_Fruta)
        List<TransactionItemInput> consolidated = items
            .GroupBy(i => i.IdFruta)
            .Select(g => new TransactionItemInput
            {
                IdFruta = g.Key,
                CantidadPaquetes = g.Sum(x => x.CantidadPaquetes),
                PrecioCompraUnitario = g.Last().PrecioCompraUnitario
            })
            .ToList();

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cts.Token);

        await using SqlTransaction sqlTx = (SqlTransaction)await connection.BeginTransactionAsync(cts.Token);
        try
        {
            List<(FruitDto Fruit, int Cantidad, decimal PrecioUnitario)> resolvedLines = [];

            foreach (TransactionItemInput item in consolidated)
            {
                if (item.CantidadPaquetes <= 0)
                {
                    await sqlTx.RollbackAsync(cts.Token);
                    return new TransactionActionResult
                    {
                        Success = false,
                        Message = "La cantidad de paquetes debe ser mayor a cero."
                    };
                }

                FruitDto? fruit = await _fruitRepository.GetByIdAsync(item.IdFruta, connection, sqlTx, cts.Token);
                if (fruit is null)
                {
                    await sqlTx.RollbackAsync(cts.Token);
                    return new TransactionActionResult
                    {
                        Success = false,
                        Message = $"La fruta con ID {item.IdFruta} no existe."
                    };
                }

                decimal unitPrice;
                int stockDelta;

                if (tipo == "COMPRADO")
                {
                    if (fruit.IsSuspended)
                    {
                        await sqlTx.RollbackAsync(cts.Token);
                        return new TransactionActionResult
                        {
                            Success = false,
                            Message = $"'{fruit.NombreFruta}' está inhabilitada/descontinuada y no tiene surtidor activo para comprar."
                        };
                    }

                    if (item.PrecioCompraUnitario < 0)
                    {
                        await sqlTx.RollbackAsync(cts.Token);
                        return new TransactionActionResult
                        {
                            Success = false,
                            Message = $"El precio de compra para '{fruit.NombreFruta}' no puede ser negativo."
                        };
                    }

                    unitPrice = decimal.Round(item.PrecioCompraUnitario, 2);
                    stockDelta = item.CantidadPaquetes;
                }
                else if (tipo == "VENDIDO")
                {
                    if (fruit.Existencias < item.CantidadPaquetes)
                    {
                        await sqlTx.RollbackAsync(cts.Token);
                        return new TransactionActionResult
                        {
                            Success = false,
                            Message = $"Existencias insuficientes de '{fruit.NombreFruta}' (disponibles: {fruit.Existencias})."
                        };
                    }

                    unitPrice = fruit.PrecioCaja;
                    stockDelta = -item.CantidadPaquetes;
                }
                else // MERMADO
                {
                    if (fruit.Existencias < item.CantidadPaquetes)
                    {
                        await sqlTx.RollbackAsync(cts.Token);
                        return new TransactionActionResult
                        {
                            Success = false,
                            Message = $"No puedes mermar más paquetes de '{fruit.NombreFruta}' que las existencias actuales ({fruit.Existencias})."
                        };
                    }

                    unitPrice = fruit.PrecioCaja;
                    stockDelta = -item.CantidadPaquetes;
                }

                bool stockUpdated = await _fruitRepository.AdjustStockAsync(
                    fruit.IdFruta,
                    stockDelta,
                    connection,
                    sqlTx,
                    cts.Token);

                if (!stockUpdated)
                {
                    await sqlTx.RollbackAsync(cts.Token);
                    return new TransactionActionResult
                    {
                        Success = false,
                        Message = $"No se pudo actualizar el stock de '{fruit.NombreFruta}'."
                    };
                }

                resolvedLines.Add((fruit, item.CantidadPaquetes, unitPrice));
            }

            int txId = await InsertTransactionHeaderAsync(
                requesterUserId,
                tipo,
                string.IsNullOrWhiteSpace(note) ? null : note.Trim(),
                connection,
                sqlTx,
                cts.Token);

            foreach (var line in resolvedLines)
            {
                await InsertDetailAsync(
                    txId,
                    line.Fruit.IdFruta,
                    line.Cantidad,
                    line.PrecioUnitario,
                    connection,
                    sqlTx,
                    cts.Token);
            }

            await sqlTx.CommitAsync(cts.Token);

            return new TransactionActionResult
            {
                Success = true,
                Message = $"Operación {tipo} registrada correctamente.",
                TransactionId = txId
            };
        }
        catch (SqlException ex)
        {
            await sqlTx.RollbackAsync(cts.Token);
            return new TransactionActionResult
            {
                Success = false,
                Message = $"Error de base de datos al registrar {tipo}: {ex.Message}"
            };
        }
    }

    public async Task<TransactionActionResult> RefundCompleteTransactionAsync(
        int requesterUserId,
        bool requesterIsAdmin,
        int originalTransactionId,
        string? note,
        CancellationToken cancellationToken = default)
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cts.CancelAfter(TimeSpan.FromSeconds(15));

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cts.Token);

        await using SqlTransaction sqlTx = (SqlTransaction)await connection.BeginTransactionAsync(cts.Token);
        try
        {
            const string selectHeaderSql = """
                                           SELECT TOP (1)
                                               Id_Transaccion,
                                               Id_Usuario,
                                               Tipo_Movimiento,
                                               Nota
                                           FROM dbo.Transacciones
                                           WHERE Id_Transaccion = @Id_Transaccion;
                                           """;

            int ownerUserId;
            string originalType;

            await using (var cmdHeader = new SqlCommand(selectHeaderSql, connection, sqlTx))
            {
                cmdHeader.Parameters.Add("@Id_Transaccion", SqlDbType.Int).Value = originalTransactionId;
                await using SqlDataReader reader = await cmdHeader.ExecuteReaderAsync(cts.Token);
                if (!await reader.ReadAsync(cts.Token))
                {
                    await sqlTx.RollbackAsync(cts.Token);
                    return new TransactionActionResult
                    {
                        Success = false,
                        Message = "La transacción a reembolsar no existe."
                    };
                }

                ownerUserId = reader.GetInt32(1);
                originalType = reader.GetString(2).Trim().ToUpperInvariant();
            }

            if (originalType == "REEMBOLSADO")
            {
                await sqlTx.RollbackAsync(cts.Token);
                return new TransactionActionResult
                {
                    Success = false,
                    Message = "No se puede reembolsar una transacción que ya es un reembolso."
                };
            }

            if (!requesterIsAdmin && ownerUserId != requesterUserId)
            {
                await sqlTx.RollbackAsync(cts.Token);
                return new TransactionActionResult
                {
                    Success = false,
                    Message = "Solo puedes reembolsar tus propias transacciones."
                };
            }

            // Verificar si ya existe un reembolso completo previo para esta transacción
            const string checkRefundSql = """
                                          SELECT COUNT(1)
                                          FROM dbo.Transacciones
                                          WHERE Tipo_Movimiento = 'REEMBOLSADO'
                                            AND Nota LIKE @Pattern;
                                          """;

            await using (var cmdCheck = new SqlCommand(checkRefundSql, connection, sqlTx))
            {
                cmdCheck.Parameters.Add("@Pattern", SqlDbType.NVarChar, 255).Value = $"%[REF_TX:{originalTransactionId}]%";
                int existingCount = Convert.ToInt32(await cmdCheck.ExecuteScalarAsync(cts.Token));
                if (existingCount > 0)
                {
                    await sqlTx.RollbackAsync(cts.Token);
                    return new TransactionActionResult
                    {
                        Success = false,
                        Message = $"La transacción #{originalTransactionId} ya fue reembolsada previamente."
                    };
                }
            }

            const string selectDetailsSql = """
                                            SELECT
                                                Id_Fruta,
                                                Cantidad_Paquetes,
                                                Precio_Unitario
                                            FROM dbo.Detalle_Transacciones
                                            WHERE Id_Transaccion = @Id_Transaccion
                                            ORDER BY Id_Detalle ASC;
                                            """;

            List<(int IdFruta, int Cantidad, decimal PrecioUnitario)> details = [];
            await using (var cmdDetails = new SqlCommand(selectDetailsSql, connection, sqlTx))
            {
                cmdDetails.Parameters.Add("@Id_Transaccion", SqlDbType.Int).Value = originalTransactionId;
                await using SqlDataReader reader = await cmdDetails.ExecuteReaderAsync(cts.Token);
                while (await reader.ReadAsync(cts.Token))
                {
                    details.Add((reader.GetInt32(0), reader.GetInt32(1), reader.GetDecimal(2)));
                }
            }

            // Revertir existencias de forma completa (independiente de si la fruta está Suspendido)
            // Si la operación original sumo stock (COMPRADO), el reembolso resta;
            // si la operación original restó stock (VENDIDO o MERMADO), el reembolso suma.
            int sign = originalType == "COMPRADO" ? -1 : 1;

            foreach (var det in details)
            {
                int delta = sign * det.Cantidad;
                bool adjusted = await _fruitRepository.AdjustStockAsync(
                    det.IdFruta,
                    delta,
                    connection,
                    sqlTx,
                    cts.Token);

                if (!adjusted)
                {
                    await sqlTx.RollbackAsync(cts.Token);
                    return new TransactionActionResult
                    {
                        Success = false,
                        Message = $"No se pudo revertir el stock completo para reembolsar la transaccion #{originalTransactionId}."
                    };
                }
            }

            string userNote = string.IsNullOrWhiteSpace(note) ? string.Empty : $" - {note.Trim()}";
            string refundNote = $"[REF_TX:{originalTransactionId}] Reembolso completo de #{originalTransactionId}{userNote}";
            if (refundNote.Length > 255)
                refundNote = refundNote[..255];

            int refundTxId = await InsertTransactionHeaderAsync(
                requesterUserId,
                "REEMBOLSADO",
                refundNote,
                connection,
                sqlTx,
                cts.Token);

            foreach (var det in details)
            {
                await InsertDetailAsync(
                    refundTxId,
                    det.IdFruta,
                    det.Cantidad,
                    det.PrecioUnitario,
                    connection,
                    sqlTx,
                    cts.Token);
            }

            await sqlTx.CommitAsync(cts.Token);

            return new TransactionActionResult
            {
                Success = true,
                Message = $"Reembolso completo registrado para la transaccion #{originalTransactionId}.",
                TransactionId = refundTxId
            };
        }
        catch (SqlException ex)
        {
            await sqlTx.RollbackAsync(cts.Token);
            return new TransactionActionResult
            {
                Success = false,
                Message = $"Error de base de datos al reembolsar: {ex.Message}"
            };
        }
    }

    private static async Task<int> InsertTransactionHeaderAsync(
        int userId,
        string tipoMovimiento,
        string? note,
        SqlConnection connection,
        SqlTransaction transaction,
        CancellationToken cancellationToken)
    {
        const string sql = """
                           INSERT INTO dbo.Transacciones
                               (Id_Usuario, Tipo_Movimiento, Nota)
                           OUTPUT INSERTED.Id_Transaccion
                           VALUES
                               (@Id_Usuario, @Tipo_Movimiento, @Nota);
                           """;

        await using var command = new SqlCommand(sql, connection, transaction);
        command.Parameters.Add("@Id_Usuario", SqlDbType.Int).Value = userId;
        command.Parameters.Add("@Tipo_Movimiento", SqlDbType.VarChar, 15).Value = tipoMovimiento;
        command.Parameters.Add("@Nota", SqlDbType.NVarChar, 255).Value = (object?)note ?? DBNull.Value;

        object? result = await command.ExecuteScalarAsync(cancellationToken);
        return Convert.ToInt32(result);
    }

    private static async Task InsertDetailAsync(
        int transactionId,
        int fruitId,
        int cantidadPaquetes,
        decimal precioUnitario,
        SqlConnection connection,
        SqlTransaction transaction,
        CancellationToken cancellationToken)
    {
        const string sql = """
                           INSERT INTO dbo.Detalle_Transacciones
                               (Id_Transaccion, Id_Fruta, Cantidad_Paquetes, Precio_Unitario)
                           VALUES
                               (@Id_Transaccion, @Id_Fruta, @Cantidad_Paquetes, @Precio_Unitario);
                           """;

        await using var command = new SqlCommand(sql, connection, transaction);
        command.Parameters.Add("@Id_Transaccion", SqlDbType.Int).Value = transactionId;
        command.Parameters.Add("@Id_Fruta", SqlDbType.Int).Value = fruitId;
        command.Parameters.Add("@Cantidad_Paquetes", SqlDbType.Int).Value = cantidadPaquetes;
        command.Parameters.Add("@Precio_Unitario", SqlDbType.Decimal, 10).Value = precioUnitario;

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static int? TryExtractRefundedTxId(string nota)
    {
        const string prefix = "[REF_TX:";
        int start = nota.IndexOf(prefix, StringComparison.OrdinalIgnoreCase);
        if (start < 0)
            return null;

        start += prefix.Length;
        int end = nota.IndexOf(']', start);
        if (end <= start)
            return null;

        return int.TryParse(nota[start..end], out int id) ? id : null;
    }
}