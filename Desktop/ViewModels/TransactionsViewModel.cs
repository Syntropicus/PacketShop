using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Desktop.Models;
using Desktop.Services;
using SoapService.Contracts;

namespace Desktop.ViewModels;

public partial class TransactionsViewModel : ViewModelBase
{
    private SoapAuthClient? _soapClient;
    private CurrentAuthUser? _currentUser;

    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private bool _isCurrentUserAdmin;
    [ObservableProperty] private string _statusMessage = string.Empty;

    // Pestaña principal: "OPERACIONES" (Catálogo/Venta/Surtido/Merma) o "TRANSACCIONES"
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsOperationsTab))]
    [NotifyPropertyChangedFor(nameof(IsTransactionsTab))]
    [NotifyPropertyChangedFor(nameof(HeaderTitle))]
    private string _activeTab = "OPERACIONES";

    public bool IsOperationsTab => ActiveTab == "OPERACIONES";
    public bool IsTransactionsTab => ActiveTab == "TRANSACCIONES";

    // Sub-modo en OPERACIONES: "VENTA", "SURTIDO", "MERMA", "CATALOGO"
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsSellMode))]
    [NotifyPropertyChangedFor(nameof(IsSupplyMode))]
    [NotifyPropertyChangedFor(nameof(IsWasteMode))]
    [NotifyPropertyChangedFor(nameof(IsCatalogMode))]
    [NotifyPropertyChangedFor(nameof(ShowQuantityColumn))]
    [NotifyPropertyChangedFor(nameof(ShowSupplyPriceColumn))]
    private string _selectedMode = "VENTA";

    public bool IsSellMode => SelectedMode == "VENTA";
    public bool IsSupplyMode => SelectedMode == "SURTIDO";
    public bool IsWasteMode => SelectedMode == "MERMA";
    public bool IsCatalogMode => SelectedMode == "CATALOGO";

    // La columna Cantidad solo aparece en Venta, Surtido y Merma (nunca en Catálogo)
    public bool ShowQuantityColumn => SelectedMode is "VENTA" or "SURTIDO" or "MERMA";

    // La columna Precio Compra solo aparece en Surtido
    public bool ShowSupplyPriceColumn => SelectedMode == "SURTIDO";

    // Campos de alta de fruta en Catálogo (solo Nombre y Precio por caja)
    [ObservableProperty] private string _newFruitName = string.Empty;
    [ObservableProperty] private string _newFruitPriceText = string.Empty;

    // Selección y edición en Catálogo
    [ObservableProperty] private Fruit? _selectedFruit;
    [ObservableProperty] private string _editFruitPriceText = string.Empty;
    [ObservableProperty] private string _toggleSuspendButtonText = "Inhabilitar Fruta";

    // Nota para operaciones de Venta / Surtido / Merma
    [ObservableProperty] private string _notaOperacion = string.Empty;

    // Historial, inspección de usuario y reembolso completo
    [ObservableProperty] private TransactionDto? _selectedTransaction;
    [ObservableProperty] private string _refundNote = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HeaderTitle))]
    [NotifyPropertyChangedFor(nameof(HasActiveUserFilter))]
    private int? _activeFilterUserId;

    [ObservableProperty] private bool _hasInspectedUser;
    [ObservableProperty] private int _inspectedUserId;
    [ObservableProperty] private string _inspectedUsername = string.Empty;
    [ObservableProperty] private string _inspectedEmail = string.Empty;
    [ObservableProperty] private string _inspectedRoleText = string.Empty;

    public bool HasActiveUserFilter => ActiveFilterUserId.HasValue;

    public string HeaderTitle
    {
        get
        {
            if (IsOperationsTab)
            {
                return SelectedMode switch
                {
                    "CATALOGO" => "Catálogo de Frutas",
                    "SURTIDO" => "Surtido (Compra)",
                    "MERMA" => "Merma de Paquetes",
                    _ => "Venta de Paquetes"
                };
            }

            if (!IsCurrentUserAdmin)
                return "Mis Transacciones";

            return ActiveFilterUserId.HasValue
                ? $"Transacciones de {InspectedUsername}"
                : "Transacciones";
        }
    }

    public IBrush HeaderBackgroundBrush => IsCurrentUserAdmin
        ? (Application.Current?.FindResource("Rojo") as IBrush ?? Brushes.Crimson)
        : (Application.Current?.FindResource("Verde") as IBrush ?? Brushes.SeaGreen);

    public IBrush HeaderForegroundBrush => IsCurrentUserAdmin
        ? (Application.Current?.FindResource("RojoPastel") as IBrush ?? Brushes.White)
        : (Application.Current?.FindResource("VerdePastel") as IBrush ?? Brushes.White);

    public Action? goToMenu;

    public ObservableCollection<Fruit> FruitsList { get; } = new();
    public ObservableCollection<TransactionDto> TransactionsList { get; } = new();
    public ObservableCollection<TransactionDetailDto> SelectedDetailsList { get; } = new();

    partial void OnSelectedFruitChanged(Fruit? value)
    {
        if (value is null)
        {
            EditFruitPriceText = string.Empty;
            ToggleSuspendButtonText = "Inhabilitar Fruta";
            return;
        }

        EditFruitPriceText = value.Precio_Caja.ToString("0.##");
        ToggleSuspendButtonText = value.Suspendido ? "Habilitar Fruta" : "Inhabilitar Fruta";
    }

    partial void OnSelectedTransactionChanged(TransactionDto? value)
    {
        SelectedDetailsList.Clear();
        if (value?.Detalles is null)
            return;

        foreach (TransactionDetailDto detail in value.Detalles)
            SelectedDetailsList.Add(detail);
    }

    public void ConfigureSession(SoapAuthClient? soapClient, CurrentAuthUser? currentUser)
    {
        _soapClient = soapClient;
        _currentUser = currentUser;
        IsCurrentUserAdmin = currentUser?.IsAdmin ?? false;

        if (!IsCurrentUserAdmin && SelectedMode is "SURTIDO" or "CATALOGO")
            SelectedMode = "VENTA";

        ActiveFilterUserId = null;
        ClearInspectedUser();
        OnPropertyChanged(nameof(HeaderTitle));
        OnPropertyChanged(nameof(HasActiveUserFilter));
        OnPropertyChanged(nameof(HeaderBackgroundBrush));
        OnPropertyChanged(nameof(HeaderForegroundBrush));
    }

    public void ClearSessionData()
    {
        ConfigureSession(null, null);
        FruitsList.Clear();
        TransactionsList.Clear();
        SelectedDetailsList.Clear();
        SelectedFruit = null;
        NewFruitName = string.Empty;
        NewFruitPriceText = string.Empty;
        EditFruitPriceText = string.Empty;
        NotaOperacion = string.Empty;
        RefundNote = string.Empty;
        StatusMessage = string.Empty;
        ActiveTab = "OPERACIONES";
        SelectedMode = "VENTA";
    }

    [RelayCommand]
    private async Task SetTabAsync(string? tab)
    {
        if (string.IsNullOrWhiteSpace(tab))
            return;

        string normalized = tab.Trim().ToUpperInvariant();
        if (normalized is not ("OPERACIONES" or "TRANSACCIONES"))
            return;

        StatusMessage = string.Empty;
        ActiveTab = normalized;

        if (normalized == "OPERACIONES")
            await LoadFruitsAsync();
        else
            await LoadTransactionsAsync();
    }

    [RelayCommand]
    private void SetMode(string? mode)
    {
        if (string.IsNullOrWhiteSpace(mode))
            return;

        string normalized = mode.Trim().ToUpperInvariant();
        if (normalized is "SURTIDO" or "CATALOGO" && !IsCurrentUserAdmin)
        {
            StatusMessage = "Solo los administradores pueden acceder a Catálogo o Surtido.";
            SelectedMode = "VENTA";
            return;
        }

        if (normalized is "VENTA" or "SURTIDO" or "MERMA" or "CATALOGO")
        {
            StatusMessage = string.Empty;
            SelectedMode = normalized;
            OnPropertyChanged(nameof(HeaderTitle));
        }
    }

    [RelayCommand]
    public async Task RefreshActiveTabAsync()
    {
        if (IsTransactionsTab)
            await LoadTransactionsAsync();
        else
            await LoadFruitsAsync();
    }

    [RelayCommand]
    public async Task LoadFruitsAsync()
    {
        StatusMessage = string.Empty;

        if (_soapClient is null || _currentUser is null)
        {
            StatusMessage = "Sesión o cliente SOAP no disponible.";
            return;
        }

        int? previousSelectedId = SelectedFruit?.Id_Fruta;

        IsBusy = true;
        try
        {
            List<FruitDto> remoteFruits = await _soapClient.GetFruitsAsync(_currentUser.UserId);

            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                FruitsList.Clear();
                foreach (FruitDto dto in remoteFruits)
                {
                    FruitsList.Add(new Fruit
                    {
                        Id_Fruta = dto.IdFruta,
                        Nombre_Fruta = dto.NombreFruta,
                        Existencias = dto.Existencias,
                        Precio_Caja = dto.PrecioCaja,
                        Suspendido = dto.IsSuspended,
                        Cantidad = 0,
                        PrecioCompraUnitario = dto.PrecioCaja
                    });
                }

                SelectedFruit = previousSelectedId.HasValue
                    ? FruitsList.FirstOrDefault(f => f.Id_Fruta == previousSelectedId.Value) ?? FruitsList.FirstOrDefault()
                    : FruitsList.FirstOrDefault();
            });
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error al cargar frutas: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task CreateFruitAsync()
    {
        StatusMessage = string.Empty;

        if (_soapClient is null || _currentUser is null)
        {
            StatusMessage = "Sesión o cliente SOAP no disponible.";
            return;
        }

        if (!_currentUser.IsAdmin)
        {
            StatusMessage = "Solo un administrador puede crear frutas en el catálogo.";
            return;
        }

        string cleanName = NewFruitName.Trim();
        if (string.IsNullOrWhiteSpace(cleanName))
        {
            StatusMessage = "Ingresa el nombre de la fruta.";
            return;
        }

        if (!decimal.TryParse(NewFruitPriceText.Trim(), out decimal precioCaja) || precioCaja < 0)
        {
            StatusMessage = "Ingresa un precio por caja válido (0 o mayor).";
            return;
        }

        IsBusy = true;
        try
        {
            FruitActionResult result = await _soapClient.CreateFruitAsync(
                _currentUser.UserId,
                cleanName,
                precioCaja,
                0);

            StatusMessage = result.Message;
            if (result.Success)
            {
                NewFruitName = string.Empty;
                NewFruitPriceText = string.Empty;
                await LoadFruitsAsync();
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error al crear fruta: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task UpdateFruitPriceAsync()
    {
        StatusMessage = string.Empty;

        if (_soapClient is null || _currentUser is null)
        {
            StatusMessage = "Sesión o cliente SOAP no disponible.";
            return;
        }

        if (!_currentUser.IsAdmin)
        {
            StatusMessage = "Solo un administrador puede modificar precios de catálogo.";
            return;
        }

        if (SelectedFruit is null)
        {
            StatusMessage = "Selecciona una fruta de la tabla para editar su precio.";
            return;
        }

        if (!decimal.TryParse(EditFruitPriceText.Trim(), out decimal nuevoPrecio) || nuevoPrecio < 0)
        {
            StatusMessage = "Ingresa un precio por caja válido (0 o mayor).";
            return;
        }

        IsBusy = true;
        try
        {
            FruitActionResult result = await _soapClient.UpdateFruitPriceAsync(
                _currentUser.UserId,
                SelectedFruit.Id_Fruta,
                nuevoPrecio);

            StatusMessage = result.Message;
            if (result.Success)
                await LoadFruitsAsync();
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error al actualizar precio: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task ToggleFruitSuspendedAsync()
    {
        StatusMessage = string.Empty;

        if (_soapClient is null || _currentUser is null)
        {
            StatusMessage = "Sesión o cliente SOAP no disponible.";
            return;
        }

        if (!_currentUser.IsAdmin)
        {
            StatusMessage = "Solo un administrador puede habilitar o inhabilitar frutas.";
            return;
        }

        if (SelectedFruit is null)
        {
            StatusMessage = "Selecciona una fruta de la tabla.";
            return;
        }

        bool nextSuspended = !SelectedFruit.Suspendido;

        IsBusy = true;
        try
        {
            FruitActionResult result = await _soapClient.SetFruitSuspendedAsync(
                _currentUser.UserId,
                SelectedFruit.Id_Fruta,
                nextSuspended);

            StatusMessage = result.Message;
            if (result.Success)
                await LoadFruitsAsync();
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error al cambiar estado de la fruta: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private Task VenderAsync() => SubmitOperationAsync("VENDIDO");

    [RelayCommand]
    private Task ComprarAsync() => SubmitOperationAsync("COMPRADO");

    [RelayCommand]
    private Task MermarAsync() => SubmitOperationAsync("MERMADO");

    private async Task SubmitOperationAsync(string tipoMovimiento)
    {
        StatusMessage = string.Empty;

        if (_soapClient is null || _currentUser is null)
        {
            StatusMessage = "Sesión o cliente SOAP no disponible.";
            return;
        }

        if (tipoMovimiento == "COMPRADO" && !_currentUser.IsAdmin)
        {
            StatusMessage = "Solo un administrador puede registrar compras de surtido.";
            return;
        }

        List<TransactionItemInput> selectedItems = FruitsList
            .Where(f => f.Cantidad > 0)
            .Select(f => new TransactionItemInput
            {
                IdFruta = f.Id_Fruta,
                CantidadPaquetes = f.Cantidad,
                PrecioCompraUnitario = f.PrecioCompraUnitario
            })
            .ToList();

        if (selectedItems.Count == 0)
        {
            StatusMessage = "Ingresa una cantidad mayor a 0 en al menos un paquete.";
            return;
        }

        IsBusy = true;
        try
        {
            var request = new ExecuteTransactionRequest
            {
                RequesterUserId = _currentUser.UserId,
                TipoMovimiento = tipoMovimiento,
                Nota = string.IsNullOrWhiteSpace(NotaOperacion) ? null : NotaOperacion.Trim(),
                Items = selectedItems
            };

            TransactionActionResult result = await _soapClient.ExecuteTransactionAsync(request);
            StatusMessage = result.Message;

            if (result.Success)
            {
                NotaOperacion = string.Empty;
                ClearFruitInputs();
                await LoadFruitsAsync();
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error al registrar {tipoMovimiento}: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    public async Task LoadTransactionsAsync()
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
            int? filterId = _currentUser.IsAdmin ? ActiveFilterUserId : _currentUser.UserId;
            List<TransactionDto> remoteTxs = await _soapClient.GetTransactionsAsync(_currentUser.UserId, filterId);

            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                TransactionsList.Clear();
                foreach (TransactionDto tx in remoteTxs)
                    TransactionsList.Add(tx);

                SelectedTransaction = TransactionsList.FirstOrDefault();
            });
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error al cargar transacciones: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task InspectSelectedUserAsync(TransactionDto? tx)
    {
        TransactionDto? targetTx = tx ?? SelectedTransaction;
        if (targetTx is null)
        {
            StatusMessage = "Selecciona una transacción para inspeccionar al usuario.";
            return;
        }

        if (!IsCurrentUserAdmin)
        {
            StatusMessage = "Solo los administradores pueden inspeccionar otros usuarios.";
            return;
        }

        HasInspectedUser = true;
        InspectedUserId = targetTx.IdUsuario;
        InspectedUsername = targetTx.Username;
        InspectedEmail = targetTx.Email;
        InspectedRoleText = targetTx.IsUserAdmin ? "Administrador" : "Usuario estándar";
        ActiveFilterUserId = targetTx.IdUsuario;

        await LoadTransactionsAsync();
    }

    [RelayCommand]
    private async Task ClearUserFilterAsync()
    {
        if (!IsCurrentUserAdmin)
            return;

        ActiveFilterUserId = null;
        ClearInspectedUser();
        await LoadTransactionsAsync();
    }

    [RelayCommand]
    private async Task RefundTransactionAsync(TransactionDto? tx = null)
    {
        StatusMessage = string.Empty;

        if (_soapClient is null || _currentUser is null)
        {
            StatusMessage = "Sesión o cliente SOAP no disponible.";
            return;
        }

        TransactionDto? targetTx = tx ?? SelectedTransaction;
        if (targetTx is null)
        {
            StatusMessage = "Selecciona una transacción para reembolsar.";
            return;
        }

        if (targetTx.TipoMovimiento == "REEMBOLSADO")
        {
            StatusMessage = "No puedes reembolsar un movimiento que ya es un reembolso.";
            return;
        }

        if (targetTx.AlreadyRefunded)
        {
            StatusMessage = $"La transacción #{targetTx.IdTransaccion} ya tiene un reembolso completo.";
            return;
        }

        IsBusy = true;
        try
        {
            string? noteToSend = string.IsNullOrWhiteSpace(RefundNote) ? null : RefundNote.Trim();
            TransactionActionResult result = await _soapClient.RefundCompleteTransactionAsync(
                _currentUser.UserId,
                targetTx.IdTransaccion,
                noteToSend);

            StatusMessage = result.Message;
            if (result.Success)
            {
                RefundNote = string.Empty;
                await LoadTransactionsAsync();
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error al reembolsar: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void AccessMenu()
    {
        StatusMessage = string.Empty;
        goToMenu?.Invoke();
    }

    private void ClearFruitInputs()
    {
        foreach (Fruit fruit in FruitsList)
        {
            fruit.Cantidad = 0;
            fruit.PrecioCompraUnitario = fruit.Precio_Caja;
        }
    }

    private void ClearInspectedUser()
    {
        HasInspectedUser = false;
        InspectedUserId = 0;
        InspectedUsername = string.Empty;
        InspectedEmail = string.Empty;
        InspectedRoleText = string.Empty;
    }
}