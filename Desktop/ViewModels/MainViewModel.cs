using System;
using System.Collections.ObjectModel;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Desktop.Models;
using Desktop.Services;
using Desktop.Views;

namespace Desktop.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    private readonly AuthService? _authService;
    private readonly CancellationTokenSource _cts = new();
    
    [ObservableProperty] private string _email = string.Empty;
    [ObservableProperty] private string _password = string.Empty;
    [ObservableProperty] private string _errorMessageEmail = string.Empty;
    [ObservableProperty] private string _errorMessagePassword = string.Empty;
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private object _currentView;
    [ObservableProperty] private string _draftMail;
    
    public UsersViewModel UsersVm { get; } = new();
    public FruitsViewModel FruitsVm { get; } = new();
    public ObservableCollection<User> UsersList { get; } = new();
    public ObservableCollection<Transaction> TransactionsList { get; } = new();
    public ObservableCollection<string> MailInbox { get; } = new();
    public static string UserEmail { get; set; } = string.Empty;
    public MainViewModel()
    {
        IniciarEscuchaBuzon();
        _currentView = new LoginView();
        Email = "cachitosatanico777@gmail.com";
        CurrentView = new MenuView();
        UsersVm.goToMenu += AccessMenu;
        FruitsVm.goToMenu += AccessMenu;
    }

    public MainViewModel(AuthService authService)
    {
        IniciarEscuchaBuzon();
        _authService = authService ?? throw new ArgumentNullException(nameof(authService));
        _currentView = new LoginView();
    }
    
    private void IniciarEscuchaBuzon()
    {
        var listener = new BuzonSocketListener("25.2.123.169", 8081, MailInbox);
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

        if (_authService is null)
        {
            ErrorMessagePassword = "Servicio de autenticación no inicializado.";
            return;
        }

        IsBusy = true;
        try
        {
            bool authenticated = await _authService.AuthenticateAsync(cleanEmail, Password, cancellationToken);
            if (!authenticated)
            {
                ErrorMessagePassword = "Correo o contraseña incorrectos.";
                return;
            }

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
    private void AccessMenu() => CurrentView = new MenuView{ DataContext = this };
    
    [RelayCommand]
    private void AccessUsers() => CurrentView = new UsersAdminView{ DataContext = UsersVm };

    [RelayCommand]
    private void AccessTransactions() => CurrentView = new TransactionsView();

    [RelayCommand]
    private void AccessFruits() => CurrentView = new FruitsView{ DataContext = FruitsVm };
    
    [RelayCommand]
    private void AccessMail() => CurrentView = new MailView();

    [RelayCommand]
    private async Task SendMail() {
        if (DraftMail == string.Empty || MemoryExtensions.IsWhiteSpace(DraftMail)) return;
        await MailSender.SendMessage(Email, DraftMail);
    }
}