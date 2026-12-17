using CoreWCF;
using SoapService.Contracts;
using SoapService.Models;

namespace SoapService;

[ServiceContract]
public interface IQueryService
{
    [OperationContract]
    Task<LoginResult> LoginAsync(string email, string password);
    
    [OperationContract]
    Task<List<UserDto>> GetAllUsersAsync(int requestedUserId);

    [OperationContract]
    Task<UserActionResult> CreateUserAsync(
        int requestedUserId,
        string email,
        string username,
        string password,
        bool isAdmin
    );

    [OperationContract]
    Task<UserActionResult> UpdateUserAsync(
        int requestedUserId,
        int targetUserId,
        string email,
        string username,
        string? newPassword,
        bool isAdmin,
        bool isSuspended
    );

    [OperationContract]
    Task<UserActionResult> SetUserSuspendedAsync(
        int requestedUserId,
        int targetUserId,
        bool isSuspended
    );
}