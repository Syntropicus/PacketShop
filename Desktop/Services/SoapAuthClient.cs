using System;
using System.Collections.Generic;
using System.ServiceModel;
using System.Threading.Tasks;
using SoapService.Contracts;

namespace Desktop.Services;

public sealed class SoapAuthClient(string endpointUrl)
{
    private readonly string _endpointUrl = !string.IsNullOrWhiteSpace(endpointUrl)
        ? endpointUrl
        : throw new ArgumentException("La URL del servicio SOAP no puede estar vacía.", nameof(endpointUrl));

    public async Task<LoginResult> LoginAsync(string email, string password)
    {
        var binding = new BasicHttpBinding();
        var endpoint = new EndpointAddress(_endpointUrl);

        var factory = new ChannelFactory<IQueryServiceClient>(binding, endpoint);
        IQueryServiceClient channel = factory.CreateChannel();

        try
        {
            LoginResult result = await channel.LoginAsync(email, password);
            if (channel is ICommunicationObject commClose)
                commClose.Close();

            return result;
        }
        catch
        {
            if (channel is ICommunicationObject commAbort)
                commAbort.Abort();

            throw;
        }
        finally
        {
            factory.Close();
        }
    }
    
    private async Task<T> InvokeAsync<T>(Func<IQueryServiceClient, Task<T>> operation)
    {
        var binding = new BasicHttpBinding();
        var endpoint = new EndpointAddress(_endpointUrl);
        
        var factory = new ChannelFactory<IQueryServiceClient>(binding, endpoint);
        IQueryServiceClient channel = factory.CreateChannel();
        
        try
        {
            T result = await operation(channel);
            if (channel is ICommunicationObject commClose)
                commClose.Close();
            
            return result;
        }
        catch
        {
            if (channel is ICommunicationObject commAbort)
                commAbort.Abort();
            
            throw;
        }
        finally
        {
            factory.Close();
        }
    }
    
    public Task<List<UserDto>> GetAllUsersAsync(int requesterUserId) =>
        InvokeAsync(ch => ch.GetAllUsersAsync(requesterUserId));
    
    public Task<UserActionResult> CreateUserAsync(
        int requesterUserId,
        string email,
        string username,
        string password,
        bool isAdmin) =>
        InvokeAsync(ch => ch.CreateUserAsync(requesterUserId, email, username, password, isAdmin));
    
    public Task<UserActionResult> UpdateUserAsync(
        int requesterUserId,
        int targetUserId,
        string email,
        string username,
        string? newPassword,
        bool isAdmin,
        bool isSuspended) =>
        InvokeAsync(ch => ch.UpdateUserAsync(
            requesterUserId, targetUserId, email, username, newPassword, isAdmin, isSuspended));
    
    public Task<UserActionResult> SetUserSuspendedAsync(
        int requesterUserId,
        int targetUserId,
        bool isSuspended) =>
        InvokeAsync(ch => ch.SetUserSuspendedAsync(requesterUserId, targetUserId, isSuspended));
    
    public Task<List<FruitDto>> GetFruitsAsync(int requesterUserId) =>
        InvokeAsync(ch => ch.GetFruitsAsync(requesterUserId));

    public Task<TransactionActionResult> ExecuteTransactionAsync(ExecuteTransactionRequest request) =>
        InvokeAsync(ch => ch.ExecuteTransactionAsync(request));

    public Task<List<TransactionDto>> GetTransactionsAsync(int requesterUserId, int? filterByUserId = null) =>
        InvokeAsync(ch => ch.GetTransactionsAsync(requesterUserId, filterByUserId));

    public Task<TransactionActionResult> RefundCompleteTransactionAsync(
        int requesterUserId,
        int originalTransactionId,
        string? note) =>
        InvokeAsync(ch => ch.RefundCompleteTransactionAsync(requesterUserId, originalTransactionId, note));
    
    public Task<FruitActionResult> CreateFruitAsync(
        int requesterUserId,
        string nombreFruta,
        decimal precioCaja,
        int existenciasIniciales = 0) =>
        InvokeAsync(ch => ch.CreateFruitAsync(requesterUserId, nombreFruta, precioCaja, existenciasIniciales));
    
    public Task<FruitActionResult> UpdateFruitPriceAsync(
        int requesterUserId,
        int fruitId,
        decimal newPrecioCaja) =>
        InvokeAsync(ch => ch.UpdateFruitPriceAsync(requesterUserId, fruitId, newPrecioCaja));

    public Task<FruitActionResult> SetFruitSuspendedAsync(
        int requesterUserId,
        int fruitId,
        bool isSuspended) =>
        InvokeAsync(ch => ch.SetFruitSuspendedAsync(requesterUserId, fruitId, isSuspended));
}