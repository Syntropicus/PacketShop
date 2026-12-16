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
}