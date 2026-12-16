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

public partial class UsersViewModel: ViewModelBase {
    [ObservableProperty] private string _nombreHolder;
    [ObservableProperty] private string _correoHolder;
    [ObservableProperty] private string _passwordHolder;
    [ObservableProperty] private bool? _adminHolder;
    [ObservableProperty] private bool? _suspendidoHolder;
    
    [ObservableProperty] private bool _isEditing;
    public Action? goToMenu;
    
    public ObservableCollection<User> UsersList { get; } = new();
    
    public UsersViewModel() {
        IsEditing = false;
        AñadirUsuario(null);
    }
    
    [RelayCommand]
    private async Task SwitchModificar(User usuario) {
        
        if (usuario == null) {
            IsEditing = false;
            NombreHolder = string.Empty;
            CorreoHolder = string.Empty;
            PasswordHolder = string.Empty;
            AdminHolder = null;
            SuspendidoHolder = null;
            return;
        }

        IsEditing = true;
        NombreHolder = usuario.Usuario;
        CorreoHolder = usuario.Correo;
        PasswordHolder = string.Empty;
        AdminHolder = usuario.Administrador;
        SuspendidoHolder = usuario.Suspendido;
    }

    [RelayCommand]
    private async Task InhabilitarUsuario(User usuario) {
    }
        
    [RelayCommand]
    private async Task AñadirUsuario(User? usuario) {
        UsersList.Add(new User() {
            Id_Usuario = 1,
            Administrador = false,
            Correo = "Cachitodestroyer777@gmail.com",
            Fecha_Creacion = DateTime.Now,
            PasswordHash = "Holajejeje",
            Suspendido = false,
            Usuario = "CachitoElPro"
        });
        UsersList.Add(new User() {
            Id_Usuario = 2,
            Administrador = false,
            Correo = "Manzanoarreglao@gmail.com",
            Fecha_Creacion = DateTime.Now,
            PasswordHash = "Holajejeje",
            Suspendido = true,
            Usuario = "ManzanoElNoob"
        });
    }
    
    [RelayCommand]
    private async Task ModificarUsuario(User usuario) {
    }

    [RelayCommand]
    private void AccessMenu() {
        goToMenu?.Invoke();
    }
}