using System.Collections.Generic;
using System.ServiceModel;
using System.Threading.Tasks;
using SoapService.Contracts;

namespace Desktop.Services;

[ServiceContract(Name = "IQueryService", Namespace = "http://tempuri.org/")]
public interface IQueryServiceClient
{
    [OperationContract(
        Name = "Login",
        Action = "http://tempuri.org/IQueryService/Login",
        ReplyAction = "http://tempuri.org/IQueryService/LoginResponse")]
    Task<LoginResult> LoginAsync(string email, string password);

    [OperationContract(
        Name = "GetAllUsers",
        Action = "http://tempuri.org/IQueryService/GetAllUsers",
        ReplyAction = "http://tempuri.org/IQueryService/GetAllUsersResponse")]
    Task<List<UserDto>> GetAllUsersAsync(int requesterUserId);

    [OperationContract(
        Name = "CreateUser",
        Action = "http://tempuri.org/IQueryService/CreateUser",
        ReplyAction = "http://tempuri.org/IQueryService/CreateUserResponse")]
    Task<UserActionResult> CreateUserAsync(
        int requesterUserId,
        string email,
        string username,
        string password,
        bool isAdmin);

    [OperationContract(
        Name = "UpdateUser",
        Action = "http://tempuri.org/IQueryService/UpdateUser",
        ReplyAction = "http://tempuri.org/IQueryService/UpdateUserResponse")]
    Task<UserActionResult> UpdateUserAsync(
        int requesterUserId,
        int targetUserId,
        string email,
        string username,
        string? newPassword,
        bool isAdmin,
        bool isSuspended);

    [OperationContract(
        Name = "SetUserSuspended",
        Action = "http://tempuri.org/IQueryService/SetUserSuspended",
        ReplyAction = "http://tempuri.org/IQueryService/SetUserSuspendedResponse")]
    Task<UserActionResult> SetUserSuspendedAsync(
        int requesterUserId,
        int targetUserId,
        bool isSuspended);

    [OperationContract(
        Name = "GetFruits",
        Action = "http://tempuri.org/IQueryService/GetFruits",
        ReplyAction = "http://tempuri.org/IQueryService/GetFruitsResponse")]
    Task<List<FruitDto>> GetFruitsAsync(int requesterUserId);

    [OperationContract(
        Name = "ExecuteTransaction",
        Action = "http://tempuri.org/IQueryService/ExecuteTransaction",
        ReplyAction = "http://tempuri.org/IQueryService/ExecuteTransactionResponse")]
    Task<TransactionActionResult> ExecuteTransactionAsync(ExecuteTransactionRequest request);

    [OperationContract(
        Name = "GetTransactions",
        Action = "http://tempuri.org/IQueryService/GetTransactions",
        ReplyAction = "http://tempuri.org/IQueryService/GetTransactionsResponse")]
    Task<List<TransactionDto>> GetTransactionsAsync(int requesterUserId, int? filterByUserId = null);

    [OperationContract(
        Name = "RefundCompleteTransaction",
        Action = "http://tempuri.org/IQueryService/RefundCompleteTransaction",
        ReplyAction = "http://tempuri.org/IQueryService/RefundCompleteTransactionResponse")]
    Task<TransactionActionResult> RefundCompleteTransactionAsync(
        int requesterUserId,
        int originalTransactionId,
        string? note);
    
    [OperationContract(
        Name = "CreateFruit",
        Action = "http://tempuri.org/IQueryService/CreateFruit",
        ReplyAction = "http://tempuri.org/IQueryService/CreateFruitResponse")]
    Task<FruitActionResult> CreateFruitAsync(
        int requesterUserId,
        string nombreFruta,
        decimal precioCaja,
        int existenciasIniciales = 0);
    
    [OperationContract(
        Name = "UpdateFruitPrice",
        Action = "http://tempuri.org/IQueryService/UpdateFruitPrice",
        ReplyAction = "http://tempuri.org/IQueryService/UpdateFruitPriceResponse")]
    Task<FruitActionResult> UpdateFruitPriceAsync(
        int requesterUserId,
        int fruitId,
        decimal newPrecioCaja);

    [OperationContract(
        Name = "SetFruitSuspended",
        Action = "http://tempuri.org/IQueryService/SetFruitSuspended",
        ReplyAction = "http://tempuri.org/IQueryService/SetFruitSuspendedResponse")]
    Task<FruitActionResult> SetFruitSuspendedAsync(
        int requesterUserId,
        int fruitId,
        bool isSuspended);
}