namespace webapi.Domain.Users;

public record User(long Id, string Name, string Username, string Email, string Phone, string Website);
public record UserInput(string Name, string Username, string Email, string Phone, string Website);
