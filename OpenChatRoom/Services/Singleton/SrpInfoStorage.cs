using System.Collections.Concurrent;

public interface ISrpInfoStorage
{
  public void AddEntry(string key, SrpInfoStorage.Data entry);
  public bool RemoveEntry(string key);
  public Task CleanDictionaryAsync(TimeSpan delay);
  public SrpInfoStorage.Data? GetEntry(string key);
}
public class SrpInfoStorage : ISrpInfoStorage
{
  private readonly ConcurrentDictionary<string, TimedData> loginDict = [];

  public void AddEntry(string key, Data entry)
  {
    // Add the time to the entry
    DateTime time = DateTime.UtcNow;
    long ticks = time.Ticks;
    string encoded = Convert.ToBase64String(BitConverter.GetBytes(ticks));

    loginDict[key] = new TimedData(entry, encoded);
  }

  public bool RemoveEntry(string key)
  {
    return loginDict.TryRemove(key, out _);
  }

  public async Task CleanDictionaryAsync(TimeSpan delay)
  {
    DateTime now = DateTime.UtcNow;
    foreach (KeyValuePair<string, TimedData> entry in loginDict)
    {
      string entryKey = entry.Key;
      TimedData entryValue = entry.Value;

      string timeString = entryValue.Time;
      byte[] timeBytes = Convert.FromBase64String(timeString);
      long decodedTicks = BitConverter.ToInt64(timeBytes, 0);
      DateTime time = new(decodedTicks, DateTimeKind.Utc);

      if (time > now || (now - time) > delay) loginDict.TryRemove(entryKey, out _);
    }

  }

  public Data? GetEntry(string key)
  {
    loginDict.TryGetValue(key, out TimedData? value);
    return value?.Data;
  }

  public record Data(
    string ServerSecretEphemeral,
    string ClientPublicEphemeral,
    string Salt,
    string Verifier
  );

  private record TimedData(
    Data Data,
    string Time
  );

}
