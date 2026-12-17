using System.Runtime.Serialization;

namespace SoapService.Contracts;

[DataContract]
public sealed class UserDto
{
    [DataMember]
    public int IdUsuario { get; set; }

    [DataMember]
    public string Email { get; set; } = string.Empty;
    
    [DataMember]
    public string Username { get; set; } = string.Empty;
    
    [DataMember]
    public bool IsAdmin  { get; set; }
    
    [DataMember]
    public bool IsSuspended { get; set; }
    
    [DataMember]
    public DateTime CreatedAt { get; set; }
}

[DataContract]
public sealed class UserActionResult
{
    [DataMember]
    public bool Success { get; set; }
    
    [DataMember]
    public string Message { get; set; } = string.Empty;
    
    [DataMember]
    public int UserId { get; set; }
}