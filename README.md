# PantauLead — Sales Lead Attribution & CRM

A bilingual (Bahasa Indonesia / English) sales lead attribution and CRM tool for car trading companies. Built with Clean Architecture, featuring a RAG-powered sales assistant that can answer natural-language questions grounded in dealership data.

---

## ✨ Features

- **Campaign Management** — Create sources (Facebook, Google Ads, etc.), campaigns, and tracked links with unique slugs
- **Click Tracking** — `GET /r/{slug}` logs clicks (hashed IP, user agent) and 302-redirects with UTM parameters
- **Lead Capture** — `POST /api/leads` with deduplication by phone number (updates LastTouchClickId)
- **CRM Pipeline** — 6-stage Kanban board (New → Contacted → TestDrive → Negotiation → Won → Lost) with validated stage transitions
- **Deal Management** — Capture sale price and margin when a lead moves to Won
- **Dashboard** — Aggregated KPIs by source and campaign (cost-per-lead, cost-per-sale, first-touch vs last-touch)
- **Ad Spend Sync** — Background job pulls daily spend from Meta/Google Ads APIs (external campaign ID mapping)
- **RAG Sales Assistant** — Bilingual Q&A over lead notes and interactions using vector search (pgvector) + DeepSeek generation

---

## 🧱 Stack

| Layer | Technology |
|---|---|
| **Backend** | .NET 10, ASP.NET Core, MediatR CQRS, EF Core |
| **Database** | PostgreSQL 16 + pgvector extension |
| **Frontend** | React 18, TypeScript, Tailwind CSS v4, Vite |
| **Authentication** | JWT (symmetric key) |
| **Container** | Docker Compose (API, Client, DB) |
| **AI Embeddings** | HuggingFace Inference Endpoint (BAAI/bge-m3, 1024 dim) |
| **AI Generation** | DeepSeek Chat API (OpenAI-compatible) |

---

## 🚀 Quick Start

### Prerequisites

