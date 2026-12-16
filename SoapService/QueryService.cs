using System;
using System.Threading;
using System.Threading.Tasks;
using SoapService.Models;
using SoapService.Contracts;
using SoapService.Data;
using SoapService.Services;

namespace SoapService;

public sealed class QueryService(UserRepository userRepository) : IQueryService
{
    private readonly UserRepository _userRepository = userRepository
                                                      ?? throw new ArgumentNullException(nameof(userRepository));

    public async Task<LoginResult> LoginAsync(string email, string password)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
        {
            return new LoginResult
            {
                IsAuthenticated = false,
                Message = "Debes ingresar correo y contraseña."
            };
        }

        UserAuth? user = await _userRepository.GetByEmailAsync(email.Trim(), CancellationToken.None);
        if (user is null)
        {
            return new LoginResult
            {
                IsAuthenticated = false,
                Message = "Correo o contraseña incorrectos."
            };
        }

        if (user.IsSuspended)
        {
            return new LoginResult
            {
                IsAuthenticated = false,
                Message = "La cuenta está suspendida."
            };
        }

        bool validPassword = PasswordVerifier.VerifyPassword(password, user.PasswordHash);
        if (!validPassword)
        {
            return new LoginResult
            {
                IsAuthenticated = false,
                Message = "Correo o contraseña incorrectos."
            };
        }

        return new LoginResult
        {
            IsAuthenticated = true,
            Message = "Inicio de sesión exitoso.",
            UserId = user.IdUsuario,
            Email = user.Email,
            Username = user.Username,
            IsAdmin = user.IsAdmin
        };
    }
}