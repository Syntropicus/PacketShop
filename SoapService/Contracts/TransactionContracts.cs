using System.Runtime.Serialization;

namespace SoapService.Contracts;

[DataContract]
public sealed class TransactionItemInput
{
    [DataMember]
    public int IdFruta { get; set; }

    [DataMember]
    public int CantidadPaquetes { get; set; }

    [DataMember]
    public decimal PrecioCompraUnitario { get; set; }
}

[DataContract]
public sealed class ExecuteTransactionRequest
{
    [DataMember]
    public int RequesterUserId { get; set; }

    [DataMember]
    public string TipoMovimiento { get; set; } = string.Empty; // COMPRADO, VENDIDO, MERMADO

    [DataMember]
    public string? Nota { get; set; }

    [DataMember]
    public List<TransactionItemInput> Items { get; set; } = [];
}

[DataContract]
public sealed class TransactionDetailDto
{
    [DataMember]
    public int IdDetalle { get; set; }

    [DataMember]
    public int IdTransaccion { get; set; }

    [DataMember]
    public int IdFruta { get; set; }

    [DataMember]
    public string NombreFruta { get; set; } = string.Empty;

    [DataMember]
    public int CantidadPaquetes { get; set; }

    [DataMember]
    public decimal PrecioUnitario { get; set; }

    [DataMember]
    public decimal Subtotal { get; set; }
}

[DataContract]
public sealed class TransactionDto
{
    [DataMember]
    public int IdTransaccion { get; set; }

    [DataMember]
    public int IdUsuario { get; set; }

    [DataMember]
    public string Username { get; set; } = string.Empty;

    [DataMember]
    public string Email { get; set; } = string.Empty;

    [DataMember]
    public bool IsUserAdmin { get; set; }

    [DataMember]
    public string TipoMovimiento { get; set; } = string.Empty;

    [DataMember]
    public DateTime FechaHora { get; set; }

    [DataMember]
    public string? Nota { get; set; }

    [DataMember]
    public decimal Total { get; set; }

    [DataMember]
    public bool AlreadyRefunded { get; set; }

    [DataMember]
    public List<TransactionDetailDto> Detalles { get; set; } = [];
}

[DataContract]
public sealed class TransactionActionResult
{
    [DataMember]
    public bool Success { get; set; }

    [DataMember]
    public string Message { get; set; } = string.Empty;

    [DataMember]
    public int TransactionId { get; set; }
}