- Docker Desktop
- .NET 10 SDK (for local development)
- Node.js 20+ (for local frontend)
- HuggingFace API token ([get one free](https://huggingface.co/settings/tokens))
- DeepSeek API key ([get one free](https://platform.deepseek.com/api_keys))

### 1. Clone & Configure

```bash
git clone https://github.com/paulsonniro07/PantauLeadApp.git
cd PantauLeadApp
```

### 2. Set Environment Variables

Copy `.env` and fill in your API keys:

```bash
# Copy the existing .env (already has defaults for local dev)
# Edit these values:
HUGGINGFACE_APIKEY=hf_your_token_here
DEEPSEEK_APIKEY=sk_your_key_here
```

### 3. Run with Docker

```bash
docker compose up --build
```

This starts:
- **PostgreSQL 16 + pgvector** on port 5432
- **ASP.NET Core API** on port 8080
- **React Client** on port 3000

On first startup, the app will:
1. Apply EF Core migrations (create all tables)
2. Seed demo data (2 sources, 2 campaigns, 5 leads with bilingual notes)
3. Attempt to generate vector embeddings (logs warning if HuggingFace is unreachable)
4. Start serving at `http://localhost:8080`

### 4. Login

Open `http://localhost:3000` and login with:

| Field | Value |
|---|---|
| Email | `admin@pantaulead.com` |
| Password | `Admin@123456` |

---

## 📋 API Endpoints

### Auth
| Method | Route | Description |
|---|---|---|
| POST | `/api/auth/login` | Login → JWT token |
| GET | `/api/auth/me` | Current user info |

### Campaign Management
| Method | Route | Description |
|---|---|---|
| POST | `/api/sources` | Create source |
| GET | `/api/sources` | Paged list |
| GET | `/api/sources/dropdown` | Searchable dropdown `[{id, label}]` |
| POST | `/api/campaigns` | Create campaign |
| GET | `/api/campaigns` | Paged list with source name |
| POST | `/api/campaigns/{id}/tracked-links` | Generate tracked link (slug) |
| GET | `/api/tracked-links?salesRepId=` | List tracked links |
| POST | `/api/campaigns/{id}/external-mapping` | Set external campaign ID |

### Tracking + Lead Capture
| Method | Route | Description |
|---|---|---|
| GET | `/r/{slug}` | Log click + 302 redirect with UTM params |
| POST | `/api/leads` | Create lead (dedup by phone) |

### CRM Pipeline
| Method | Route | Description |
|---|---|---|
| GET | `/api/leads?stage=&source=` | Paged list with filters |
| PATCH | `/api/leads/{id}/stage` | Update stage (validated transitions) |
| POST | `/api/leads/{id}/deal` | Create deal (only when Stage=Won) |

### Dashboard
| Method | Route | Description |
|---|---|---|
| GET | `/api/dashboard/summary?from=&to=` | KPIs by source/campaign |

### RAG (AI Sales Assistant)
| Method | Route | Description |
|---|---|---|
| POST | `/api/rag/query` | Ask a natural-language question about leads |

---

## 🤖 RAG — AI Sales Assistant

The RAG feature lets you ask questions like:

- *"Siapa yang tertarik dengan Toyota Avanza?"* (Who's interested in Toyota Avanza?)
- *"Which customer is looking at Honda Civic?"*
- *"What was discussed with Budi Santoso?"*

### How It Works

```
User Question → Embed (bge-m3 via HuggingFace) or Keyword Fallback
                    ↓
         Vector search (cosine, K=8) + metadata filters
                    ↓
         If aggregation keywords detected → direct SQL query (NOT LLM)
                    ↓
         Assemble prompt with chunks + structured data
                    ↓
         Call DeepSeek → get grounded answer with [Lead #1234] citations
```

### API Key Setup

For the RAG to work, set these in your `.env`:

```env
# HuggingFace (for text embeddings)
HUGGINGFACE_APIKEY=hf_your_token
HUGGINGFACE_EMBEDDINGENDPOINT=https://api-inference.huggingface.co/models/BAAI/bge-m3

# DeepSeek (for answer generation)
DEEPSEEK_APIKEY=sk_your_key
DEEPSEEK_MODEL=deepseek-chat
```

> **Note:** If HuggingFace is unreachable from Docker, RAG falls back to keyword search automatically.

### Test RAG

```powershell
# Login
$token = (curl.exe -s -X POST http://localhost:8080/api/auth/login ^
  -H "Content-Type: application/json" ^
  -d '{\"email\":\"admin@pantaulead.com\",\"password\":\"Admin@123456\"}' | ConvertFrom-Json).token

# Ask in Bahasa
curl.exe -s -X POST http://localhost:8080/api/rag/query ^
  -H "Content-Type: application/json" ^
  -H "Authorization: Bearer $token" ^
  -d '{\"question\":\"Siapa yang tertarik dengan Toyota Avanza?\"}'

# Ask in English
curl.exe -s -X POST http://localhost:8080/api/rag/query ^
  -H "Content-Type: application/json" ^
  -H "Authorization: Bearer $token" ^
  -d '{\"question\":\"Which customer is looking at Honda Civic?\"}'
```

---

## 🐳 Docker Commands

```powershell
# Start everything
docker compose up --build

# Start in background
docker compose up -d --build

# View logs
docker compose logs -f api

# Stop
docker compose down

# Full reset (delete database volume)
docker compose down -v
```

---

## 🏗️ Architecture

```
PantauLead/
├── api/                         # ASP.NET Core API (Clean Architecture)
│   ├── src/
│   │   ├── PantauLead.Domain/   # Zero dependencies: Entities, Enums, BaseEntity
│   │   ├── PantauLead.Application/  # Depends on Domain: CQRS handlers, DTOs, Interfaces
│   │   ├── PantauLead.Infrastructure/ # EF Core, pgvector, AI services, Repositories
│   │   └── PantauLead.API/      # Controllers, Middleware, Program.cs
│   ├── migrations/              # EF Core migrations
│   ├── Dockerfile.api
│   └── migrate.ps1 / migrate.sh
├── client/                      # React 18 + TypeScript + Tailwind
│   ├── src/
│   │   ├── components/ui/       # Own component library (Button, Modal, etc.)
│   │   ├── contexts/            # AuthContext
│   │   ├── features/            # One folder per module
│   │   ├── hooks/               # usePermissions, useDebounce
│   │   ├── lib/                 # Axios instance with JWT interceptor
│   │   └── pages/               # Route-level components
│   ├── Dockerfile
│   └── nginx.conf
├── .env                         # Environment variables (gitignored)
├── docker-compose.yml
└── .clinerules                  # Cline AI agent rules
```

### Clean Architecture Layer Rules

| Layer | Depends On | Contains |
|---|---|---|
| **Domain** | Nothing | Entities, Enums, BaseEntity, PaginationFilter |
| **Application** | Domain only | CQRS handlers, DTOs, `IGenericRepository<T>`, service interfaces |
| **Infrastructure** | Application + Domain | EF Core DbContext, pgvector, AI service implementations, migrations |
| **API** | Application only | Controllers, Middleware, Program.cs |

---

## 📝 Database Migrations

```powershell
# PowerShell
cd api
$env:ConnectionStrings__DefaultConnection = "Host=localhost;Database=dbpantaulead;Username=postgres;Password=PantauLead*7799"
dotnet ef migrations add MigrationName --project src\PantauLead.Infrastructure --startup-project src\PantauLead.API --output-dir Persistence\Migrations

# Or use the script
.\migrate.ps1 MigrationName
```

---

## 🧪 Running Tests

```powershell
# API tests
cd api
dotnet test

# Frontend type-check
cd client
npx tsc --noEmit
```

---

## 🔑 Environment Variables

| Variable | Description | Default |
|---|---|---|
| `DB_NAME` | PostgreSQL database name | `dbpantaulead` |
| `DB_USER` | DB user | `postgres` |
| `DB_PASSWORD` | DB password | `PantauLead*7799` |
| `JWT_SECRET` | JWT signing key (min 32 chars) | `afc2952d1e91465cd4010340fad52e22` |
| `JWT_ISSUER` | JWT issuer | `http://localhost:8080` |
| `JWT_AUDIENCE` | JWT audience | `http://localhost:3000` |
| `JWT_EXPIRY_MINUTES` | Token expiry | `60` |
| `BOOTSTRAP_ADMIN_EMAIL` | Admin login email | `admin@pantaulead.com` |
| `BOOTSTRAP_ADMIN_PASSWORD` | Admin password | `Admin@123456` |
| `SEED_DATA` | Seed demo data on startup | `true` |
| `HUGGINGFACE_APIKEY` | HuggingFace API token | — |
| `HUGGINGFACE_EMBEDDINGENDPOINT` | Embedding model endpoint | `https://api-inference.huggingface.co/models/BAAI/bge-m3` |
| `DEEPSEEK_APIKEY` | DeepSeek API key | — |
| `DEEPSEEK_MODEL` | DeepSeek model name | `deepseek-chat` |

---

## 📄 License

MIT