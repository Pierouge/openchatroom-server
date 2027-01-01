using Microsoft.EntityFrameworkCore;

namespace OpenChatRoom.Tests.Helpers;

public static class TestDb
{
  // A unique InMemory database name per call so every context gets its own isolated store.
  public static AppDbContext Create()
  {
    DbContextOptions<AppDbContext> options = new DbContextOptionsBuilder<AppDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
        .Options;

    return new AppDbContext(options);
  }
}