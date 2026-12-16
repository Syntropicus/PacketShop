using System;
using System.Collections.ObjectModel;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Desktop.Data;
using Desktop.Models;
using Desktop.Services;
using Desktop.ViewModels;
using Desktop.Views;

namespace Desktop.ViewModels;

public partial class FruitsViewModel : ViewModelBase {
    [ObservableProperty] private string _nombreHolder;
    [ObservableProperty] private string _existenciasHolder;
    [ObservableProperty] private string _passwordHolder;
    [ObservableProperty] private bool _isEditing;

    public ObservableCollection<Fruit> FruitsList { get; } = new();

    public Action? goToMenu;

    public FruitsViewModel() {
        IsEditing = false;
        AñadirPaquete();
    }

    [RelayCommand]
    private void AccessMenu() {
        goToMenu?.Invoke();
    }

    [RelayCommand]
    private void AñadirPaquete() {
        FruitsList.Add(new Fruit {
            Id_Fruta = FruitsList.Count,
            Existencias = 10,
            Nombre_Fruta = "Mandarina",
            Precio_Caja = 150,
            Suspendido = false
        });
    }
    
    [RelayCommand]
    private async Task Comprar() {
        // Se supone que en verdad debería agregarlo como nuevo en SQL y por ende darle una Id,
        // además, falta agregar el Id_Usuario
        Transaction transaction = new Transaction {
            Tipo_Movimiento = "COMPRADO",
            Fecha_Hora = DateTime.Now,
        };
        foreach (var fruit in FruitsList) {
            if (fruit.Cantidad <= 0) continue;
            // Lo mismo aquí con la Id
            TransactionDetail detTransaction = new TransactionDetail {
                Id_Transaccion = transaction.Id_Transaccion,
                Id_Fruta = fruit.Id_Fruta,
                Cantidad_Paquetes = fruit.Cantidad,
                Precio_Unitario = fruit.Precio_Caja
            };
        }
        
        ClearPackageAmount();
    }

    [RelayCommand]
    private async Task Vender() {
        Transaction transaction = new Transaction {
            Tipo_Movimiento = "VENDIDO",
            Fecha_Hora = DateTime.Now,
        };
        foreach (var fruit in FruitsList) {
            if (fruit.Cantidad <= 0) continue;
            TransactionDetail detTransaction = new TransactionDetail {
                Id_Transaccion = transaction.Id_Transaccion,
                Id_Fruta = fruit.Id_Fruta,
                Cantidad_Paquetes = fruit.Cantidad,
                // PRECIO NEGATIVO, DETALLE A CONSIDERAR, IMAGINO QUE <NO> AL DETALLAR TIPO DE TRANSACCIÓN
                Precio_Unitario = -fruit.Precio_Caja 
            };
        }
        ClearPackageAmount();
    }
    
    [RelayCommand]
    private async Task Mermar() {
        foreach (var fruit in FruitsList) {
            if (fruit.Cantidad <= 0) continue;
            // LÓGICA DE MERMAR
        }
        ClearPackageAmount();
    }
    
    private void ClearPackageAmount() {
        foreach (var fruit in FruitsList) {
            fruit.Cantidad = 0;
        }
    }

}