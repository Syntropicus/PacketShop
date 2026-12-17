using CoreWCF;
using SoapService.Contracts;

namespace SoapService;

[ServiceContract]
public interface IQueryService
{
    [OperationContract]
    Task<LoginResult> LoginAsync(string email, string password);
    
    [OperationContract]
    Task<List<UserDto>> GetAllUsersAsync(int requesterUserId);

    [OperationContract]
    Task<UserActionResult> CreateUserAsync(
        int requesterUserId,
        string email,
        string username,
        string password,
        bool isAdmin
    );

    [OperationContract]
    Task<UserActionResult> UpdateUserAsync(
        int requesterUserId,
        int targetUserId,
        string email,
        string username,
        string? newPassword,
        bool isAdmin,
        bool isSuspended
    );

    [OperationContract]
    Task<UserActionResult> SetUserSuspendedAsync(
        int requesterUserId,
        int targetUserId,
        bool isSuspended
    );

    [OperationContract]
    Task<List<FruitDto>> GetFruitsAsync(int requesterUserId);

    [OperationContract]
    Task<TransactionActionResult> ExecuteTransactionAsync(ExecuteTransactionRequest request);

    [OperationContract]
    Task<List<TransactionDto>> GetTransactionsAsync(int requesterUserId, int? filterByUserId = null);

    [OperationContract]
    Task<TransactionActionResult> RefundCompleteTransactionAsync(
        int requesterUserId,
        int originalTransactionId,
        string? note
    );
    
    [OperationContract]
    Task<FruitActionResult> CreateFruitAsync(
        int requesterUserId,
        string nombreFruta,
        decimal precioCaja,
        int existenciasIniciales = 0
    );
    
    [OperationContract]
    Task<FruitActionResult> UpdateFruitPriceAsync(
        int requesterUserId,
        int fruitId,
        decimal newPrecioCaja
    );

    [OperationContract]
    Task<FruitActionResult> SetFruitSuspendedAsync(
        int requesterUserId,
        int fruitId,
        bool isSuspended
    );
}