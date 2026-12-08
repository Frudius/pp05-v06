using MySqlConnector;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
public record UserInput(string Login,string Password,string FullName,string Role,bool Blocked);
public record LoginInput(string Login,string Password,int[] Pieces);
public record LoginResult(bool Success,string Message,int? UserId=null,string? Role=null);
public static class Users
{
    public const string Wrong="Вы ввели неверный логин или пароль. Пожалуйста проверьте ещё раз введенные данные";
    public const string Blocked="Вы заблокированы. Обратитесь к администратору";
    public static string Hash(string password)
    {
        byte[] salt=RandomNumberGenerator.GetBytes(16);
        byte[] hash=Rfc2898DeriveBytes.Pbkdf2(password,salt,100000,HashAlgorithmName.SHA256,32);
        return $"100000:{Convert.ToBase64String(salt)}:{Convert.ToBase64String(hash)}";
    }
    public static bool Verify(string password,string value)
    {
        var v=value.Split(':');var actual=Rfc2898DeriveBytes.Pbkdf2(password,Convert.FromBase64String(v[1]),int.Parse(v[0]),HashAlgorithmName.SHA256,32);
        return CryptographicOperations.FixedTimeEquals(actual,Convert.FromBase64String(v[2]));
    }
    public static string Normalize(string login)=>login.Trim().ToLowerInvariant();
    static void Validate(UserInput u,bool passwordRequired)
    {
        if(!Regex.IsMatch(Normalize(u.Login),"^[a-z0-9_-]{4,64}$"))throw new ArgumentException("Логин: 4–64 латинских буквы, цифры, _ или -.");
        if((passwordRequired||u.Password.Length>0)&&u.Password.Length<8)throw new ArgumentException("Пароль: не менее 8 символов.");
        if(string.IsNullOrWhiteSpace(u.FullName)||u.FullName.Length>160)throw new ArgumentException("Заполнить имя (до 160 символов).");
        if(u.Role is not ("Administrator" or "User"))throw new ArgumentException("Неизвестная роль.");
    }
    public static int Add(MySqlConnection c, UserInput u)
{
    Validate(u, true);

    const string sql = """
        INSERT INTO users (login, password_hash, full_name, role, blocked)
        VALUES (@login, @hash, @name, @role, @blocked)
        """;

    using var command = Database.Cmd(c, sql,
        ("@login", Normalize(u.Login)),
        ("@hash", Hash(u.Password)),
        ("@name", u.FullName.Trim()),
        ("@role", u.Role),
        ("@blocked", u.Blocked));

    command.ExecuteNonQuery();
    return Convert.ToInt32(command.LastInsertedId);
}
public static void Edit(MySqlConnection c, int id, UserInput u)
{
    Validate(u, false);

    string? newHash = string.IsNullOrEmpty(u.Password)
        ? null
        : Hash(u.Password);

    const string sql = """
        UPDATE users
        SET login = @login,
            full_name = @name,
            role = @role,
            password_hash = COALESCE(@hash, password_hash),
            failed_attempts = IF(@blocked, failed_attempts, 0),
            blocked = @blocked
        WHERE id = @id
        """;

    Database.Exec(c, sql,
        ("@id", id),
        ("@login", Normalize(u.Login)),
        ("@name", u.FullName.Trim()),
        ("@role", u.Role),
        ("@hash", newHash),
        ("@blocked", u.Blocked));
}
    public static LoginResult Login(MySqlConnection c,LoginInput u,bool puzzleOk)
    {
        if (string.IsNullOrWhiteSpace(u.Login) || string.IsNullOrEmpty(u.Password))
{
    return new LoginResult(false, "Заполнить логин и пароль. Попытка не засчитана.");
}

using var tx = c.BeginTransaction();

var rows = Database.Rows(c, """
    SELECT id, password_hash, role, failed_attempts, blocked
    FROM users
    WHERE login = @login
    FOR UPDATE
    """, ("@login", Normalize(u.Login)));

if (rows.Count == 0)
{
    tx.Commit();
    return new LoginResult(false, Wrong);
}

var user = rows[0];
int id = Convert.ToInt32(user["id"]);

if (Convert.ToBoolean(user["blocked"]))
{
    tx.Commit();
    return new LoginResult(false, Blocked);
}

bool passwordOk = Verify(u.Password, (string)user["password_hash"]!);

if (passwordOk && puzzleOk)
{
    Database.Exec(c,
        "UPDATE users SET failed_attempts = 0 WHERE id = @id",
        ("@id", id));

    tx.Commit();
    return new LoginResult(true, "Вы успешно авторизовались", id, (string)user["role"]!);
}

int failures = Convert.ToInt32(user["failed_attempts"]) + 1;
bool blocked = failures >= 3;

Database.Exec(c, """
    UPDATE users
    SET failed_attempts = @failures, blocked = @blocked
    WHERE id = @id
    """, ("@failures", failures), ("@blocked", blocked), ("@id", id));

tx.Commit();

if (blocked)
{
    return new LoginResult(false, Blocked);
}

return new LoginResult(false, puzzleOk
    ? Wrong
    : "Пазл собран неверно. Поменять фрагменты местами и повторить вход.");
    }
}
