# Medical Provider Directory

A full-stack web application for managing a medical provider directory with AI-generated images. Built with **C# / ASP.NET Core 8**, **SQL Server**, and **React + Tailwind CSS** — all served from a single application.

## All-in-One Architecture

Everything runs from a single `dotnet run` command. The React frontends are embedded in the API project and served as static files.

```
http://localhost:5000/              → Public provider directory
http://localhost:5000/admin         → Admin panel
http://localhost:5000/api/...       → REST API
http://localhost:5000/swagger       → API documentation
http://localhost:5000/images/...    → Uploaded provider images
```

### Solution Structure

```
MedicalProviderDirectory.sln
├── src/
│   ├── MedicalProviderDirectory.Api/
│   │   ├── Controllers/            # 6 API controllers
│   │   ├── ClientApp/
│   │   │   ├── admin/              # React admin panel (builds to wwwroot/admin)
│   │   │   │   └── src/components/ # Login, Dashboard, CSV, Prompts, Images, Providers
│   │   │   └── public/             # React public directory (builds to wwwroot/public)
│   │   │       └── src/            # Search, browse, filter providers
│   │   ├── wwwroot/                # Built React output (auto-generated)
│   │   │   ├── admin/              # Admin SPA build output
│   │   │   └── public/             # Public SPA build output
│   │   ├── Program.cs              # Startup, DI, SPA routing, DB setup
│   │   └── appsettings.json        # Configuration
│   ├── MedicalProviderDirectory.Core/
│   │   ├── Models/                 # EF Core entity models
│   │   ├── DTOs/                   # Request/response DTOs
│   │   └── Services/               # CSV parser, prompt generator, image processor
│   └── MedicalProviderDirectory.Data/
│       ├── AppDbContext.cs          # EF Core context with full config
│       └── DbSeeder.cs             # Seeds admin user + specialties
└── sql/                            # Manual SQL Server scripts (alternative)
```

---

## Quick Start

### Prerequisites
- **Visual Studio 2022** (17.8+) or **.NET 8 SDK**
- **SQL Server** (LocalDB, Express, Developer, or Docker)
- **Node.js 18+** (for building the React frontends)

### 1. Open in Visual Studio

Open `MedicalProviderDirectory.sln`. All three projects will load, and the React source is visible under `ClientApp/` in Solution Explorer.

### 2. Configure the Database

The default connection string in `appsettings.json` uses **LocalDB**:
```
Server=(localdb)\mssqllocaldb;Database=ProviderDirectory;Trusted_Connection=True;...
```

**For SQL Server Express or full SQL Server**, update the connection string:
```
Server=localhost;Database=ProviderDirectory;Trusted_Connection=True;TrustServerCertificate=True;...
```

**For Docker SQL Server**, run `docker-compose up -d` and use:
```
Server=localhost,1433;Database=ProviderDirectory;User Id=sa;Password=YourStrong!Passw0rd;TrustServerCertificate=True;...
```

### 3. Build the React Frontends

```bash
cd src/MedicalProviderDirectory.Api/ClientApp/admin
npm install
npm run build

cd ../public
npm install
npm run build
```

This outputs built files to `wwwroot/admin/` and `wwwroot/public/`.

> **Note:** The `.csproj` is configured to build both React apps automatically during `dotnet build` if the `wwwroot` output doesn't exist yet. You can also trigger it manually.

### 4. Run the Application

**From Visual Studio:** Press F5 (or Ctrl+F5).

**From command line:**
```bash
cd src/MedicalProviderDirectory.Api
dotnet run
```

On first run, the app will:
- Create the `ProviderDirectory` database automatically
- Create all tables via EF Core
- Seed the admin user and 13 specialty groups

### 5. Access the Application

| URL | What |
|-----|------|
| http://localhost:5000/ | Public provider directory |
| http://localhost:5000/admin | Admin panel |
| http://localhost:5000/swagger | API documentation |

**Admin login:** `admin@example.com` / `ChangeMe123!`

