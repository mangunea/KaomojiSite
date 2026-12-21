using KaomojiSite.Tests;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;

namespace KaomojiSite.Tests
{
    //start real app in memory at the throwaway database file
    //test never touches development database
    public class TestApp : WebApplicationFactory<Program>
    {
        private static readonly string DbPath =
            Path.Combine(Path.GetTempPath(), $"kaomoji-tests-{Guid.NewGuid():N}.db");

        // Runs once, before the app starts. An environment variable overrides
        // the connection string in appsettings.json.
        static TestApp()
        {
            Environment.SetEnvironmentVariable(
                "ConnectionStrings__Default", $"Data Source={DbPath}");
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (!disposing) return;

            // Release SQLite's file locks, then delete the temp database.
            SqliteConnection.ClearAllPools();
            foreach (var file in new[] { DbPath, DbPath + "-shm", DbPath + "-wal" })
            {
                try { File.Delete(file); } catch (IOException) { }
            }
        }
    }
}

// Makes every test class that joins the "app" collection share ONE app instance,
// so the app starts and seeds only once per test run.
[CollectionDefinition("app")]
public class AppCollection : ICollectionFixture<TestApp> { }
