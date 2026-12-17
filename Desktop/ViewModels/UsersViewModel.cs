using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Desktop.Models;
using Desktop.Services;
using SoapService.Contracts;

namespace Desktop.ViewModels;

public partial class UsersViewModel : ViewModelBase
{
    private SoapAuthClient? _soapClient;
    private CurrentAuthUser? _currentUser;
    private int? _editingUserId;

    [ObservableProperty] private string _nombreHolder = string.Empty;
    [ObservableProperty] private string _correoHolder = string.Empty;
    [ObservableProperty] private string _passwordHolder = string.Empty;
    [ObservableProperty] private bool? _adminHolder;
    [ObservableProperty] private bool? _suspendidoHolder;

    [ObservableProperty] private bool _isEditing;
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private string _statusMessage = string.Empty;
    [ObservableProperty] private bool _isCurrentUserAdmin;

    public Action? goToMenu;
    
    public Avalonia.Media.IBrush HeaderBackgroundBrush => IsCurrentUserAdmin
        ? (Avalonia.Application.Current?.FindResource("Rojo") as Avalonia.Media.IBrush ?? Avalonia.Media.Brushes.Crimson)
        : (Avalonia.Application.Current?.FindResource("Verde") as Avalonia.Media.IBrush ?? Avalonia.Media.Brushes.SeaGreen);

    public Avalonia.Media.IBrush HeaderForegroundBrush => IsCurrentUserAdmin
        ? (Avalonia.Application.Current?.FindResource("RojoPastel") as Avalonia.Media.IBrush ?? Avalonia.Media.Brushes.White)
        : (Avalonia.Application.Current?.FindResource("VerdePastel") as Avalonia.Media.IBrush ?? Avalonia.Media.Brushes.White);

    public ObservableCollection<User> UsersList { get; } = new();

    public UsersViewModel()
    {
        IsEditing = false;
    }
    
    public void ConfigureSession(SoapAuthClient? soapClient, CurrentAuthUser? currentUser)
    {
        _soapClient = soapClient;
        _currentUser = currentUser;
        IsCurrentUserAdmin = currentUser?.IsAdmin ?? false;
        OnPropertyChanged(nameof(HeaderBackgroundBrush));
        OnPropertyChanged(nameof(HeaderForegroundBrush));
    }

    [RelayCommand]
    public async Task LoadUsersAsync()
    {
        StatusMessage = string.Empty;
        
        if (_soapClient is null || _currentUser is null)
        {
            StatusMessage = "Sesión o cliente SOAP no disponible.";
            return;
        }
        
        IsBusy = true;
        try
        {
            List<UserDto> remoteUsers = await _soapClient.GetAllUsersAsync(_currentUser.UserId);

            await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() =>
            {
                UsersList.Clear();
                foreach (UserDto dto in remoteUsers)
                {
                    UsersList.Add(new User
                    {
                        Id_Usuario = dto.IdUsuario,
                        Correo = dto.Email,
                        Usuario = dto.Username,
                        Administrador = dto.IsAdmin,
                        Suspendido = dto.IsSuspended,
                        Fecha_Creacion = dto.CreatedAt
                    });
                }
            });
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error al cargar usuarios: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }
    
    [RelayCommand]
    private Task SwitchModificar(User? usuario)
    {
        StatusMessage = string.Empty;
        
        if (usuario is null)
        {
            CleanFormulary();
            return Task.CompletedTask;
        }
        
        _editingUserId = usuario.Id_Usuario;
        IsEditing = true;
        NombreHolder = usuario.Usuario;
        CorreoHolder = usuario.Correo;
        PasswordHolder = string.Empty;
        AdminHolder = usuario.Administrador;
        SuspendidoHolder = usuario.Suspendido;
        return Task.CompletedTask;
    }
    
    [RelayCommand]
    private async Task InhabilitateUser(User? usuario)
    {
        StatusMessage = string.Empty;
        
        if (usuario is null)
            return;

        if (_soapClient is null || _currentUser is null)
        {
            StatusMessage = "Sesion o cliente SOAP no disponible.";
            return;
        }
        
        IsBusy = true;
        try
        {
            bool nextSuspendedState = !usuario.Suspendido;
            UserActionResult result = await _soapClient.SetUserSuspendedAsync(
                _currentUser.UserId,
                usuario.Id_Usuario,
                nextSuspendedState);
            
            StatusMessage = result.Message;
            if (result.Success)
                await LoadUsersAsync();
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error al cambiar estado del usuario: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }
    
    [RelayCommand]
    private async Task AddUser(User? usuario = null)
    {
        StatusMessage = string.Empty;

        if (_soapClient is null || _currentUser is null)
        {
            StatusMessage = "Sesion o cliente SOAP no disponible.";
            return;
        }
        
        IsBusy = true;
        try
        {
            bool isAdmin = AdminHolder ?? false;
            UserActionResult result = await _soapClient.CreateUserAsync(
                _currentUser.UserId,
                CorreoHolder,
                NombreHolder,
                PasswordHolder,
                isAdmin);

            StatusMessage = result.Message;
            if (result.Success)
            {
                CleanFormulary();
                await LoadUsersAsync();
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error al crear usuario: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }
    
    [RelayCommand]
    private async Task ModifyUser(User? usuario = null)
    {
        StatusMessage = string.Empty;

        int? targetId = usuario?.Id_Usuario ?? _editingUserId;
        if (targetId is null)
        {
            StatusMessage = "Selecciona un usuario para modificar.";
            return;
        }
        
        if (_soapClient is null || _currentUser is null)
        {
            StatusMessage = "Sesion o cliente SOAP no disponible.";
            return;
        }
        
        IsBusy = true;
        UserActionResult result;
        try
        {
            bool isAdmin = AdminHolder ?? false;
            bool isSuspended = SuspendidoHolder ?? false;
            string? newPassword = string.IsNullOrEmpty(PasswordHolder) ? null : PasswordHolder;

            result = await _soapClient.UpdateUserAsync(
                _currentUser.UserId,
                targetId.Value,
                CorreoHolder,
                NombreHolder,
                newPassword,
                isAdmin,
                isSuspended);
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error al modificar usuario: {ex.Message}";
            return;
        }
        finally
        {
            IsBusy = false;
        }

        StatusMessage = result.Message;
        if (result.Success)
        {
            CleanFormulary();
            await LoadUsersAsync();
        }
    }
    
    
    
    [RelayCommand]
    private void AccessMenu()
    {
        CleanFormulary();
        StatusMessage = string.Empty;
        goToMenu?.Invoke();
    }
    
    [RelayCommand]
    private void EditOwnProfile()
    {
        StatusMessage = string.Empty;

        if (_currentUser is null)
        {
            StatusMessage = "Sesión no disponible.";
            return;
        }

        User? selfInList = UsersList.FirstOrDefault(u => u.Id_Usuario == _currentUser.UserId);

        _editingUserId = _currentUser.UserId;
        IsEditing = true;
        NombreHolder = selfInList?.Usuario ?? _currentUser.Username;
        CorreoHolder = selfInList?.Correo ?? _currentUser.Email;
        PasswordHolder = string.Empty;
        AdminHolder = selfInList?.Administrador ?? _currentUser.IsAdmin;
        SuspendidoHolder = selfInList?.Suspendido ?? false;
    }
    
    private void CleanFormulary()
    {
        _editingUserId = null;
        IsEditing = false;
        NombreHolder = string.Empty;
        CorreoHolder = string.Empty;
        PasswordHolder = string.Empty;
        AdminHolder = null;
        SuspendidoHolder = null;
    }
}