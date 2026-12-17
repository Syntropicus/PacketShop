using CommunityToolkit.Mvvm.ComponentModel;

namespace Desktop.Models;

public partial class Fruit : ObservableObject
{
    public int Id_Fruta { get; set; }
    public string Nombre_Fruta { get; set; } = string.Empty;
    public int Existencias { get; set; }
    public decimal Precio_Caja { get; set; }
    public bool Suspendido { get; set; }

    [ObservableProperty] private int _cantidad;
    [ObservableProperty] private decimal _precioCompraUnitario;
}