using System.Data;
using System.IO;
using Mono.Data.Sqlite;
using UnityEngine;
using UnityEngine.SceneManagement;
using System;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using TMPro;




public class SQLiteTest : MonoBehaviour
{

    [Header("Campos de registro")]
    [SerializeField] private TMP_InputField inputNombre;
    [SerializeField] private TMP_InputField inputEmail;
    [SerializeField] private TMP_InputField inputUsuarioRegistro;
    [SerializeField] private TMP_InputField inputPasswordRegistro;

    [Header("Campos de login")]
    [SerializeField] private TMP_InputField inputUsuarioLogin;
    [SerializeField] private TMP_InputField inputPasswordLogin;

    [Header("Avisos")]
    [SerializeField] private GameObject avisoLogin;
    [SerializeField] private TMP_Text textoAvisoLogin;
    [SerializeField] private GameObject avisoRegistro;

    private void Start()
    {
        using (IDbConnection conexion = CrearConexion())
        {
            conexion.Open();

            using (IDbCommand comando = conexion.CreateCommand())
            {
                comando.CommandText = @"
                    CREATE TABLE IF NOT EXISTS Users (
                        UserID INTEGER PRIMARY KEY AUTOINCREMENT,
                        Username TEXT NOT NULL UNIQUE,
                        Password TEXT NOT NULL,
                        FullName TEXT NOT NULL,
                        Email TEXT NOT NULL
                    );";

                comando.ExecuteNonQuery();

                Debug.Log("La tabla Users está lista.");
            }
        }
    }
    private IDbConnection CrearConexion()
    {
        string dbUri = "URI=file:" + Path.Combine(
            Application.persistentDataPath, "usuarios.sqlite");

        return new SqliteConnection(dbUri);
    }
    // Método para registrar un nuevo usuario
    public void Registrar()
    {
        string nombre = inputNombre.text.Trim();// Eliminar espacios en blanco al inicio y al final de el nombre
        string email = inputEmail.text.Trim();// Eliminar espacios en blanco al inicio y al final de la dirección de correo electrónico
        string usuario = inputUsuarioRegistro.text.Trim();// Eliminar espacios en blanco al inicio y al final del nombre de usuario
        string password = inputPasswordRegistro.text;

        if (nombre == "" || email == "" || usuario == "" || password == "")
        {
            Debug.LogWarning("Rellena todos los campos.");// Verificar que todos los campos estén llenos
        }
        else if (!Regex.IsMatch(email, @"\A[^@\s]+@[^@\s]+\.[^@\s]+\z"))
        {
            Debug.LogWarning("Escribe un email válido.");// Verificar que el correo electrónico tenga un formato válido
        }
        else if (!Regex.IsMatch(password, @"\A[0-9]{8,}\z"))
        {
            Debug.LogWarning("La contraseña debe tener al menos 8 dígitos.");// Verificar que la contraseña tenga al menos 8 dígitos
        }
        else
        {
            using (IDbConnection conexion = CrearConexion())// Crear una conexión a la base de datos
            {
                conexion.Open();// Abrir la conexión a la base de datos

                using (IDbCommand comando = conexion.CreateCommand())// Crear un comando SQL para insertar un nuevo usuario
                {
                    comando.CommandText = @"
                    INSERT INTO Users (FullName, Email, Username, Password)
                    VALUES (@nombre, @email, @usuario, @password)
                    ON CONFLICT(Username) DO NOTHING;";// Evitar que se inserten usuarios con el mismo nombre de usuario

                    AnadirParametro(comando, "@nombre", nombre);
                    AnadirParametro(comando, "@email", email);
                    AnadirParametro(comando, "@usuario", usuario);
                    AnadirParametro(comando, "@password", CrearHash(password));

                    int filasInsertadas = comando.ExecuteNonQuery();

                    if (filasInsertadas == 1)
                    {
                        avisoRegistro.SetActive(true);
                    }
                    else
                    {
                        Debug.LogWarning("Ese usuario ya existe.");
                    }
                }
            }
        }
    }

    // Método auxiliar para añadir parámetros a un comando SQL
    private void AnadirParametro(IDbCommand comando, string nombre, string valor)
    {
        IDbDataParameter parametro = comando.CreateParameter();
        parametro.ParameterName = nombre;
        parametro.Value = valor;
        comando.Parameters.Add(parametro);
    }

