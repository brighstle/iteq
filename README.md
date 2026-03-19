# ITEQ System - Milestone 1

## How to Run the API Locally

1. **Build the Solution:**
   - Open a terminal in the root folder and run:
     ```
     dotnet build
     ```
2. **Run the API:**
   - Navigate to `src/ITEQ.Server.Api` and run:
     ```
     dotnet run
     ```
   - By default, the API will listen on port 5401 (configurable in `C:\ProgramData\ITEQ\server.json`).

3. **Endpoints:**
   - `GET /health` — Returns `{ "status": "ok" }`
   - `GET /version` — Returns `{ "version": "<assembly version>" }`
   - `GET /db/ping` — Checks PostgreSQL connectivity (uses connection string from config)

4. **Configuration:**
   - Server config is loaded from: `C:\ProgramData\ITEQ\server.json`
   - If missing, defaults are used (see `ITEQServerConfig` in `Program.cs`).
   - Example config:
     ```json
     {
       "DbConnectionString": "Host=localhost;Port=5432;Database=iteq;Username=iteq;Password=iteq",
       "HttpPort": 5401,
       "LogPath": "C:\\ProgramData\\ITEQ\\Logs\\"
     }
     ```

5. **Logging:**
   - Rolling logs are written to: `C:\ProgramData\ITEQ\Logs\iteq-api-<date>.log`

6. **Expected Output:**
   - API responds to health/version/db endpoints.
   - Logs are created in the log path.
   - If PostgreSQL is not running, `/db/ping` returns an error.

---

**Next Steps:**
- Continue to Milestone 2: EF Core, Auth, RBAC, and initial schema.
