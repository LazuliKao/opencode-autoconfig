# AGENTS.md - OpenCode Autoconfig Project

## Project Overview

This project manages OpenCode AI assistant configuration by fetching available AI models from various API endpoints and generating the `opencode.jsonc` configuration file. It includes both legacy F# scripts (.fsx) and a modern .NET 10 TUI application built with Terminal.Gui v2.

**Primary Language:** F# (.NET 10)  
**UI Framework:** Terminal.Gui v2.4.3  
**Configuration Format:** JSONC (JSON with Comments)  
**Purpose:** Automate OpenCode model configuration management

---

## Build & Run Commands

### Fetch Models (Main Operation)

```bash
# Option 1: Direct F# script execution
dotnet fsi fetch-models.fsx

# Option 2: Windows batch script
fetch-models.cmd
```

### TUI Dashboard (Recommended)

```bash
# Build and run the TUI application
dotnet run --project src/OpenCodeAutoconfig/OpenCodeAutoconfig.fsproj

# Or build the solution first
dotnet build OpenCodeAutoconfig.slnx
dotnet run --project src/OpenCodeAutoconfig/OpenCodeAutoconfig.fsproj
```

The TUI provides a split-pane dashboard interface:
- **Left pane**: Endpoint list (30% width)
- **Right top**: Model list with filtering (70% width, 60% height)
- **Right bottom**: Preview pane (70% width, 40% height)
- **Bottom**: Status bar and Generate button

### Running Tests

```bash
# Run all tests
dotnet test tests/OpenCodeAutoconfig.Tests/OpenCodeAutoconfig.Tests.fsproj

# Run with verbose output
dotnet test --verbosity normal
```

### Prerequisites

1. **.NET SDK** - Required to run F# scripts
   - Install via: https://dotnet.microsoft.com/download

2. **env.json** - Create from `env.json.example` with your API endpoints:
   ```json
   {
     "endpoints": [
       {
         "key": "home-openai",
         "name": "Home-OpenAI",
         "npm": "@ai-sdk/openai-compatible",
         "baseUrl": "https://your-api-url/v1",
         "apiKey": "your-api-key",
         "whitelist": ["gpt-.*", "claude-.*"],
         "blacklist": []
       }
     ]
   }
   ```

### Output

- Generates `opencode.jsonc` with model configurations from all endpoints
- Models are filtered by whitelist/blacklist regex patterns
- Copy output to `~/.config/opencode/opencode.jsonc` (Linux) or `%APPDATA%\opencode\opencode.jsonc` (Windows)

---

## Code Style Guidelines

### F# Script Conventions

**File Organization:**
- Type definitions at top (records, types)
- Module definitions for pure functions
- Main execution logic at bottom
- Use `//` for single-line comments, `(* ... *)` for block comments

**Naming:**
- PascalCase for types, modules, functions
- camelCase for local variables and function parameters
- Use descriptive names: `fetchModels` not `fm`
- Chinese comments OK for Chinese developers (project uses Chinese comments)

**Type Definitions:**
```fsharp
// Record types for structured data
type Cost = {
    input: float
    output: float
}

type ModelInfo = {
    raw: JsonElement
    id: string
    name: string
    family: string
}
```

**Functional Patterns:**
- Use pattern matching for conditionals
- Prefer pipeline operators (`|>`) for data transformation
- Use `Option` type for nullable values
- Avoid mutable state unless necessary

```fsharp
// Good: Pipeline with pattern matching
models
|> Array.filter (fun m -> m.id.StartsWith "gpt-")
|> Array.map (fun m -> m.id)

// Good: Pattern matching with Option
match parseJsonElement element key with
| Some el -> el.GetString()
| None -> defaultValue
```

**Async/Tasks:**
- Use `task { }` computation expression for async operations
- Use `async { }` for CPU-bound parallelism
- Always handle exceptions with try-catch

