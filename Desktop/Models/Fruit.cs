namespace Desktop.Models;

public sealed class Fruit {
    public int Id_Fruta { get; set; }
    public string Nombre_Fruta { get; set; } = string.Empty;
    public int Existencias { get; set; }
    public float Precio_Caja { get; set; }
}