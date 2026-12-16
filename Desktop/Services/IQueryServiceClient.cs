using System.ServiceModel;
using System.Threading.Tasks;
using SoapService.Contracts;

namespace Desktop.Services;

[ServiceContract]
public interface IQueryServiceClient
{
    [OperationContract]
    Task<LoginResult> LoginAsync(string email, string password);
}