using System.Runtime.Serialization;

namespace SoapService.Contracts;

[DataContract]
public sealed class FruitDto
{
    [DataMember]
    public int IdFruta { get; set; }

    [DataMember]
    public string NombreFruta { get; set; } = string.Empty;

    [DataMember]
    public int Existencias { get; set; }

    [DataMember]
    public decimal PrecioCaja { get; set; }

    [DataMember]
    public bool IsSuspended { get; set; }
}

[DataContract]
public sealed class FruitActionResult
{
    [DataMember]
    public bool Success { get; set; }

    [DataMember]
    public string Message { get; set; } = string.Empty;

    [DataMember]
    public int FruitId { get; set; }
}