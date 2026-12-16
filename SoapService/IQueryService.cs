using System.Runtime.Serialization;
using System.ServiceModel;
namespace CoreWCF;

[ServiceContract]
public interface IQueryService {
    [OperationContract]
    bool LoginHandler(string email, string password);
    
}