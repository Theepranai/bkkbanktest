using webapi.Application.Users;
using webapi.Domain.Users;
using webapi.Endpoints.Filters;
using webapi.Infrastructure.Users;

namespace webapi.Endpoints;

public static class UserEndpoints
{
    public static void MapUserEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/external/users", async (JsonPlaceholderUserService externalUserService, CancellationToken cancellationToken) =>
        {
            try
            {
                var externalUsers = await externalUserService.GetUsersAsync(cancellationToken);
                return Results.Ok(externalUsers);
            }
            catch (Exception)
            {
                return Results.StatusCode(StatusCodes.Status502BadGateway);
            }
        })
        .WithName("GetExternalUsers")
        .WithOpenApi();

        app.MapGet("/users", async (IUserService userService, CancellationToken cancellationToken) =>
        {
            var users = await userService.GetAllUsersAsync(cancellationToken);
            return Results.Ok(users);
        })
        .WithName("GetUsers")
        .WithOpenApi();

        app.MapGet("/users/{userId:long}", async (long userId, IUserService userService, CancellationToken cancellationToken) =>
        {
            var user = await userService.GetUserByIdAsync(userId, cancellationToken);
            return user is not null ? Results.Ok(user) : Results.NotFound();
        })
        .WithName("GetUserById")
        .WithOpenApi();

        app.MapPost("/users", async (UserInput input, IUserService userService, CancellationToken cancellationToken) =>
        {
            var newUser = await userService.CreateUserAsync(input, cancellationToken);
            return Results.Created($"/users/{newUser.Id}", newUser);
        })
        .WithName("CreateUser")
        .AddEndpointFilter<ValidationFilter<UserInput>>()
        .WithOpenApi();

        app.MapPut("/users/{userId:long}", async (long userId, UserInput input, IUserService userService, CancellationToken cancellationToken) =>
        {
            var updated = await userService.UpdateUserAsync(userId, input, cancellationToken);
            return updated ? Results.NoContent() : Results.NotFound();
        })
        .WithName("UpdateUser")
        .AddEndpointFilter<ValidationFilter<UserInput>>()
        .WithOpenApi();

        app.MapDelete("/users/{userId:long}", async (long userId, IUserService userService, CancellationToken cancellationToken) =>
        {
            var deleted = await userService.DeleteUserAsync(userId, cancellationToken);
            return deleted ? Results.NoContent() : Results.NotFound();
        })
        .WithName("DeleteUser")
        .WithOpenApi();
    }
}
