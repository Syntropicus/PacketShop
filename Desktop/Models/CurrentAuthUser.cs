namespace Desktop.Models;

public sealed record CurrentAuthUser(
    int UserId,
    string Email,
    string Username,
    bool IsAdmin
);