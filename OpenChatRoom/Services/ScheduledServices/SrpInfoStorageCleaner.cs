public class SrpInfoStorageCleaner(ISrpInfoStorage srpInfoStorage) : BackgroundService
{
  private readonly PeriodicTimer timer = new(TimeSpan.FromMinutes(5));
  private readonly ISrpInfoStorage loginStorage = srpInfoStorage;

  private readonly TimeSpan timespan = TimeSpan.FromMinutes(2);

  protected override async Task ExecuteAsync(CancellationToken stoppingToken)
  {
    while (await timer.WaitForNextTickAsync(stoppingToken))
    {
      try
      {
        await loginStorage.CleanDictionaryAsync(timespan);
      }
      catch (Exception) { }
    }
  }
}
