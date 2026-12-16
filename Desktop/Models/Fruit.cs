namespace Desktop.Models;

public sealed class Fruit {
    public int Id_Fruta { get; set; }
    public string Nombre_Fruta { get; set; } = string.Empty;
    public int Existencias { get; set; }
    public decimal Precio_Caja { get; set; }
    public bool Suspendido { get; set; }
    
    // VARIABLE QUE EXPONE EL CAMPO CANTIDAD EN LA VENTA Y COMPRA DE FRUTAS
    public int Cantidad { get; set; }
}