---

## Development Workflow

### Hot Reload for React (Optional)

For faster React development with hot module replacement, run Vite dev servers separately:

```bash
# Terminal 1 - API
cd src/MedicalProviderDirectory.Api
dotnet run

# Terminal 2 - Admin with hot reload
cd src/MedicalProviderDirectory.Api/ClientApp/admin
npm run dev
# → http://localhost:3000/admin (proxies API calls to :5000)

# Terminal 3 - Public with hot reload
cd src/MedicalProviderDirectory.Api/ClientApp/public
npm run dev
# → http://localhost:3001 (proxies API calls to :5000)
```

### Production Build

For production, the React apps are pre-built and served as static files by ASP.NET Core:

```bash
dotnet publish -c Release -o ./publish
```

This will:
1. Build both React apps via npm
2. Output everything to a single `publish/` folder
3. The published app serves all three (API + Admin + Public) from one process

---

## Application Workflow

1. **Upload CSV** → Import NPPES provider data (admin panel)
2. **Generate Prompts** → Auto-create AI image prompts per provider
3. **Review Prompts** → Approve, edit, or reject prompts
4. **Generate Images** → Use prompts with ChatGPT/DALL-E externally
5. **Upload Images** → Batch upload files named by NPI (e.g., `1234567890.png`)
6. **Review Images** → Approve or reject uploaded images
7. **Publish** → Push approved providers to the public directory
8. **Browse** → Patients visit the public directory to find providers

---

## API Documentation

Swagger UI is available at `/swagger` when running in Development mode.

### Public Endpoints (No Auth)
| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/public/providers` | List published providers |
| GET | `/api/public/providers/{npi}` | Provider details |
| GET | `/api/public/specialties` | Specialty groups with counts |
| GET | `/api/public/search?q=term` | Search providers |
| GET | `/api/public/stats` | Directory statistics |

### Admin Endpoints (JWT Required)
| Method | Endpoint | Description |
|--------|----------|-------------|
| POST | `/api/auth/login` | Login |
| POST | `/api/auth/logout` | Logout |
| POST | `/api/providers/upload` | Upload NPPES CSV |
| GET | `/api/providers` | List all providers |
| POST | `/api/providers/publish` | Publish approved providers |
| POST | `/api/prompts/generate` | Generate image prompts |
| GET | `/api/prompts?status=pending` | List prompts by status |
| PUT | `/api/prompts/{id}/approve` | Approve prompt |
| POST | `/api/images/upload` | Upload images |
| PUT | `/api/images/{id}/approve` | Approve image |
| GET | `/api/dashboard` | Admin dashboard stats |

---

## Tech Stack

| Layer | Technology |
|-------|-----------|
| Backend | C# / ASP.NET Core 8 |
| Database | SQL Server (LocalDB / Express / Docker) |
| ORM | Entity Framework Core 8 |
| Auth | JWT Bearer + httpOnly cookies / BCrypt |
| CSV Parsing | CsvHelper |
| Image Processing | SixLabors.ImageSharp |
| API Docs | Swagger / Swashbuckle |
| Frontend | React 18 + Tailwind CSS + Vite |

---

## Configuration (appsettings.json)

| Setting | Description |
|---------|-------------|
| `ConnectionStrings:DefaultConnection` | SQL Server connection string |
| `Jwt:Secret` | JWT signing key (min 32 chars) |
| `Jwt:ExpiresInHours` | Token lifetime (default: 24) |
| `Admin:Email` | Initial admin email |
| `Admin:Password` | Initial admin password |
| `Upload:Directory` | Upload file root (default: `uploads`) |

---

## Deployment

### IIS
1. `dotnet publish -c Release -o ./publish`
2. Point IIS to the `publish` folder
3. Set up Application Pool for .NET 8
4. Configure connection string in environment variables

### Azure App Service
1. Publish from Visual Studio → Azure
2. Add Azure SQL database
3. Set connection string in App Settings

Everything runs as a single process — no separate frontend hosting required.
