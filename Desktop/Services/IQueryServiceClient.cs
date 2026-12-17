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
}