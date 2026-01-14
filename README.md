# Arnica Interview - Coding Challenge

## Quick Start

### Prerequisites
- .NET 8 SDK (or .NET 6/7 will also work)

### Installation

**Windows (with winget):**
```bash
winget install Microsoft.DotNet.SDK.8
```

**macOS (with Homebrew):**
```bash
brew install dotnet@8
```

**Ubuntu/Debian:**
```bash
# Add Microsoft package repository
wget https://packages.microsoft.com/config/ubuntu/22.04/packages-microsoft-prod.deb -O packages-microsoft-prod.deb
sudo dpkg -i packages-microsoft-prod.deb
rm packages-microsoft-prod.deb

# Install SDK
sudo apt-get update
sudo apt-get install -y dotnet-sdk-8.0
```

**Or download directly from:**
https://dotnet.microsoft.com/download/dotnet/8.0

### Verify Installation
```bash
dotnet --version
# Should output: 8.x.x
```

---

## Running the Challenge

```bash
# Navigate to the project folder
cd csharp-challenge

# Restore packages (downloads SQLite)
dotnet restore

# Run the project
dotnet run
```

On first run, the database (`scans.db`) will be created and seeded with ~13,000 sample scan records spanning 3 months.

---

## Your Task

Open `Program.cs` and find the `ScanService` class (around line 47).

The `GetScanStatsAsync` method has **multiple bugs and performance issues**:

1. **Find all the bugs** - some will cause crashes, others produce wrong results
2. **Explain why each is problematic** - security, performance, correctness?
3. **Fix them** - make the code production-ready
4. **Bonus: Optimize** - can you reduce the number of queries?

### Hints
- Run the code first - what happens?
- Think about what this code does at scale (50,000 scans/day)
- Consider security implications
- Check if the results make sense

---

## Database Schema

The SQLite database contains one table:

```sql
CREATE TABLE Scans (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    RepoName TEXT NOT NULL,
    StartedAt TEXT NOT NULL,        -- ISO format: 'YYYY-MM-DD HH:MM:SS'
    CompletedAt TEXT,               -- NULL if scan crashed/running
    Status TEXT NOT NULL,           -- 'completed' or 'failed'
    VulnerabilitiesFound INTEGER NOT NULL
);
```

### Sample Data Characteristics
- ~13,000 total records (3 months, 100-200 scans/day)
- 15 different repositories
- ~20% failure rate
- `acme/payment-gateway` and `acme/auth-service` have more vulnerabilities (legacy code!)

---

## Useful Commands

```bash
# Run the project
dotnet run

# Clean and rebuild
dotnet clean && dotnet build

# Delete database to re-seed
rm scans.db && dotnet run

# Open SQLite database manually (if sqlite3 is installed)
sqlite3 scans.db
> SELECT COUNT(*) FROM Scans;
> SELECT * FROM Scans LIMIT 5;
> .quit
```

---

## Time Limit
- **25 minutes** for bug finding and fixes
- **5 minutes** for discussion of your approach

Good luck!
