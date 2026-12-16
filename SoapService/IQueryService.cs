using System.Threading.Tasks;
using CoreWCF;
using SoapService.Contracts;

namespace SoapService;

[ServiceContract]
public interface IQueryService
{
    [OperationContract]
    Task<LoginResult> LoginAsync(string email, string password);
}