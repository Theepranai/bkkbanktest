namespace webapi.Domain.Users;

public interface IUserRepository
{
    IEnumerable<User> GetAll();
    User? GetById(long id);
    User Add(UserInput input);
    bool Update(long id, UserInput input);
    bool Delete(long id);
}
