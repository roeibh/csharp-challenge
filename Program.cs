using System;
using System.Collections.Generic;
using Microsoft.Data.Sqlite;
using System.Threading.Tasks;

namespace Arnica.Interview
{
    // =============================================================================
    // INTERVIEW CODING CHALLENGE
    // =============================================================================
    // 
    // Context: You're joining Arnica, a security startup. We run ~50,000 security
    // scans per day across customer repositories. This service fetches scan 
    // statistics for our dashboard.
    //
    // Task: This code has several bugs and performance issues. 
    //       1. Find and fix all the issues you can spot
    //       2. Explain why each issue is problematic
    //       3. If time permits, refactor for better performance
    //
    // You can run this code - the database is seeded with sample data.
    // Run with: dotnet run
    //
    // =============================================================================

    #region Models
    
    public class ScanStats
    {
        public int TotalScans { get; set; }
        public int AvgDurationMs { get; set; }
        public double FailureRate { get; set; }
        public List<RepoVulnCount> TopVulnerableRepos { get; set; } = new();
    }

    public class RepoVulnCount
    {
        public string Repo { get; set; } = "";
        public int Count { get; set; }
    }

    #endregion

    #region === YOUR TASK: FIX THIS CLASS ===

    public class ScanService
    {
        private readonly string _connectionString;

        public ScanService(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Retrieves scan statistics for the given date range.
        /// THIS METHOD HAS BUGS - FIND AND FIX THEM!
        /// </summary>
        public async Task<ScanStats> GetScanStatsAsync(DateTime startDate, DateTime endDate)
        {
            var stats = new ScanStats();

            using (var conn = new SqliteConnection(_connectionString))
            {
                conn.Open();

                // Get total scans
                var cmd1 = new SqliteCommand(
                    "SELECT COUNT(*) FROM Scans WHERE StartedAt >= '" + startDate.ToString("yyyy-MM-dd") +
                    "' AND StartedAt <= '" + endDate.ToString("yyyy-MM-dd") + "'", conn);
                stats.TotalScans = Convert.ToInt32(cmd1.ExecuteScalar());

                // Get average duration for completed scans
                var cmd2 = new SqliteCommand(
                    "SELECT AVG((julianday(CompletedAt) - julianday(StartedAt)) * 86400000) FROM Scans", conn);
                var avgResult = cmd2.ExecuteScalar();
                stats.AvgDurationMs = Convert.ToInt32(avgResult);

                // Get failure rate
                var cmd3 = new SqliteCommand("SELECT * FROM Scans", conn);
                var reader = cmd3.ExecuteReader();
                int failed = 0;
                int total = 0;
                while (reader.Read())
                {
                    total++;
                    if (reader["Status"].ToString() == "failed")
                        failed++;
                }
                stats.FailureRate = failed / total;

                // Get top vulnerable repos
                var cmd4 = new SqliteCommand(
                    "SELECT RepoName, SUM(VulnerabilitiesFound) as VulnCount " +
                    "FROM Scans GROUP BY RepoName ORDER BY VulnCount DESC", conn);
                var reader2 = cmd4.ExecuteReader();
                stats.TopVulnerableRepos = new List<RepoVulnCount>();
                while (reader2.Read())
                {
                    stats.TopVulnerableRepos.Add(new RepoVulnCount
                    {
                        Repo = reader2["RepoName"].ToString() ?? "",
                        Count = Convert.ToInt32(reader2["VulnCount"])
                    });
                }
            }

            return stats;
        }
    }

    #endregion

    #region Database Seeding (DO NOT MODIFY)

    public static class DatabaseSeeder
    {
        private static readonly string[] RepoNames = new[]
        {
            "acme/backend-api",
            "acme/frontend-app", 
            "acme/auth-service",
            "acme/payment-gateway",
            "acme/notification-service",
            "acme/data-pipeline",
            "acme/ml-models",
            "acme/infrastructure",
            "acme/mobile-ios",
            "acme/mobile-android",
            "widgets-corp/main-app",
            "widgets-corp/admin-portal",
            "widgets-corp/analytics",
            "techstart/mvp",
            "techstart/landing-page"
        };

        private static readonly string[] Statuses = new[] { "completed", "completed", "completed", "completed", "failed" }; // 80% success rate

