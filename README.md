# Enterprise Knowledge Assistant (RAG) — WPF Desktop App

A production-structured **.NET 10** WPF desktop application implementing **Retrieval-Augmented Generation (RAG)** with **Clean Architecture**, **MVVM**, **Microsoft.Extensions.AI (MEAI)**, **SQLite + EF Core 10**, and a modern **WPF-UI** Obsidian Dark interface.

Employees can ingest controlled enterprise documents (`.pdf`, `.docx`, `.md`, `.txt`, `.json`), assign document-level access roles, ask natural-language questions, and inspect grounded answers alongside exact source citations (document title, section/page reference, relevance score, and snippet).

---

## Key Features

- **Multi-Format Document Ingestion**:
  - **PDF** (`.pdf`) via `PdfPig` with per-page extraction and page-number metadata.
  - **Word** (`.docx`) via `DocumentFormat.OpenXml` with heading-based section grouping.
  - **Markdown & Plain Text** (`.md`, `.markdown`, `.txt`) with Markdown heading section tracking.
  - **JSON** (`.json`) via `System.Text.Json`, splitting top-level array collections per item and flattening nested properties into readable key/value segments.
- **Atomic Re-indexing & Deletion**:
  - SHA-256 content hashing skips unchanged files unless **Re-index** is explicitly triggered.
  - Re-indexing atomically replaces both `DocumentChunks` and `VectorEntries` in SQLite so stale chunks are never left behind.
- **Document-Level Access Control**:
  - Documents can be restricted to specific roles (e.g., `HR`, `Finance`, `Engineering`, `Employee`) or left public (empty role list).
  - Permissions are enforced **before** vector retrieval (`GetAuthorizedDocumentIdsAsync` -> `IVectorStore.SearchAsync(..., allowedDocumentIds)`), ensuring unauthorized chunks are never retrieved or sent to the LLM.
- **Hybrid Semantic + Keyword Retrieval**:
  - Combines cosine similarity over embeddings with stop-word-filtered keyword overlap (`0.45 * semantic + 0.55 * keyword`).
  - Pre-narrows large corpora (> 1,500 chunks) in SQLite before vector scoring.
- **Provider-Neutral AI (`Microsoft.Extensions.AI`)**:
  - Supports **Ollama** (e.g., `qwen3.5:4b`), **OpenAI-compatible** endpoints (OpenAI, Foundry Local, LM Studio), and an offline **LocalDeterministic** fallback.
  - Chat and embedding providers can be configured independently (`Ai:Provider` and `Ai:EmbeddingProvider`).
  - Strict grounding system prompt treats retrieved `<context>` as untrusted data (prompt-injection defense) and returns *"I do not know"* when no authorized relevant context is found.
- **Modern WPF-UI Desktop Experience**:
  - Obsidian/Charcoal dark theme (`#0E0F12` / `#141519`) with WCAG AA/AAA verified text contrast.
  - Formatted Markdown rendering in chat messages (headings, bullets, **bold**, *italic*, inline `` `code` ``, fenced code blocks).
  - Auto-scrolling conversation list, cancellable async commands, and zero UI-thread blocking (`ScopedApplicationRunner` offloads SQLite/vector/embedding work from the Dispatcher).

---

## Architecture

The solution follows **Clean Architecture** with strict inward-pointing dependencies verified by automated architecture tests:

```text
EnterpriseKnowledgeAssistant/
├── src/
│   ├── EnterpriseKnowledgeAssistant.Domain/            # Entities, ValueObjects, Enums, DomainException (0 outward refs)
│   ├── EnterpriseKnowledgeAssistant.Application/       # Use cases, DTOs, Ports/Abstractions (refs Domain only)
│   ├── EnterpriseKnowledgeAssistant.Infrastructure/    # EF Core SQLite, VectorStore, Extractors, MEAI clients
│   └── EnterpriseKnowledgeAssistant.Presentation.Wpf/  # Generic Host composition root, MVVM ViewModels, WPF-UI Views
└── tests/
    ├── EnterpriseKnowledgeAssistant.Domain.Tests/
    ├── EnterpriseKnowledgeAssistant.Application.Tests/
    ├── EnterpriseKnowledgeAssistant.Infrastructure.Tests/
    ├── EnterpriseKnowledgeAssistant.Presentation.Tests/
    └── EnterpriseKnowledgeAssistant.Architecture.Tests/
```

---

## Getting Started

### Prerequisites
- **Windows 10 / 11** (required for `net10.0-windows` WPF target)
- **.NET 10 SDK** (`10.0.x` or later)
- *(Optional)* **Ollama** running locally if using a local LLM such as `qwen3.5:4b`

### 1. Clone & Build
```powershell
git clone <your-repo-url>
cd EnterpriseKnowledgeAssistant
dotnet build
```

