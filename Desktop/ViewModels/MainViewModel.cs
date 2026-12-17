using System;
using System.Collections.ObjectModel;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Desktop.Models;
using Desktop.Services;
using Desktop.Views;
using SoapService.Contracts;

namespace Desktop.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    private readonly SoapAuthClient? _soapAuthClient;
    private readonly CancellationTokenSource _cts = new();
    
    [ObservableProperty] private string _email = string.Empty;
    [ObservableProperty] private string _password = string.Empty;
    [ObservableProperty] private string _errorMessageEmail = string.Empty;
    [ObservableProperty] private string _errorMessagePassword = string.Empty;
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private object _currentView;
    [ObservableProperty] private string _draftMail = string.Empty;
    [ObservableProperty] private CurrentAuthUser? _currentUser;
    
    private UsersViewModel UsersVm { get; } = new();
    private TransactionsViewModel TransactionsVm { get; } = new();
    private WinShutdown WinShutdown { get; } = new();
    public ObservableCollection<string> MailInbox { get; } = new();
    public static string UserEmail { get; set; } = string.Empty;
    
    public IBrush HeaderBackgroundBrush => CurrentUser?.IsAdmin == true
        ? (Application.Current?.FindResource("Rojo") as IBrush ?? Brushes.Crimson)
        : (Application.Current?.FindResource("Verde") as IBrush ?? Brushes.SeaGreen);

    public IBrush HeaderForegroundBrush => CurrentUser?.IsAdmin == true
        ? (Application.Current?.FindResource("RojoPastel") as IBrush ?? Brushes.White)
        : (Application.Current?.FindResource("VerdePastel") as IBrush ?? Brushes.White);
    
    private MainViewModel()
    {
        IniciarEscuchaBuzon();
        
        _currentView = new LoginView();
        Email = _email;
        UsersVm.goToMenu += AccessMenu;
        TransactionsVm.goToMenu += AccessMenu;
    }
    
    public MainViewModel(SoapAuthClient soapAuthClient) : this()
    {
        _soapAuthClient = soapAuthClient
                          ?? throw new ArgumentNullException(nameof(soapAuthClient));
    }
    
    private void IniciarEscuchaBuzon()
    {
        var listener = new BuzonSocketListener("25.XXX.XXX.XXX", 8081, MailInbox);
        _ = listener.EscucharAsync(_cts.Token);
    }
    
    [RelayCommand]
    private async Task EnterMenuAsync(CancellationToken cancellationToken = default)
    {
        ErrorMessageEmail = string.Empty;
        ErrorMessagePassword = string.Empty;
        
        string cleanEmail = Email.Trim();
        bool isEmailEmpty = string.IsNullOrWhiteSpace(cleanEmail);
        bool isPasswordEmpty = string.IsNullOrEmpty(Password);
        bool isInvalidEmail = !isEmailEmpty && !Regex.IsMatch(cleanEmail, RegexValidations.Email);
        bool isInvalidPassword = !isPasswordEmpty && !Regex.IsMatch((string)Password, RegexValidations.Password);
        
        if (isEmailEmpty) ErrorMessageEmail = "Ingresa un Email no vacío.";
        else if (isInvalidEmail) ErrorMessageEmail = "Ingresa un Email válido.";
        
        if (isPasswordEmpty) ErrorMessagePassword = "Ingresa un Password no vacío.";
        else if (isInvalidPassword) ErrorMessagePassword = "Ingresa un Password válido.";
        
        if (!string.IsNullOrEmpty(ErrorMessageEmail) || !string.IsNullOrEmpty(ErrorMessagePassword))
            return;
        
        if (_soapAuthClient is null)
        {
            ErrorMessagePassword = "Cliente SOAP no inicializado.";
            return;
        }
        
        IsBusy = true;
        try
        {
            cancellationToken.ThrowIfCancellationRequested();

            LoginResult result = await _soapAuthClient.LoginAsync(cleanEmail, Password);
            if (!result.IsAuthenticated)
            {
                ErrorMessagePassword = string.IsNullOrWhiteSpace(result.Message)
                    ? "Correo o contraseña incorrectos."
                    : result.Message;
                return;
            }

            CurrentUser = new CurrentAuthUser(
                result.UserId,
                result.Email,
                result.Username,
                result.IsAdmin
            );
            
            UsersVm.ConfigureSession(_soapAuthClient, CurrentUser);
            TransactionsVm.ConfigureSession(_soapAuthClient, CurrentUser);
            
            UserEmail = result.Email;
            Password = string.Empty;
            AccessMenu();
        }
        catch (Exception ex)
        {
            ErrorMessagePassword = $"Error al validar acceso: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }
    
    [RelayCommand]
    private void AccessMenu() => CurrentView = new MenuView { DataContext = this };
    
    [RelayCommand]
    private void AccessUsers()
    {
        if (CurrentUser is null)
        {
            CurrentView = new LoginView();
            return;
        }
        
        UsersVm.ConfigureSession(_soapAuthClient, CurrentUser);
        _ = UsersVm.LoadUsersAsync();
        
        CurrentView = CurrentUser.IsAdmin
            ? new UsersAdminView { DataContext = UsersVm }
            : new UsersView { DataContext = UsersVm };
    }
    
    [RelayCommand]
    private void AccessTransactions()
    {
        if (CurrentUser is null)
        {
            CurrentView = new LoginView();
            return;
        }

        TransactionsVm.ConfigureSession(_soapAuthClient, CurrentUser);
        _ = TransactionsVm.LoadFruitsAsync();
        CurrentView = new TransactionsView { DataContext = TransactionsVm };
    }
    
    [RelayCommand]
    private void AccessFruits() => AccessTransactions();
    
    [RelayCommand]
    private void AccessMail() => CurrentView = new MailView();
    
    [RelayCommand]
    private async Task SendMail()
    {
        if (DraftMail == string.Empty || MemoryExtensions.IsWhiteSpace(DraftMail)) return;
        await MailSender.SendMessage(Email, DraftMail);
    }
    
    [RelayCommand]
    private void Logout()
    {
        CurrentUser = null;
        Password = string.Empty;
        ErrorMessageEmail = string.Empty;
        ErrorMessagePassword = string.Empty;
        UserEmail = string.Empty;
        Email = string.Empty;
        CurrentView = new LoginView();

        UsersVm.ConfigureSession(null, null);
        UsersVm.UsersList.Clear();
        
        OnPropertyChanged(nameof(HeaderBackgroundBrush));
        OnPropertyChanged(nameof(HeaderForegroundBrush));

        TransactionsVm.ClearSessionData();
    }
    
    [RelayCommand]
    private void CloseApp()
    {
        Logout();
        
        try
        {
            if (!_cts.IsCancellationRequested)
                _cts.Cancel();
        }
        catch (ObjectDisposedException) {}
        
        try
        {
            WinShutdown.Exit();
        }
        catch (OperationCanceledException) {}

        if (Avalonia.Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.Shutdown();
        }
    }
}