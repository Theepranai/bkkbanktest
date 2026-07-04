using System.Collections.Concurrent;
using webapi.Models;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseHealthChecks("/health");

// User Management Data Store
var users = new ConcurrentDictionary<long, User>();
long nextId = 3;

// Seed Data
users.TryAdd(1, new User(1, "Leanne Graham", "Bret", "Sincere@april.biz", "1-770-736-8031 x56442", "hildegard.org"));
users.TryAdd(2, new User(2, "Ervin Howell", "Antonette", "Shanna@melissa.tv", "010-692-6593 x09125", "anastasia.net"));
users.TryAdd(3, new User(3, "Clementine Bauch", "Samantha", "Nathan@yesenia.net", "1-463-123-4447", "ramiro.info"));

// User Management Endpoints
app.MapGet("/users", () => Results.Ok(users.Values.OrderBy(u => u.Id)))
    .WithName("GetUsers")
    .WithOpenApi();

app.MapGet("/users/{userId:long}", (long userId) =>
{
    return users.TryGetValue(userId, out var user)
        ? Results.Ok(user)
        : Results.NotFound();
})
.WithName("GetUserById")
.WithOpenApi();

app.MapPost("/users", (UserInput input) =>
{
    if (string.IsNullOrWhiteSpace(input.Name) ||
        string.IsNullOrWhiteSpace(input.Username) ||
        string.IsNullOrWhiteSpace(input.Email))
    {
        return Results.BadRequest("Name, Username, and Email are required.");
    }

    var newId = System.Threading.Interlocked.Increment(ref nextId);
    var newUser = new User(newId, input.Name, input.Username, input.Email, input.Phone, input.Website);
    users.TryAdd(newId, newUser);
    return Results.Created($"/users/{newId}", newUser);
})
.WithName("CreateUser")
.WithOpenApi();

app.MapPut("/users/{userId:long}", (long userId, UserInput input) =>
{
    if (string.IsNullOrWhiteSpace(input.Name) ||
        string.IsNullOrWhiteSpace(input.Username) ||
        string.IsNullOrWhiteSpace(input.Email))
    {
        return Results.BadRequest("Name, Username, and Email are required.");
    }

    if (!users.TryGetValue(userId, out var existingUser))
    {
        return Results.NotFound();
    }

    var updatedUser = existingUser with
    {
        Name = input.Name,
        Username = input.Username,
        Email = input.Email,
        Phone = input.Phone,
        Website = input.Website
    };

    users[userId] = updatedUser;
    return Results.NoContent();
})
.WithName("UpdateUser")
.WithOpenApi();

app.MapDelete("/users/{userId:long}", (long userId) =>
{
    return users.TryRemove(userId, out _)
        ? Results.NoContent()
        : Results.NotFound();
})
.WithName("DeleteUser")
.WithOpenApi();

var summaries = new[]
{
    "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
};

app.MapGet("/weatherforecast", () =>
{
    var forecast =  Enumerable.Range(1, 5).Select(index =>
        new WeatherForecast
        (
            DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
            Random.Shared.Next(-20, 55),
            summaries[Random.Shared.Next(summaries.Length)]
        ))
        .ToArray();
    return forecast;
})
.WithName("GetWeatherForecast")
.WithOpenApi();

app.Run();

record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
{
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}