### 2. Configure AI Provider
Edit `src/EnterpriseKnowledgeAssistant.Presentation.Wpf/appsettings.json`:

#### Option A: Local Ollama (Default configuration)
Ensure Ollama is running (`http://localhost:11434`) with your chat model pulled (e.g., `ollama pull qwen3.5:4b`):
```json
{
  "Storage": {
    "ConnectionString": "Data Source=knowledge_assistant.db"
  },
  "Ai": {
    "Provider": "Ollama",
    "EmbeddingProvider": "LocalDeterministic",
    "Endpoint": "http://localhost:11434",
    "ChatModel": "qwen3.5:4b",
    "EmbeddingModel": "nomic-embed-text",
    "RequestTimeoutSeconds": 120
  }
}
```
> **Note:** Models like `qwen3.5:4b` do not implement Ollama's `/api/embed` endpoint (`501 Not Implemented`). Keeping `EmbeddingProvider` set to `"LocalDeterministic"` uses fast offline feature-hashing embeddings alongside keyword matching. If you pull an embedding model (`ollama pull nomic-embed-text`), you can change `EmbeddingProvider` to `"Ollama"`.

#### Option B: Fully Offline Mode (No Ollama / No API Keys)
Set `"Provider": "LocalDeterministic"` and `"EmbeddingProvider": "LocalDeterministic"`.

#### Option C: OpenAI-Compatible Endpoint (OpenAI, Foundry Local, LM Studio)
Set `"Provider": "OpenAICompatible"`, `"Endpoint": "https://api.openai.com"`, and store your API key securely using .NET User Secrets or environment variables (never commit secrets to `appsettings.json`):
```powershell
dotnet user-secrets set "Ai:ApiKey" "sk-..." --project src/EnterpriseKnowledgeAssistant.Presentation.Wpf
```

### 3. Run the Application
```powershell
dotnet run --project src/EnterpriseKnowledgeAssistant.Presentation.Wpf
```

### 4. Run All Tests
```powershell
dotnet test
```

---

## Using the Application
1. **Upload Documents**: Enter comma-separated allowed roles (e.g., `Employee, HR`, or leave empty for public access) and click **Upload & Index...** to select `.pdf`, `.docx`, `.md`, `.txt`, or `.json` files.
2. **Ask Questions**: Type a question in the bottom chat box and press **Enter** or click **Ask**.
3. **Inspect Citations**: View grounded source documents, section/page references, relevance scores, and snippets in the **Grounded Citations** panel on the right.
4. **Test Access Control**: Switch **Active User Role** in the top-right dropdown (`Employee`, `HR`, `Finance`, `Engineering`, `Admin`) and re-ask questions to verify unauthorized documents are excluded.
5. **Re-index / Delete**: Select any document in **Knowledge Library** and click **Re-index** or **Delete**.

---

## Known Limitations

1. **No OCR for Scanned PDFs**: `PdfTextExtractor` extracts embedded text layers via `PdfPig`. Image-only/scanned PDFs without embedded text will produce no extractable chunks.
2. **In-Process SQLite Vector Search**: Embeddings are stored as `BLOB`s in SQLite and scored in-memory. For large corpora (> 1,500 chunks), `SqliteHybridVectorStore` pre-narrows candidates using SQLite `LIKE` on the top 4 longest non-stop query terms (falling back to a full scan if fewer than `topK` candidates match). Very large enterprise datasets (100k+ chunks) should migrate `IVectorStore` to a dedicated vector database (e.g., PostgreSQL `pgvector`, Qdrant, or Azure AI Search).
3. **LocalDeterministic Embeddings Are Lexical**: When `EmbeddingProvider` is `"LocalDeterministic"`, embeddings are 256-dimensional SHA-256 feature hashes of tokens and character trigrams. Synonyms without shared vocabulary rely on a dedicated neural embedding model (e.g., `nomic-embed-text` via Ollama or an OpenAI embedding model).
4. **Non-Streaming Chat Responses**: `IChatClient.GetResponseAsync` waits for the full completion before rendering the assistant bubble; streaming token-by-token updates (`GetStreamingResponseAsync`) are not yet wired into the UI.
5. **Simulated Desktop Role Switcher**: `InMemoryUserContextProvider` models role-based access control locally in the desktop session rather than integrating with an external identity provider (Entra ID / OIDC).
6. **Windows-Only Presentation**: `Presentation.Wpf` and `Presentation.Tests` target `net10.0-windows` and require Windows to build and run.
7. **Transitive NuGet Audit Warning (`NU1903`)**: `Microsoft.EntityFrameworkCore.Sqlite` 10.0.1 transitively references `SQLitePCLRaw.lib.e_sqlite3` 2.1.11, which triggers NuGet audit warning `NU1903` during restore/build.
