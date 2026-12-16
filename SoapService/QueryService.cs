using CoreWCF;
using Microsoft.Data.SqlClient;

namespace SoapService;

public class QueryService : IQueryService {
    
    public static string ConnectionString =>
        "Example";
    
    private static string LoginQuery => "SELECT * FROM Usuarios WHERE Correo = {email} AND Contraseña = {password} ";
    
    public bool LoginHandler(string email, string password)
    {
        SqlConnection connection = new SqlConnection(ConnectionString);
        connection.Open();
        
        SqlCommand query = new SqlCommand(LoginQuery, connection);
        
        SqlDataReader reader = query.ExecuteReader();
        
        if (!reader.HasRows) { return false; }
        
        reader.Close();
        connection.Close();
        
        return true;
    }
}