    private string CrearHash(string password)// Método para crear un hash seguro de la contraseña
    {
        byte[] sal = new byte[16];

        using (var generador = RandomNumberGenerator.Create())
        {
            generador.GetBytes(sal);
        }

        const int iteraciones = 600000;
        byte[] hash = CalcularHash(password, sal, iteraciones);
        return $"{iteraciones}${Convert.ToBase64String(sal)}${Convert.ToBase64String(hash)}";

    }

    // Método para iniciar sesión
    public void IniciarSesion()
    {
        string usuario = inputUsuarioLogin.text.Trim();// Eliminar espacios en blanco al inicio y al final del nombre de usuario
        string password = inputPasswordLogin.text;

        if (usuario == "" || password == "")
        {
            MostrarAvisoLogin("Escribe tu usuario y contraseña.");// Verificar que el nombre de usuario y la contraseña no estén vacíos
        }
        else
        {
            string hashGuardado = null;// Variable para almacenar el hash de la contraseña guardada en la base de datos

            using (IDbConnection conexion = CrearConexion())// Crear una conexión a la base de datos
            {
                conexion.Open();// Abrir la conexión a la base de datos

                using (IDbCommand comando = conexion.CreateCommand())// Crear un comando SQL para buscar la contraseña guardada para el usuario
                {
                    // Busco la contraseña guardada para este usuario.
                    comando.CommandText = "SELECT Password FROM Users WHERE Username = @usuario;";//comparar el nombre de usuario con el nombre de usuario guardado en la base de datos
                    AnadirParametro(comando, "@usuario", usuario);// Añadir el parámetro del nombre de usuario al comando SQL

                    using (IDataReader lector = comando.ExecuteReader())// Ejecutar el comando SQL y leer el resultado
                    {
                        if (lector.Read())
                        {
                            hashGuardado = lector.GetString(0);// Obtener el hash de la contraseña guardada en la base de datos
                        }
                    }
                }
            }

            if (hashGuardado == null)
            {
                MostrarAvisoLogin("Usuario no encontrado.");// Verificar si el usuario existe en la base de datos
            }
            else if (PasswordCorrecta(password, hashGuardado))// Verificar si la contraseña ingresada coincide con el hash guardado
            {
                SceneManager.LoadScene("ZonaPrivada");
            }
            else
            {
                MostrarAvisoLogin("Contraseña incorrecta.");
            }
        }
    }

    private bool PasswordCorrecta(string password, string hashGuardado)// Método para verificar si la contraseña ingresada coincide con el hash guardado
    {
        string[] partes = hashGuardado.Split('$');// Dividir el hash guardado en sus partes: iteraciones, sal y hash esperado
        bool coincide = false;

        if (partes.Length == 3 && int.TryParse(partes[0], out int iteraciones)
            && iteraciones > 0 && iteraciones <= 600000)// Verificar que el hash guardado tenga el formato correcto y que las iteraciones sean válidas
        {
            try
            {
                // Uso la misma sal que guardé al registrar la cuenta.
                byte[] sal = Convert.FromBase64String(partes[1]);
                byte[] hashEsperado = Convert.FromBase64String(partes[2]);

                if (sal.Length == 16 && hashEsperado.Length == 32)
                {
                    byte[] hashActual = CalcularHash(password, sal, iteraciones);
                    coincide = CryptographicOperations.FixedTimeEquals(hashActual, hashEsperado);
                }
            }
            catch (FormatException)
            {
                Debug.LogWarning("La contraseña guardada tiene un formato incorrecto.");
            }
        }

        return coincide;
    }

    private byte[] CalcularHash(string password, byte[] sal, int iteraciones)
    {
        using (var pbkdf2 = new Rfc2898DeriveBytes(
            password, sal, iteraciones, HashAlgorithmName.SHA256))
        {
            return pbkdf2.GetBytes(32);
        }
    }

    // Método para mostrar un aviso de login
    private void MostrarAvisoLogin(string mensaje)
    {
        textoAvisoLogin.text = mensaje;
        avisoLogin.SetActive(true);
    }
}