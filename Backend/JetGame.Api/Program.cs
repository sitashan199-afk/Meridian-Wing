using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;

var builder = WebApplication.CreateBuilder(args);
string connectionString = builder.Configuration.GetConnectionString("JetGame")
    ?? throw new InvalidOperationException("The JetGame connection string is missing.");

builder.Services.AddScoped<IPasswordHasher<string>, PasswordHasher<string>>();

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "JetGame.Session";
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    });

builder.Services.AddAuthorization();

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/db-check", async (CancellationToken cancellationToken) =>
{
    await using var connection = new SqlConnection(connectionString);
    await connection.OpenAsync(cancellationToken);

    await using var command = new SqlCommand("SELECT COUNT(*) FROM dbo.Players;", connection);
    var playerCount = await command.ExecuteScalarAsync(cancellationToken);

    return Results.Ok(new { playerCount });
});

app.MapPost("/api/players/register", async (
    RegisterRequest request,
    IPasswordHasher<string> passwordHasher,
    CancellationToken cancellationToken) =>
{
    string? username = request.Username?.Trim();
    string? password = request.Password;

    if (string.IsNullOrEmpty(username) || username.Length > 50)
    {
        return Results.BadRequest(new { message = "Enter a username from 1 to 50 characters." });
    }

    if (string.IsNullOrWhiteSpace(password))
    {
        return Results.BadRequest(new { message = "Enter a password." });
    }

    if (password != request.ConfirmPassword)
    {
        return Results.BadRequest(new { message = "The passwords do not match." });
    }

    string passwordHash = passwordHasher.HashPassword(username, password);

    const string sql = """
        INSERT INTO dbo.Players (Username, PasswordHash)
        VALUES (@Username, @PasswordHash);
        """;

    await using var connection = new SqlConnection(connectionString);
    await connection.OpenAsync(cancellationToken);

    await using var command = new SqlCommand(sql, connection);
    command.Parameters.Add("@Username", SqlDbType.NVarChar, 50).Value = username;
    command.Parameters.Add("@PasswordHash", SqlDbType.NVarChar, 255).Value = passwordHash;

    try
    {
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
    catch (SqlException exception) when (exception.Number is 2601 or 2627)
    {
        return Results.Conflict(new { message = "That username is already taken." });
    }

    return Results.Json(new { username }, statusCode: StatusCodes.Status201Created);
});

app.MapPost("/api/players/login", async (
    LoginRequest request,
    IPasswordHasher<string> passwordHasher,
    HttpContext context,
    CancellationToken cancellationToken) =>
{
    string? username = request.Username?.Trim();
    string? password = request.Password;

    if (string.IsNullOrEmpty(username) || username.Length > 50 ||
        string.IsNullOrWhiteSpace(password))
    {
        return Results.Unauthorized();
    }

    const string sql = """
        SELECT Username, PasswordHash, MaxScore, PlayerId
        FROM dbo.Players
        WHERE Username = @Username;
        """;

    await using var connection = new SqlConnection(connectionString);
    await connection.OpenAsync(cancellationToken);

    await using var command = new SqlCommand(sql, connection);
    command.Parameters.Add("@Username", SqlDbType.NVarChar, 50).Value = username;

    await using var reader = await command.ExecuteReaderAsync(cancellationToken);
    if (!await reader.ReadAsync(cancellationToken))
    {
        return Results.Unauthorized();
    }

    string savedUsername = reader.GetString(0);
    string passwordHash = reader.GetString(1);

    if (passwordHasher.VerifyHashedPassword(savedUsername, passwordHash, password)
        == PasswordVerificationResult.Failed)
    {
        return Results.Unauthorized();
    }

    int maxScore = reader.GetInt32(2);
    int playerId = reader.GetInt32(3);

    var identity = new ClaimsIdentity(
        new[] { new Claim(ClaimTypes.NameIdentifier, playerId.ToString()) },
        CookieAuthenticationDefaults.AuthenticationScheme);

    await context.SignInAsync(new ClaimsPrincipal(identity));

    return Results.Ok(new { username = savedUsername, maxScore });
});

app.MapPut("/api/players/score", async (
    SaveScoreRequest request,
    ClaimsPrincipal user,
    CancellationToken cancellationToken) =>
{
    if (request.Score is not int score || score < 0)
    {
        return Results.BadRequest(new { message = "Enter a score of 0 or higher." });
    }

    if (!int.TryParse(user.FindFirst(ClaimTypes.NameIdentifier)?.Value, out int playerId))
    {
        return Results.Unauthorized();
    }

    const string sql = """
        UPDATE dbo.Players
        SET LastScore = @Score,
            MaxScore = CASE WHEN @Score > MaxScore THEN @Score ELSE MaxScore END
        OUTPUT INSERTED.LastScore, INSERTED.MaxScore
        WHERE PlayerId = @PlayerId;
        """;

    await using var connection = new SqlConnection(connectionString);
    await connection.OpenAsync(cancellationToken);

    await using var command = new SqlCommand(sql, connection);
    command.Parameters.Add("@Score", SqlDbType.Int).Value = score;
    command.Parameters.Add("@PlayerId", SqlDbType.Int).Value = playerId;

    await using var reader = await command.ExecuteReaderAsync(cancellationToken);
    if (!await reader.ReadAsync(cancellationToken))
    {
        return Results.NotFound();
    }

    return Results.Ok(new { lastScore = reader.GetInt32(0), maxScore = reader.GetInt32(1) });
}).RequireAuthorization();
app.MapPut("/api/players/max-score", async (
    SaveMaxScoreRequest request,
    ClaimsPrincipal user,
    CancellationToken cancellationToken) =>
{
    string? username = request.Username;

    if (request.Score is not int score || score < 0 ||
        string.IsNullOrEmpty(username) || username.Length > 50)
    {
        return Results.BadRequest(new { message = "Enter a valid username and score." });
    }

    if (!int.TryParse(user.FindFirst(ClaimTypes.NameIdentifier)?.Value, out int playerId))
    {
        return Results.Unauthorized();
    }

    const string sql = """
        UPDATE dbo.Players
        SET MaxScore = CASE WHEN @Score > MaxScore THEN @Score ELSE MaxScore END
        OUTPUT INSERTED.MaxScore
        WHERE PlayerId = @PlayerId AND Username = @Username;
        """;

    await using var connection = new SqlConnection(connectionString);
    await connection.OpenAsync(cancellationToken);

    await using var command = new SqlCommand(sql, connection);
    command.Parameters.Add("@Score", SqlDbType.Int).Value = score;
    command.Parameters.Add("@PlayerId", SqlDbType.Int).Value = playerId;
    command.Parameters.Add("@Username", SqlDbType.NVarChar, 50).Value = username;

    var result = await command.ExecuteScalarAsync(cancellationToken);
    return result is int maxScore
        ? Results.Ok(new { maxScore })
        : Results.NotFound();
}).RequireAuthorization();
app.Run();

record RegisterRequest(string? Username, string? Password, string? ConfirmPassword);

record LoginRequest(string? Username, string? Password);

record SaveScoreRequest(int? Score);

record SaveMaxScoreRequest(int? Score, string? Username);