using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;

namespace Desktop.Models;

public record BuzonMensaje(string? correo, string? mensaje, string? fecha, string? hora);

public sealed class BuzonSocketListener
{
    private readonly string _host;
    private readonly int _port;
    private readonly ObservableCollection<string> _mensajesTextoUi;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public BuzonSocketListener(string host, int port, ObservableCollection<string> mensajesTextoUi)
    {
        _host = host;
        _port = port;
        _mensajesTextoUi = mensajesTextoUi;
    }

    private static string FormatearMensaje(BuzonMensaje item) =>
        $"[{item.fecha} {item.hora}] {item.correo}: {item.mensaje}";

    public async Task EscucharAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            try
            {
                using var client = new TcpClient();
                await client.ConnectAsync(_host, _port, token);

                await using NetworkStream stream = client.GetStream();
                using var reader = new StreamReader(stream, Encoding.UTF8);

                while (!token.IsCancellationRequested)
                {
                    string? linea = await reader.ReadLineAsync(token);
                    if (linea is null)
                        break;

                    var lista = JsonSerializer.Deserialize<List<BuzonMensaje>>(linea, JsonOptions);
                    if (lista is null)
                        continue;

                    Dispatcher.UIThread.Post(() =>
                    {
                        _mensajesTextoUi.Clear();
                        foreach (var item in lista)
                            _mensajesTextoUi.Add(FormatearMensaje(item));
                    });
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (System.Exception)
            {
                await Task.Delay(1000, token);
            }
        }
    }
}