        public static void SeedDatabase(string connectionString)
        {
            using var conn = new SqliteConnection(connectionString);
            conn.Open();

            // Create table
            var createTable = new SqliteCommand(@"
                CREATE TABLE IF NOT EXISTS Scans (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    RepoName TEXT NOT NULL,
                    StartedAt TEXT NOT NULL,
                    CompletedAt TEXT,
                    Status TEXT NOT NULL,
                    VulnerabilitiesFound INTEGER NOT NULL
                )", conn);
            createTable.ExecuteNonQuery();

            // Check if already seeded
            var countCmd = new SqliteCommand("SELECT COUNT(*) FROM Scans", conn);
            var count = Convert.ToInt32(countCmd.ExecuteScalar());
            if (count > 0)
            {
                Console.WriteLine($"Database already seeded with {count} records.");
                return;
            }

            Console.WriteLine("Seeding database with sample data...");

            var random = new Random(42); // Fixed seed for reproducibility
            var insertCmd = new SqliteCommand(@"
                INSERT INTO Scans (RepoName, StartedAt, CompletedAt, Status, VulnerabilitiesFound)
                VALUES (@repo, @started, @completed, @status, @vulns)", conn);

            // Generate 3 months of scan data
            var startDate = DateTime.Today.AddMonths(-3);
            var endDate = DateTime.Today;

            int totalInserted = 0;

            for (var date = startDate; date <= endDate; date = date.AddDays(1))
            {
                // 100-200 scans per day
                int scansToday = random.Next(100, 200);

                for (int i = 0; i < scansToday; i++)
                {
                    var repo = RepoNames[random.Next(RepoNames.Length)];
                    var status = Statuses[random.Next(Statuses.Length)];
                    
                    var scanStartHour = random.Next(0, 24);
                    var scanStartMinute = random.Next(0, 60);
                    var scanStart = date.AddHours(scanStartHour).AddMinutes(scanStartMinute);
                    
                    // Duration: 5-120 seconds for completed, null for some failed
                    DateTime? scanEnd = null;
                    if (status == "completed" || random.Next(10) > 2)
                    {
                        var durationSeconds = random.Next(5, 120);
                        scanEnd = scanStart.AddSeconds(durationSeconds);
                    }

                    // Vulnerabilities: 0-15, weighted toward lower numbers
                    // acme/payment-gateway and acme/auth-service have more vulns (legacy code!)
                    int vulns = random.Next(0, 5);
                    if (repo.Contains("payment") || repo.Contains("auth"))
                        vulns = random.Next(2, 15);

                    insertCmd.Parameters.Clear();
                    insertCmd.Parameters.AddWithValue("@repo", repo);
                    insertCmd.Parameters.AddWithValue("@started", scanStart.ToString("yyyy-MM-dd HH:mm:ss"));
                    insertCmd.Parameters.AddWithValue("@completed", scanEnd?.ToString("yyyy-MM-dd HH:mm:ss") ?? (object)DBNull.Value);
                    insertCmd.Parameters.AddWithValue("@status", status);
                    insertCmd.Parameters.AddWithValue("@vulns", vulns);
                    insertCmd.ExecuteNonQuery();

                    totalInserted++;
                }
            }

            Console.WriteLine($"Seeded {totalInserted} scan records.");

            // Show some stats about the seeded data
            var statsCmd = new SqliteCommand(@"
                SELECT 
                    COUNT(*) as total,
                    SUM(CASE WHEN Status = 'failed' THEN 1 ELSE 0 END) as failed,
                    SUM(VulnerabilitiesFound) as totalVulns
                FROM Scans", conn);
            
            using var statsReader = statsCmd.ExecuteReader();
            if (statsReader.Read())
            {
                Console.WriteLine($"  Total scans: {statsReader["total"]}");
                Console.WriteLine($"  Failed scans: {statsReader["failed"]}");
                Console.WriteLine($"  Total vulnerabilities: {statsReader["totalVulns"]}");
            }
        }
    }

    #endregion

    #region Main Program

    public class Program
    {
        public static async Task Main(string[] args)
        {
            const string DbPath = "scans.db";
            var connectionString = $"Data Source={DbPath}";

            // Seed the database
            DatabaseSeeder.SeedDatabase(connectionString);

            Console.WriteLine();
            Console.WriteLine("=".PadRight(60, '='));
            Console.WriteLine("Running GetScanStatsAsync...");
            Console.WriteLine("=".PadRight(60, '='));
            Console.WriteLine();

            var service = new ScanService(connectionString);

            // Query for last 7 days
            var endDate = DateTime.Today;
            var startDate = endDate.AddDays(-7);

            Console.WriteLine($"Querying stats from {startDate:yyyy-MM-dd} to {endDate:yyyy-MM-dd}");
            Console.WriteLine();

            try
            {
                var stats = await service.GetScanStatsAsync(startDate, endDate);

                Console.WriteLine("Results:");
                Console.WriteLine($"  Total Scans: {stats.TotalScans}");
                Console.WriteLine($"  Avg Duration: {stats.AvgDurationMs} ms");
                Console.WriteLine($"  Failure Rate: {stats.FailureRate:P2}");
                Console.WriteLine($"  Top Vulnerable Repos:");
                
                var topRepos = stats.TopVulnerableRepos.Take(5);
                foreach (var repo in topRepos)
                {
                    Console.WriteLine($"    - {repo.Repo}: {repo.Count} vulnerabilities");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"ERROR: {ex.GetType().Name}");
                Console.WriteLine($"Message: {ex.Message}");
                Console.WriteLine();
                Console.WriteLine("Hint: This is one of the bugs you need to fix!");
            }

            Console.WriteLine();
            Console.WriteLine("=".PadRight(60, '='));
            Console.WriteLine("Your task: Find and fix the bugs in ScanService.GetScanStatsAsync()");
            Console.WriteLine("=".PadRight(60, '='));
        }
    }

    #endregion
}
