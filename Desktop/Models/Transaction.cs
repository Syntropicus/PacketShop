using System;
using System.Collections.Generic;

namespace Desktop.Models;

public class Transaction
{
    public int Id_Transaccion { get; set; }
    public int Id_Usuario { get; set; }
    public string Tipo_Movimiento { get; set; } = string.Empty; // COMPRADO, VENDIDO, MERMADO, REEMBOLSADO
    public DateTime Fecha_Hora { get; set; }
    public string? Nota { get; set; }

    // Propiedad de navegación opcional para agrupar sus renglones en memoria
    public List<TransactionDetail> Detalles { get; set; } = new();
}