using System;

namespace Desktop.Models;

public class User
{
    public int Id_Usuario { get; set; }
    public string Correo { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Usuario { get; set; } = string.Empty;
    public bool Administrador { get; set; }
    public bool Suspendido { get; set; }
    public DateTime Fecha_Creacion { get; set; }
}