```fsharp
let fetchModels (baseUrl: string) (apiKey: string) =
    task {
        use client = new HttpClient()
        client.DefaultRequestHeaders.Add("Authorization", $"Bearer {apiKey}")
        let! response = client.GetAsync $"{baseUrl}/models"
        response.EnsureSuccessStatusCode() |> ignore
        let! content = response.Content.ReadAsStringAsync()
        return content
    }
```

---

## JSONC Configuration

### Structure

The `opencode.jsonc` follows OpenCode's configuration schema:

```jsonc
{
  // Model settings
  "model": "kiro-claude-sonnet-4-5-thinking",
  "theme": "opencode",
  "autoupdate": true,

  // Agent-specific models
  "agent": {
    "title": { "model": "..." },
    "build": { "model": "..." },
    "explore": { "model": "..." },
    "plan": { "model": "..." }
  },

  // Plugins
  "plugin": [
    "oh-my-opencode@latest",
    "@tarquinen/opencode-dcp@latest"
  ],

  // MCP servers (Model Context Protocol)
  "mcp": {
    "playwright": { ... }
  },

  // API Providers
  "provider": {
    "home-openai": { ... },
    "home-google": { ... },
    "home-claude": { ... }
  }
}
```

### Model Entry Schema

Each model entry should include:
```jsonc
{
  "id": "model-id",
  "name": "Display Name",
  "family": "model-family",
  "attachment": true,
  "reasoning": true,
  "tool_call": true,
  "temperature": true,
  "cost": {
    "input": 0.0,
    "output": 0.0
  },
  "limit": {
    "context": 128000,
    "output": 16384
  }
}
```

---

## Error Handling

- Always wrap API calls in try-catch blocks
- Print meaningful error messages with context
- Use exit codes: 0 for success, 1 for failure
- Log warning for non-critical issues (missing optional data)

```fsharp
try
    // Operation
with
| ex ->
    printfn "Error: %s" ex.Message
    return 1
```

---

## Important Files

| File | Purpose |
|------|---------|
| `fetch-models.fsx` | Legacy script - fetches models from APIs |
| `models.fsx` | Legacy type definitions and model query logic |
| `OpenCodeAutoconfig.slnx` | .NET 10 solution file |
| `src/OpenCodeAutoconfig/` | TUI application source |
| `src/OpenCodeAutoconfig/Core/` | Domain logic modules (Types, Config, ApiClient, ModelFilter, ModelQuery, ConfigGenerator) |
| `src/OpenCodeAutoconfig/TUI/` | Terminal.Gui v2 UI modules (App, Dashboard, EndpointPane, ModelPane, PreviewPane, EnvEditor) |
| `tests/OpenCodeAutoconfig.Tests/` | xUnit test project |
| `opencode.jsonc` | Generated OpenCode configuration |
| `env.json` | API endpoint configuration (NOT committed) |
| `env.json.example` | Template for env.json |

---

## Git Workflow

**DO NOT COMMIT:**
- `env.json` - Contains API keys
- `opencode.jsonc` - Generated, user-specific config
- `.env` files

**Safe to version:**
- `fetch-models.fsx` - Main logic
- `models.fsx` - Type definitions
- `env.json.example` - Template
- This AGENTS.md

---

## Testing

The TUI project has comprehensive automated tests using xUnit:

```bash
# Run all tests (91 tests)
dotnet test tests/OpenCodeAutoconfig.Tests/OpenCodeAutoconfig.Tests.fsproj
```

Test coverage includes:
- Core type definitions and config loading
- Model filtering (whitelist/blacklist regex)
- Model ID normalization
- Config generation (provider replacement)
- Terminal.Gui v2 wrapper functions
- Dashboard, EndpointPane, ModelPane, PreviewPane, EnvEditor state transformations
- End-to-end integration tests

Legacy scripts can be verified manually:
1. Run `dotnet fsi fetch-models.fsx`
2. Verify `opencode.jsonc` is generated correctly
3. Copy to OpenCode config directory
