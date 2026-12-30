using System.Collections.Concurrent;

public interface IHubConnectionRegistry
{
  void Register(string connectionId, string userId);
  void Unregister(string connectionId);
  IEnumerable<string> GetConnectionsForUser(string userId);
}

public class HubConnectionRegistry : IHubConnectionRegistry
{
  private readonly ConcurrentDictionary<string, string> _connections = new();

  public void Register(string connectionId, string userId) =>
      _connections[connectionId] = userId;

  public void Unregister(string connectionId) =>
      _connections.TryRemove(connectionId, out _);

  public IEnumerable<string> GetConnectionsForUser(string userId) =>
      _connections.Where(kv => kv.Value == userId).Select(kv => kv.Key);
}
