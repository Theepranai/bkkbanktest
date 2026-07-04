using webapi.Models;
using webapi.Services;
using webapi.Repositories;

namespace webapi.Endpoints;

public static class UserEndpoints
{
    public static void MapUserEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/external/users", async (HttpClientService httpClientService, CancellationToken cancellationToken) =>
        {
            try
            {
                var externalUsers = await httpClientService.GetUsersAsync(cancellationToken);
                return Results.Ok(externalUsers);
            }
            catch (Exception)
            {
                return Results.StatusCode(StatusCodes.Status502BadGateway);
            }
        })
        .WithName("GetExternalUsers")
        .WithOpenApi();

        app.MapGet("/users", (IUserRepository repository) => 
            Results.Ok(repository.GetAll()))
        .WithName("GetUsers")
        .WithOpenApi();

        app.MapGet("/users/{userId:long}", (long userId, IUserRepository repository) =>
        {
            var user = repository.GetById(userId);
            return user is not null ? Results.Ok(user) : Results.NotFound();
        })
        .WithName("GetUserById")
        .WithOpenApi();

        app.MapPost("/users", (UserInput input, IUserRepository repository) =>
        {
            if (string.IsNullOrWhiteSpace(input.Name) ||
                string.IsNullOrWhiteSpace(input.Username) ||
                string.IsNullOrWhiteSpace(input.Email))
            {
                return Results.BadRequest("Name, Username, and Email are required.");
            }

            var newUser = repository.Add(input);
            return Results.Created($"/users/{newUser.Id}", newUser);
        })
        .WithName("CreateUser")
        .WithOpenApi();

        app.MapPut("/users/{userId:long}", (long userId, UserInput input, IUserRepository repository) =>
        {
            if (string.IsNullOrWhiteSpace(input.Name) ||
                string.IsNullOrWhiteSpace(input.Username) ||
                string.IsNullOrWhiteSpace(input.Email))
            {
                return Results.BadRequest("Name, Username, and Email are required.");
            }

            var updated = repository.Update(userId, input);
            return updated ? Results.NoContent() : Results.NotFound();
        })
        .WithName("UpdateUser")
        .WithOpenApi();

        app.MapDelete("/users/{userId:long}", (long userId, IUserRepository repository) =>
        {
            var deleted = repository.Delete(userId);
            return deleted ? Results.NoContent() : Results.NotFound();
        })
        .WithName("DeleteUser")
        .WithOpenApi();
    }
}
