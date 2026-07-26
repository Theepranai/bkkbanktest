using webapi.Domain.Users;

namespace webapi.Application.Users;

public record UserDto(long Id, string Name, string Username, string Email, string Phone, string Website);

public record UserEvent(
    string EventType,
    long UserId,
    UserDto? UserData,
    DateTime Timestamp
);
