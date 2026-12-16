using System;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Desktop.Services;
using Desktop.ViewModels;
using Desktop.Views;

namespace Desktop;

public partial class App : Application
{
    private const string DefaultSoapUrl = "http://localhost:5076/QueryService.svc";

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            string soapUrl = Environment.GetEnvironmentVariable("PACKETSHOP_SOAP_CONN") ?? string.Empty;
            if (string.IsNullOrWhiteSpace(soapUrl))
                soapUrl = DefaultSoapUrl;

            var soapClient = new SoapAuthClient(soapUrl);

            desktop.MainWindow = new MainWindow
            {
                DataContext = new MainViewModel(soapClient),
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}