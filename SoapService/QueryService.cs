using Microsoft.Data.SqlClient;
using SoapService.Contracts;
using SoapService.Data;
using SoapService.Models;
using SoapService.Services;

namespace SoapService;

public sealed class QueryService(
    UserRepository userRepository,
    FruitRepository fruitRepository,
    TransactionRepository transactionRepository) : IQueryService
{
    private readonly UserRepository _userRepository = userRepository
                                                     ?? throw new ArgumentNullException(nameof(userRepository));
    private readonly FruitRepository _fruitRepository = fruitRepository
                                                       ?? throw new ArgumentNullException(nameof(fruitRepository));
    private readonly TransactionRepository _transactionRepository = transactionRepository
                                                                    ?? throw new ArgumentNullException(nameof(transactionRepository));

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

        return filtered.Select(u => new UserDto
        {
            IdUsuario = u.Id_Usuario,
            Email = u.Correo,
            Username = u.Usuario,
            IsAdmin = u.Administrador,
            IsSuspended = u.Suspendido,
            CreatedAt = u.Fecha_Creacion
        }).ToList();
    }

    public async Task<UserActionResult> CreateUserAsync(
        int requesterUserId,
        string email,
        string username,
        string password,
        bool isAdmin)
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
            return new UserActionResult { Success = false, Message = "Ingresa un correo válido sin espacios." };

        if (string.IsNullOrWhiteSpace(cleanUsername))
            return new UserActionResult { Success = false, Message = "Ingresa un nombre de usuario válido." };

        if (string.IsNullOrEmpty(password))
            return new UserActionResult { Success = false, Message = "La contraseña no puede estar vacía." };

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
        bool isSuspended)
    {
        User? requester = await _userRepository.GetByIdAsync(requesterUserId, CancellationToken.None);
        if (requester is null || requester.Suspendido)
            return new UserActionResult { Success = false, Message = "Sesion no valida o suspendida." };

        User? target = await _userRepository.GetByIdAsync(targetUserId, CancellationToken.None);
        if (target is null)
            return new UserActionResult { Success = false, Message = "El usuario objetivo no existe." };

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
            return new UserActionResult { Success = false, Message = "Ingresa un correo válido sin espacios." };

        if (string.IsNullOrWhiteSpace(cleanUsername))
            return new UserActionResult { Success = false, Message = "Ingresa un nombre de usuario válido." };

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

        string? passwordHashToSave = string.IsNullOrEmpty(newPassword)
            ? null
            : PasswordVerifier.HashPassword(newPassword);

        try
        {
            bool updated = await _userRepository.UpdateAsync(
                targetUserId,
                cleanEmail,
                cleanUsername,
                finalIsAdmin,
                finalIsSuspended,
                passwordHashToSave,
                CancellationToken.None);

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

    public async Task<List<FruitDto>> GetFruitsAsync(int requesterUserId)
    {
        User? requester = await _userRepository.GetByIdAsync(requesterUserId, CancellationToken.None);
        if (requester is null || requester.Suspendido)
            return [];

        return await _fruitRepository.GetAllAsync(CancellationToken.None);
    }

    public async Task<TransactionActionResult> ExecuteTransactionAsync(ExecuteTransactionRequest request)
    {
        if (request is null)
        {
            return new TransactionActionResult
            {
                Success = false,
                Message = "Solicitud de transaccion vacía."
            };
        }

        User? requester = await _userRepository.GetByIdAsync(request.RequesterUserId, CancellationToken.None);
        if (requester is null || requester.Suspendido)
        {
            return new TransactionActionResult
            {
                Success = false,
                Message = "Sesión no valida o suspendida."
            };
        }

        return await _transactionRepository.ExecuteOperationAsync(
            requester.Id_Usuario,
            requester.Administrador,
            request.TipoMovimiento,
            request.Nota,
            request.Items ?? [],
            CancellationToken.None
            );
    }

    public async Task<List<TransactionDto>> GetTransactionsAsync(int requesterUserId, int? filterByUserId = null)
    {
        User? requester = await _userRepository.GetByIdAsync(requesterUserId, CancellationToken.None);
        if (requester is null || requester.Suspendido)
            return [];

        // Usuario normal solo puede consultar sus propias transacciones ("Mis Transacciones");
        // el Admin puede ver globales (null) o filtrar por cualquier usuario.
        int? effectiveFilter = requester.Administrador
            ? filterByUserId
            : requester.Id_Usuario;

        return await _transactionRepository.GetTransactionsAsync(effectiveFilter, CancellationToken.None);
    }

    public async Task<TransactionActionResult> RefundCompleteTransactionAsync(
        int requesterUserId,
        int originalTransactionId,
        string? note
        )
    {
        User? requester = await _userRepository.GetByIdAsync(requesterUserId, CancellationToken.None);
        if (requester is null || requester.Suspendido)
        {
            return new TransactionActionResult
            {
                Success = false,
                Message = "Sesión no válida o suspendida."
            };
        }

        return await _transactionRepository.RefundCompleteTransactionAsync(
            requester.Id_Usuario,
            requester.Administrador,
            originalTransactionId,
            note,
            CancellationToken.None
            );
    }
    
    public async Task<FruitActionResult> CreateFruitAsync(
        int requesterUserId,
        string nombreFruta,
        decimal precioCaja,
        int existenciasIniciales = 0)
    {
        User? requester = await _userRepository.GetByIdAsync(requesterUserId, CancellationToken.None);
        if (requester is null || requester.Suspendido || !requester.Administrador)
        {
            return new FruitActionResult
            {
                Success = false,
                Message = "Solo un administrador activo puede registrar nuevas frutas."
            };
        }

        string cleanName = nombreFruta?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(cleanName))
        {
            return new FruitActionResult
            {
                Success = false,
                Message = "Ingresa un nombre de fruta valido."
            };
        }

        if (precioCaja < 0)
        {
            return new FruitActionResult
            {
                Success = false,
                Message = "El precio por caja no puede ser negativo."
            };
        }

        if (existenciasIniciales < 0)
        {
            return new FruitActionResult
            {
                Success = false,
                Message = "Las existencias iniciales no pueden ser negativas."
            };
        }

        try
        {
            int createdId = await _fruitRepository.CreateAsync(
                cleanName,
                precioCaja,
                existenciasIniciales,
                CancellationToken.None);

            return new FruitActionResult
            {
                Success = true,
                Message = $"Fruta '{cleanName}' registrada correctamente.",
                FruitId = createdId
            };
        }
        catch (SqlException ex) when (ex.Number is 2627 or 2601)
        {
            return new FruitActionResult
            {
                Success = false,
                Message = $"Ya existe una fruta registrada con el nombre '{cleanName}'."
            };
        }
        catch (SqlException ex)
        {
            return new FruitActionResult
            {
                Success = false,
                Message = $"Error de base de datos al crear la fruta: {ex.Message}"
            };
        }
    }
    
    public async Task<FruitActionResult> UpdateFruitPriceAsync(
        int requesterUserId,
        int fruitId,
        decimal newPrecioCaja)
    {
        User? requester = await _userRepository.GetByIdAsync(requesterUserId, CancellationToken.None);
        if (requester is null || requester.Suspendido || !requester.Administrador)
        {
            return new FruitActionResult
            {
                Success = false,
                Message = "Solo un administrador activo puede modificar el precio de catálogo."
            };
        }

        if (newPrecioCaja < 0)
        {
            return new FruitActionResult
            {
                Success = false,
                Message = "El precio por caja no puede ser negativo."
            };
        }

        bool updated = await _fruitRepository.UpdatePriceAsync(fruitId, newPrecioCaja, CancellationToken.None);
        return new FruitActionResult
        {
            Success = updated,
            Message = updated ? "Precio de lista actualizado." : "No se encontró la fruta indicada.",
            FruitId = fruitId
        };
    }

    public async Task<FruitActionResult> SetFruitSuspendedAsync(
        int requesterUserId,
        int fruitId,
        bool isSuspended)
    {
        User? requester = await _userRepository.GetByIdAsync(requesterUserId, CancellationToken.None);
        if (requester is null || requester.Suspendido || !requester.Administrador)
        {
            return new FruitActionResult
            {
                Success = false,
                Message = "Solo un administrador activo puede habilitar o inhabilitar frutas."
            };
        }

        bool updated = await _fruitRepository.SetSuspendedAsync(fruitId, isSuspended, CancellationToken.None);
        return new FruitActionResult
        {
            Success = updated,
            Message = updated
                ? (isSuspended ? "Fruta inhabilitada en catálogo." : "Fruta habilitada en catálogo.")
                : "No se encontró la fruta indicada.",
            FruitId = fruitId
        };
    }
}