using Npgsql;
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapGet("/", () => Results.Ok(new
{
    application = "ChatApp API",
    status = "Running"
}));

app.MapGet("/api/messages", async (IConfiguration configuration) =>
{
    var connectionString =
        configuration.GetConnectionString("ChatApp");

    if (string.IsNullOrWhiteSpace(connectionString))
    {
        return Results.Problem(
            "Database connection is not configured.",
            statusCode: 500);
    }

    try
    {
        await using var connection =
            new NpgsqlConnection(connectionString);

        await connection.OpenAsync();

        const string sql = """
            SELECT id, user_name, message_text
            FROM messages
            ORDER BY id;
            """;

        await using var command = new NpgsqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync();

        var messages = new List<ChatMessage>();

        while (await reader.ReadAsync())
        {
            messages.Add(new ChatMessage(
                reader.GetInt64(0),
                reader.GetString(1),
                reader.GetString(2)));
        }

        return Results.Ok(messages);
    }
    catch (NpgsqlException)
    {
        return Results.Problem(
            "Unable to retrieve messages from the database.",
            statusCode: 503);
    }
});


app.MapPost("/api/messages", async (
    CreateMessageRequest request,
    IConfiguration configuration) =>
{
    if (string.IsNullOrWhiteSpace(request.User) ||
        string.IsNullOrWhiteSpace(request.Text))
    {
        return Results.BadRequest(new
        {
            error = "User and text are required."
        });
    }

    var connectionString =
        configuration.GetConnectionString("ChatApp");

    if (string.IsNullOrWhiteSpace(connectionString))
    {
        return Results.Problem(
            "Database connection is not configured.",
            statusCode: 500);
    }

    try
    {
        await using var connection =
            new NpgsqlConnection(connectionString);

        await connection.OpenAsync();

        const string sql = """
            INSERT INTO messages (user_name, message_text)
            VALUES (@user, @text)
            RETURNING id, user_name, message_text;
            """;

        await using var command = new NpgsqlCommand(sql, connection);

        command.Parameters.AddWithValue("user", request.User.Trim());
        command.Parameters.AddWithValue("text", request.Text.Trim());

        await using var reader = await command.ExecuteReaderAsync();
        await reader.ReadAsync();

        var message = new ChatMessage(
            reader.GetInt64(0),
            reader.GetString(1),
            reader.GetString(2));

        return Results.Created(
            $"/api/messages/{message.Id}",
            message);
    }
    catch (NpgsqlException)
    {
        return Results.Problem(
            "Unable to save the message to the database.",
            statusCode: 503);
    }
});


app.MapGet("/health/database", async (IConfiguration configuration) =>
{
    var connectionString =
        configuration.GetConnectionString("ChatApp");

    if (string.IsNullOrWhiteSpace(connectionString))
    {
        return Results.Problem(
            "Database connection is not configured.",
            statusCode: 500);
    }

    try
    {
        await using var connection =
            new NpgsqlConnection(connectionString);

        await connection.OpenAsync();

        await using var command =
            new NpgsqlCommand("SELECT 1", connection);

        await command.ExecuteScalarAsync();

        return Results.Ok(new
        {
            database = "Connected",
            status = "Healthy"
        });
    }
    catch (NpgsqlException)
    {
        return Results.Problem(
            "Database connection failed.",
            statusCode: 503);
    }
});

app.Run();

record ChatMessage(long Id, string User, string Text);

record CreateMessageRequest(string User, string Text);
