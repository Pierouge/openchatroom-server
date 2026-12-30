public class UserAccessor()
{
  private User? User;

  // TODO: Remove this and switch to a scoped service instead
  public User? GetCurrentUser()
  {
    return User;
  }

  public void SetCurrentUser(User? user)
  {
    User = user;
  }
}
