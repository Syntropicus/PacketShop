namespace SoapService.Models;

public sealed record UserAuth(
    int IdUsuario,
    string Email,
    string Username,
    string PasswordHash,
    bool IsAdmin,
    bool IsSuspended
);