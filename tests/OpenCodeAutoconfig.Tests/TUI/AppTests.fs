module OpenCodeAutoconfig.Tests.TUI.AppTests

open Xunit
open OpenCodeAutoconfig.TUI.App
open OpenCodeAutoconfig.Core.Types

let private makeEndpoint key name =
    { key = key
      name = name
      npm = "@ai-sdk/openai-compatible"
      baseUrl = "https://api.test.com"
      apiKey = "sk-test"
      whitelist = [||]
      blacklist = [||] }

let private makeModel id =
    { id = id
      ``object`` = "model"
      created = 0L
      owned_by = "test" }

// ─── loadEndpoints tests ────────────────────────────────────────

[<Fact>]
let ``loadEndpoints with missing config returns empty list`` () =
    let result = loadEndpoints "/nonexistent/path/to/dir"
    Assert.Empty(result)

// ─── parseModelsResponse tests ──────────────────────────────────

[<Fact>]
let ``parseModelsResponse parses model list from JSON`` () =
    let json = """{"object":"list","data":[{"id":"gpt-4","object":"model","created":0,"owned_by":"openai"}]}"""
    let models = parseModelsResponse json
    Assert.Equal(1, models.Length)
    Assert.Equal("gpt-4", models.[0].id)
    Assert.Equal("openai", models.[0].owned_by)

[<Fact>]
let ``parseModelsResponse with empty data returns empty array`` () =
    let json = """{"object":"list","data":[]}"""
    let models = parseModelsResponse json
    Assert.Empty(models)

[<Fact>]
let ``parseModelsResponse with multiple models returns all`` () =
    let json = """{"object":"list","data":[{"id":"gpt-4","object":"model","created":0,"owned_by":"openai"},{"id":"claude-3","object":"model","created":0,"owned_by":"anthropic"}]}"""
    let models = parseModelsResponse json
    Assert.Equal(2, models.Length)

// ─── generateConfig tests ───────────────────────────────────────

[<Fact>]
let ``generateConfig with empty endpoints returns config with empty provider section`` () =
    let configContent = """{"model":"test","provider":{}}"""
    let result = generateConfig (fun _ _ -> None) (fun _ -> None) configContent []
    Assert.NotNull(result)
    Assert.Contains("provider", result)

[<Fact>]
let ``generateConfig with endpoints produces provider entries`` () =
    let endpoint = makeEndpoint "test-ep" "Test Endpoint"
    let model = makeModel "gpt-4"
    let configContent = """{"model":"test","provider":{}}"""
    let result = generateConfig (fun _ _ -> None) (fun _ -> None) configContent [(endpoint, [| model |])]
    Assert.Contains("gpt-4", result)
    Assert.Contains("test-ep", result)
