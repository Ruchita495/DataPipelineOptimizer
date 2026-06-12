# Data Pipeline Optimizer

## Project Structure

```
DataPipelineOptimizer/
├── Database/
│   ├── 01_Schema.sql               ← Tables, indexes, indexed view
│   ├── 02_StoredProcedures.sql     ← 3 stored procedures
│   └── 03_SeedData.sql             ← Sample products & entries
│
├── API/
│   ├── Controllers/Controllers.cs  ← HTTP endpoints (3 controllers)
│   ├── Models/Models.cs            ← C# classes for DB tables
│   ├── DTOs/DTOs.cs                ← API request/response shapes
│   ├── Services/
│   │   ├── DataEntryService.cs     ← All DB access via Dapper
│   │   └── AnomalyDetectionService.cs ← ML z-score scoring
│   ├── Program.cs                  ← Startup + DI registration
│   ├── appsettings.json            ← Connection string
│   └── DataPipelineOptimizer.csproj
│
└── Frontend/
    └── index.html                  ← Dashboard (works offline in demo mode)
```

---

## How to Run

### Prerequisites
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [SQL Server Express](https://www.microsoft.com/en-us/sql-server/sql-server-downloads) (free)
- [SSMS](https://learn.microsoft.com/en-us/sql/ssms/download-sql-server-management-studio-ssms) (free)

### Step 1 — Database Setup

Open SSMS, connect to `localhost`, then run each file in order:

```
Database/01_Schema.sql          ← creates DataPipelineDB + all tables
Database/02_StoredProcedures.sql ← creates 3 stored procedures
Database/03_SeedData.sql         ← inserts sample products + entries
```

### Step 2 — API

```bash
cd API
dotnet restore
dotnet run
```

API starts at: `https://localhost:7000`  
Swagger UI at: `https://localhost:7000/swagger`

### Step 3 — Dashboard

Open `Frontend/index.html` in Chrome or Edge.  
Works in **demo mode** immediately. Once the API is running, it auto-connects.

---

## API Endpoints

| Method | URL | Description |
|--------|-----|-------------|
| GET | `/api/entries?count=50` | Recent pipeline records |
| POST | `/api/entries` | Submit new record (ML scores it) |
| GET | `/api/dashboard/stats?daysBack=30` | Summary stats + trend |
| GET | `/api/anomalies` | Open anomalies |
| PUT | `/api/anomalies/{id}/resolve` | Mark anomaly resolved |

---

## Common Errors & Fixes

**"A network-related error occurred while connecting to SQL Server"**  
→ SQL Server isn't running, or the instance name is wrong.  
→ Open SQL Server Configuration Manager, start the service.  
→ Check `appsettings.json` — change `Server=localhost` to your instance name (e.g. `Server=.\SQLEXPRESS`).

**"Login failed for user"**  
→ Change the connection string to use SQL auth:  
`Server=localhost;Database=DataPipelineDB;User Id=sa;Password=YourPassword;TrustServerCertificate=True;`

**"SSL connection error" on dotnet run**  
→ Run `dotnet dev-certs https --trust` once in terminal, then retry.

**Port already in use**  
→ Add to `appsettings.json`:
```json
"Urls": "http://localhost:5000"
```
And update `Frontend/index.html` line: `const API = 'http://localhost:5000/api';`
