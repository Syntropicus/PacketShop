using System.Runtime.Serialization;

namespace SoapService.Contracts;

[DataContract]
public sealed class LoginResult
{
    [DataMember]
    public bool IsAuthenticated { get; set; }
    
    [DataMember]
    public string Message { get; set; } = string.Empty;
    
    [DataMember]
    public int UserId { get; set; }
    
    [DataMember]
    public string Email { get; set; } = string.Empty;
    
    [DataMember]
    public string Username { get; set; }  = string.Empty;
    
    [DataMember]
    public bool IsAdmin { get; set; }
}