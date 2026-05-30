# Draftly — Gmail AI Reply Agent

An AI-powered Gmail assistant that auto-generates context-aware email reply drafts using OpenAI GPT-4, built with ASP.NET Core 10 and Clean Architecture.

---

## 🏗️ Tech Stack

| Layer | Technology |
|-------|-----------|
| API Framework | ASP.NET Core 10 Web API |
| Language | C# (.NET 10) |
| Database | PostgreSQL 16 + EF Core |
| Auth | Gmail OAuth2 + JWT |
| AI | OpenAI GPT-4o |
| Background Jobs | Hangfire + Redis |
| Containerization | Docker + Docker Compose |
| API Docs | Swagger / OpenAPI |

---

## 🚀 How to Run

### Prerequisites
- Docker Desktop installed and running
- Gmail API credentials (Google Cloud Console)
- OpenAI API key

### Step 1 — Clone the repo
```bash
git clone https://github.com/YOUR_USERNAME/Draftly-Gmail-AI-Agent.git
cd Draftly-Gmail-AI-Agent
```

### Step 2 — Create .env file
Create a `.env` file in the root folder:
```env
POSTGRES_DB=draftly
POSTGRES_USER=postgres
POSTGRES_PASSWORD=postgres123
GMAIL_CLIENT_ID=your_gmail_client_id
GMAIL_CLIENT_SECRET=your_gmail_client_secret
GMAIL_REDIRECT_URI=http://localhost:5000/api/auth/gmail/callback
OPENAI_API_KEY=sk-your-openai-key
JWT_SECRET=Draftly@SuperSecret#Key2024$MinThirtyTwo!
JWT_ISSUER=draftly-api
JWT_AUDIENCE=draftly-client
ENCRYPTION_KEY=Draftly@Encrypt#Key2024$
```

### Step 3 — Run with Docker
```bash
docker-compose up --build
```

### Step 4 — Open Swagger
Visit: http://localhost:5000/swagger

---

## 📡 API Endpoints

| Method | Endpoint | Description | Auth |
|--------|----------|-------------|------|
| GET | /api/auth/gmail/url | Get Gmail OAuth2 URL | ❌ |
| POST | /api/auth/gmail/callback | Exchange code for JWT | ❌ |
| GET | /api/emails/inbox | Fetch unread emails | ✅ JWT |
| POST | /api/drafts/generate | Generate AI draft | ✅ JWT |
| GET | /api/drafts | List all drafts | ✅ JWT |
| GET | /api/drafts/{id} | Get draft by ID | ✅ JWT |
| PATCH | /api/drafts/{id} | Approve/Edit/Reject | ✅ JWT |
| POST | /api/drafts/{id}/send | Send approved draft | ✅ JWT |
| GET | /api/drafts/{id}/history | Audit log | ✅ JWT |

---

## 🗄️ Database Schema

### Users
- Id, Email, Name, EncryptedAccessToken, EncryptedRefreshToken, TokenExpiresAt, StyleProfile

### EmailDrafts
- Id, UserId, GmailMessageId, GmailThreadId, SenderEmail, Subject, OriginalBody, GeneratedBody, EditedBody, Status, Tone, CreatedAt, SentAt

### DraftAuditLogs
- Id, DraftId, Action, Notes, Timestamp

---

## 🏛️ Architecture

Clean Architecture with 4 layers:
- **Draftly.Core** — Entities, Interfaces, Models (no dependencies)
- **Draftly.Application** — Business logic, DTOs, Services
- **Draftly.Infrastructure** — DB, Gmail API, OpenAI, Hangfire
- **Draftly.API** — Controllers, Middleware, Program.cs

---

## 🔒 Design Decisions

1. **Clean Architecture** — Core has zero external dependencies; easy to test and swap implementations
2. **OAuth2 tokens encrypted at rest** — AES-256 encryption before storing in PostgreSQL
3. **Hangfire for retries** — Failed email sends automatically retry with exponential backoff
4. **Style profiling** — OpenAI analyzes user's last 10 sent emails to match tone and phrasing
5. **Draft approval gate** — Only Approved/Edited drafts can be sent; prevents accidental sends
6. **Auto-migration** — EF Core migrations run on startup; no manual DB setup needed

---

## 👤 Author
**Mujjammil Mulla** | BEL C15 | mujjumulla12@gmail.com