# AgentLearn

AR remittance reconciliation agent built on .NET 8.

## Architecture

```
Agent
 ├── Context Gathering Engine   → Invoice, Email, Customer tools
 ├── Decision Engine            → LLM (Semantic Kernel) + rule guardrails
 ├── Action Engine              → ERP tool
 ├── Audit Logger               → timeline + SSE stream
 └── Escalation Engine          → review queue when confidence < 90%

Tools: Invoice | Email | ERP | Customer

Workflows: Reconciliation Workflow
```

## React UI

```bash
# Terminal 1 — API
cd src/AgentLearn.Api
dotnet run --launch-profile http

# Terminal 2 — UI
cd client
npm install
npm run dev
```

Open **http://localhost:5173**. Vite proxies `/api` to the backend on port 5011.

The UI includes:
- Reconciliation trigger form (payer + payment reference)
- Live agent timeline (SSE + replay)
- Decision panel (type, confidence bar, ERP document)
- Architecture reference (Agent / Tools / Workflows)

## Quick start (API only)

```bash
cd src/AgentLearn.Api
dotnet run
```

Open Swagger at `https://localhost:7xxx/swagger`.

### Run reconciliation (demo)

```http
POST /api/workflows/reconciliation
Content-Type: application/json

{
  "payerId": "acme",
  "paymentReference": "REM-2026-0618"
}
```

Expected timeline:

1. Queried Invoice System
2. Found 3 Open Invoices
3. Searched Email Archive
4. Found Remittance Advice
5. Decision: MULTI_INVOICE_MATCH, Confidence: 91%
6. Posted to ERP

### Stream live steps (SSE)

```
GET /api/workflows/{runId}/steps/stream
```

## Gemini LLM (tool orchestration)

When a Gemini API key is configured, **Gemini orchestrates the investigation** — it decides which tools to call, in what order, and when to apply payment or escalate. The rule engine is only used when Gemini is not configured.

Copy the example file and add your key (this file is gitignored):

```bash
copy src\AgentLearn.Api\appsettings.Development.example.json src\AgentLearn.Api\appsettings.Development.json
```

Edit **`src/AgentLearn.Api/appsettings.Development.json`**:

```json
"Gemini": {
  "Enabled": true,
  "ApiKey": "YOUR_GEMINI_API_KEY",
  "ModelId": "gemini-2.0-flash"
}
```

Get a key from [Google AI Studio](https://aistudio.google.com/apikey).

Environment variable alternative:

```bash
set Gemini__ApiKey=YOUR_GEMINI_API_KEY
dotnet run --project src/AgentLearn.Api
```

With Gemini enabled, the agent exposes these tools via Semantic Kernel function calling:

- Invoice, email, customer, and ERP lookup tools
- `finalize_decision` — structured decision output
- `apply_payment` / `escalate_for_review` — action tools

Every tool call is audited in `ToolCallAudits` and reflected on the timeline.

Without a Gemini key, the deterministic **rule engine** runs all six demo scenarios.

### Rate limits (429)

Gemini free tier limits requests per minute. Each investigation makes several LLM round-trips (one per tool batch). If you see **429 Too Many Requests**:

- Wait 30–60 seconds between investigations
- Increase `InterToolDelayMs` (e.g. `800`) in config
- Set `FallbackToRulesOnFailure: true` (default) — the workflow completes via the rule engine if Gemini is rate-limited
- Consider `gemini-2.0-flash-lite` for higher free-tier quotas

```json
"Gemini": {
  "MaxRetries": 4,
  "InitialRetryDelaySeconds": 2,
  "InterToolDelayMs": 500,
  "FallbackToRulesOnFailure": true
}
```

## Tests

```bash
dotnet test
```
