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
}