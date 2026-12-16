namespace Desktop.Models;

public class TransactionDetail
{
    public int Id_Detalle { get; set; }
    public int Id_Transaccion { get; set; }
    public int Id_Fruta { get; set; }
    public int Cantidad_Paquetes { get; set; }
    public decimal Precio_Unitario { get; set; }

    // En SQL Server es calculada persistida: Cantidad_Paquetes * Precio_Unitario
    public decimal Subtotal { get; set; }
}