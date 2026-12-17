using Microsoft.Data.SqlClient;
using SoapService.Contracts;
using SoapService.Data;
using SoapService.Models;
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
                Message = "La cuenta esta suspendida."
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
            Message = "Inicio de sesion exitoso.",
            UserId = user.IdUsuario,
            Email = user.Email,
            Username = user.Username,
            IsAdmin = user.IsAdmin
        };
    }

    public async Task<List<UserDto>> GetAllUsersAsync(int requesterUserId)
    {
        User? requester = await _userRepository.GetByIdAsync(requesterUserId, CancellationToken.None);
        if (requester is null || requester.Suspendido)
            return [];

        List<User> allUsers = await _userRepository.GetAllUsersAsync(CancellationToken.None);

        IEnumerable<User> filtered = requester.Administrador
            ? allUsers
            : allUsers.Where(u => !u.Suspendido);

        return filtered.Select(u =>
        {
            var dto = new UserDto();
            dto.IdUsuario = u.Id_Usuario;
            dto.Email = u.Correo;
            dto.Username = u.Usuario;
            dto.IsAdmin = u.Administrador;
            dto.IsSuspended = u.Suspendido;
            dto.CreatedAt = u.Fecha_Creacion;
            return dto;
        }).ToList();
    }

    public async Task<UserActionResult> CreateUserAsync(
        int requesterUserId,
        string email,
        string username,
        string password,
        bool isAdmin
        )
    {
        User? requester = await _userRepository.GetByIdAsync(requesterUserId, CancellationToken.None);
        if (requester is null || requester.Suspendido || !requester.Administrador)
        {
            return new UserActionResult
            {
                Success = false,
                Message = "Solo un administrador activo puede crear usuarios."
            };
        }
        
        string cleanEmail = email?.Trim() ?? string.Empty;
        string cleanUsername = username?.Trim() ?? string.Empty;
        
        if (string.IsNullOrWhiteSpace(cleanEmail) || cleanEmail.Contains(' '))
        {
            return new UserActionResult { Success = false, Message = "Ingresa un correo válido sin espacios." };
        }
        
        if (string.IsNullOrWhiteSpace(cleanUsername))
        {
            return new UserActionResult { Success = false, Message = "Ingresa un nombre de usuario válido." };
        }
        
        if (string.IsNullOrEmpty(password))
        {
            return new UserActionResult { Success = false, Message = "La contraseña no puede estar vacía." };
        }
        
        try
        {
            var newUser = new User
            {
                Correo = cleanEmail,
                Usuario = cleanUsername,
                PasswordHash = PasswordVerifier.HashPassword(password),
                Administrador = isAdmin,
                Suspendido = false
            };
            
            int createdId = await _userRepository.CreateAsync(newUser, CancellationToken.None);
            return new UserActionResult
            {
                Success = true,
                Message = "Usuario creado correctamente.",
                UserId = createdId
            };
        }
        catch (SqlException ex) when (ex.Number is 2627 or 2601)
        {
            return new UserActionResult
            {
                Success = false,
                Message = "Ya existe un usuario con ese correo o nombre de usuario."
            };
        }
    }

    public async Task<UserActionResult> UpdateUserAsync(
        int requesterUserId,
        int targetUserId,
        string email,
        string username,
        string? newPassword,
        bool isAdmin,
        bool isSuspended
        )
    {
        User? requester = await _userRepository.GetByIdAsync(requesterUserId, CancellationToken.None);
        if (requester is null || requester.Suspendido)
        {
            return new UserActionResult { Success = false, Message = "Sesion no valida o suspendida." };
        }
        
        User? target = await _userRepository.GetByIdAsync(targetUserId, CancellationToken.None);
        if (target is null)
        {
            return new UserActionResult { Success = false, Message = "El usuario objetivo no existe." };
        }
        
        bool isSelfEdit = requester.Id_Usuario == target.Id_Usuario;
        if (!requester.Administrador && !isSelfEdit)
        {
            return new UserActionResult
            {
                Success = false,
                Message = "Solo puedes modificar tus propios datos."
            };
        }
        
        string cleanEmail = email?.Trim() ?? string.Empty;
        string cleanUsername = username?.Trim() ?? string.Empty;
        
        if (string.IsNullOrWhiteSpace(cleanEmail) || cleanEmail.Contains(' '))
        {
            return new UserActionResult { Success = false, Message = "Ingresa un correo válido sin espacios." };
        }
        
        if (string.IsNullOrWhiteSpace(cleanUsername))
        {
            return new UserActionResult { Success = false, Message = "Ingresa un nombre de usuario válido." };
        }
        
        bool finalIsAdmin = requester.Administrador ? isAdmin : target.Administrador;
        bool finalIsSuspended = requester.Administrador ? isSuspended : target.Suspendido;
        
        if (isSelfEdit && requester.Administrador && finalIsSuspended)
        {
            return new UserActionResult
            {
                Success = false,
                Message = "No puedes suspender tu propia cuenta de administrador."
            };
        }
        
        string? passwordHashToSave = null;
        if (!string.IsNullOrEmpty(newPassword))
        {
            passwordHashToSave = PasswordVerifier.HashPassword(newPassword);
        }
        
        try
        {
            bool updated = await _userRepository.UpdateAsync(
                targetUserId,
                cleanEmail,
                cleanUsername,
                finalIsAdmin,
                finalIsSuspended,
                passwordHashToSave,
                CancellationToken.None
                );
            
            return new UserActionResult
            {
                Success = updated,
                Message = updated ? "Usuario actualizado correctamente." : "No se pudo actualizar el usuario.",
                UserId = targetUserId
            };
        }
        catch (SqlException ex) when (ex.Number is 2627 or 2601)
        {
            return new UserActionResult
            {
                Success = false,
                Message = "Ya existe un usuario con ese correo o nombre de usuario."
            };
        }
    }

    public async Task<UserActionResult> SetUserSuspendedAsync(
        int requesterUserId,
        int targetUserId,
        bool isSuspended
        )
    {
        User? requester = await _userRepository.GetByIdAsync(requesterUserId, CancellationToken.None);
        if (requester is null || requester.Suspendido || !requester.Administrador)
        {
            return new UserActionResult
            {
                Success = false,
                Message = "Solo un administrador activo puede cambiar el estado de suspension."
            };
        }
        
        if (requesterUserId == targetUserId && isSuspended)
        {
            return new UserActionResult
            {
                Success = false,
                Message = "No puedes inhabilitar tu propia cuenta."
            };
        }
        
        bool updated = await _userRepository.SetSuspendedAsync(targetUserId, isSuspended, CancellationToken.None);
        return new UserActionResult
        {
            Success = updated,
            Message = updated
                ? (isSuspended ? "Usuario inhabilitado." : "Usuario habilitado.")
                : "No se encontro el usuario indicado.",
            UserId = targetUserId
        };
    }
}