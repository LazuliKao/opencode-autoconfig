module OpenCodeAutoconfig.Tests.Integration.EndToEndTests

open Xunit
open OpenCodeAutoconfig.Core.Types
open OpenCodeAutoconfig.Core.ModelFilter
open OpenCodeAutoconfig.Core.ConfigGenerator
open OpenCodeAutoconfig.TUI.App

// ─── Test Helpers ─────────────────────────────────────────────

let private makeEndpoint key name baseUrl =
    { key = key
      name = name
      npm = "@ai-sdk/openai-compatible"
      baseUrl = baseUrl
      apiKey = "sk-test-key"
      whitelist = [||]
      blacklist = [||] }

let private makeModel id ownedBy =
    { id = id
      ``object`` = "model"
      created = 0L
      owned_by = ownedBy }

let private modelsJson (models: (string * string) list) =
    let modelEntries =
        models
        |> List.map (fun (id, owner) ->
            $"{{\"id\":\"{id}\",\"object\":\"model\",\"created\":0,\"owned_by\":\"{owner}\"}}")
        |> String.concat ","
    $"{{\"object\":\"list\",\"data\":[{modelEntries}]}}"

// ─── Full Pipeline Tests ──────────────────────────────────────

[<Fact>]
let ``Full pipeline: parse → filter → generate produces valid config`` () =
    // Parse models from JSON
    let json = modelsJson [ ("gpt-4o", "openai"); ("claude-3", "anthropic"); ("gemini-pro", "google") ]
    let models = parseModelsResponse json
    Assert.Equal(3, models.Length)

    // Filter with whitelist
    let filtered = filterModels models [| "gpt-.*"; "claude-.*" |] [||]
    Assert.Equal(2, filtered.Length)

    // Generate config
    let endpoint = makeEndpoint "test-provider" "Test Provider" "https://api.test.com"
    let configContent = """{"model":"test-model","provider":{}}"""
    let result = generateConfig (fun _ _ -> None) (fun _ -> None) configContent [ (endpoint, filtered) ]

    // Verify output contains provider entries
    Assert.Contains("test-provider", result)
    Assert.Contains("gpt-4o", result)
    Assert.Contains("claude-3", result)
    Assert.DoesNotContain("gemini-pro", result)

[<Fact>]
let ``Full pipeline with multiple endpoints collects all models`` () =
    let json1 = modelsJson [ ("gpt-4o", "openai") ]
    let json2 = modelsJson [ ("claude-3", "anthropic") ]
    let models1 = parseModelsResponse json1
    let models2 = parseModelsResponse json2

    let ep1 = makeEndpoint "openai-ep" "OpenAI" "https://api.openai.com"
    let ep2 = makeEndpoint "anthropic-ep" "Anthropic" "https://api.anthropic.com"

    let configContent = """{"model":"test","provider":{}}"""
    let result =
        generateConfig (fun _ _ -> None) (fun _ -> None) configContent
            [ (ep1, models1); (ep2, models2) ]

    Assert.Contains("openai-ep", result)
    Assert.Contains("anthropic-ep", result)
    Assert.Contains("gpt-4o", result)
    Assert.Contains("claude-3", result)

// ─── Empty/Edge Case Tests ────────────────────────────────────

[<Fact>]
let ``Empty endpoints list produces config with empty provider section`` () =
    let configContent = """{"model":"test","provider":{}}"""
    let result = generateConfig (fun _ _ -> None) (fun _ -> None) configContent []
    Assert.NotNull(result)
    Assert.Contains("provider", result)

[<Fact>]
let ``Empty model list still produces valid provider entry`` () =
    let endpoint = makeEndpoint "empty-ep" "Empty Endpoint" "https://api.empty.com"
    let configContent = """{"model":"test","provider":{}}"""
    let result = generateConfig (fun _ _ -> None) (fun _ -> None) configContent [ (endpoint, [||]) ]
    Assert.Contains("empty-ep", result)

// ─── Whitelist/Blacklist Integration Tests ─────────────────────

[<Fact>]
let ``Whitelist only includes matching models end-to-end`` () =
    let json = modelsJson [ ("gpt-4o", "openai"); ("gpt-4-mini", "openai"); ("claude-3", "anthropic") ]
    let models = parseModelsResponse json
    let filtered = filterModels models [| "gpt-4o" |] [||]
    Assert.Single(filtered) |> ignore
    Assert.Equal("gpt-4o", filtered.[0].id)

[<Fact>]
let ``Blacklist excludes matching models end-to-end`` () =
    let json = modelsJson [ ("gpt-4o", "openai"); ("gpt-4-mini", "openai"); ("claude-3", "anthropic") ]
    let models = parseModelsResponse json
    let filtered = filterModels models [||] [| "gpt-.*" |]
    Assert.Single(filtered) |> ignore
    Assert.Equal("claude-3", filtered.[0].id)

[<Fact>]
let ``Combined whitelist and blacklist filters correctly`` () =
    let json = modelsJson [ ("gpt-4o", "openai"); ("gpt-4-mini", "openai"); ("gpt-3.5-turbo", "openai") ]
    let models = parseModelsResponse json
    // Whitelist all gpt, but blacklist gpt-3.5
    let filtered = filterModels models [| "gpt-.*" |] [| "gpt-3\\.5.*" |]
    Assert.Equal(2, filtered.Length)
    let ids = filtered |> Array.map (fun m -> m.id)
    Assert.Contains("gpt-4o", ids)
    Assert.Contains("gpt-4-mini", ids)

// ─── normalizeModelId Integration Tests ────────────────────────

[<Fact>]
let ``normalizeModelId handles slash-prefixed models`` () =
    Assert.Equal("gpt-4o", normalizeModelId "openai/gpt-4o")
    Assert.Equal("claude-3", normalizeModelId "anthropic/claude-3")

[<Fact>]
let ``normalizeModelId handles -low and -high suffixes`` () =
    Assert.Equal("gpt-5", normalizeModelId "gpt-5-low")
    Assert.Equal("gpt-5", normalizeModelId "gpt-5-high")

[<Fact>]
let ``normalizeModelId passes through plain IDs unchanged`` () =
    Assert.Equal("gpt-4o", normalizeModelId "gpt-4o")
    Assert.Equal("claude-3-sonnet", normalizeModelId "claude-3-sonnet")

// ─── requireFixContextOverflow Integration Tests ───────────────

[<Fact>]
let ``requireFixContextOverflow returns Fixed for mimo models`` () =
    let data = makeModel "mimo-test" "test"
    let info = { raw = Unchecked.defaultof<_>; id = "mimo-test"; name = "MiMo Test"; family = "mimo"
                 cost = { input = 0.0; output = 0.0 }; limit = { context = 128000; output = 16384 }
                 modalities = { input = []; output = [] }; reasoning = false; tool_call = false
                 open_weights = false; release_date = None }
    match requireFixContextOverflow data info with
    | Fixed n -> Assert.Equal(150000, n)
    | _ -> failwith "Expected Fixed 150000"

[<Fact>]
let ``requireFixContextOverflow returns DoubleOutput for gemini models`` () =
    let data = makeModel "gemini-pro" "google"
    let info = { raw = Unchecked.defaultof<_>; id = "gemini-pro"; name = "Gemini Pro"; family = "gemini"
                 cost = { input = 0.0; output = 0.0 }; limit = { context = 128000; output = 16384 }
                 modalities = { input = []; output = [] }; reasoning = false; tool_call = false
                 open_weights = false; release_date = None }
    match requireFixContextOverflow data info with
    | DoubleOutput -> ()
    | _ -> failwith "Expected DoubleOutput"

[<Fact>]
let ``requireFixContextOverflow returns Default for unknown models`` () =
    let data = makeModel "unknown-model" "test"
    let info = { raw = Unchecked.defaultof<_>; id = "unknown-model"; name = "Unknown Model"; family = "unknown"
                 cost = { input = 0.0; output = 0.0 }; limit = { context = 128000; output = 16384 }
                 modalities = { input = []; output = [] }; reasoning = false; tool_call = false
                 open_weights = false; release_date = None }
    match requireFixContextOverflow data info with
    | Default -> ()
    | _ -> failwith "Expected Default"

// ─── parseModelsResponse Edge Cases ────────────────────────────

[<Fact>]
let ``parseModelsResponse with empty data returns empty array`` () =
    let json = """{"object":"list","data":[]}"""
    let models = parseModelsResponse json
    Assert.Empty(models)

[<Fact>]
let ``parseModelsResponse preserves model metadata`` () =
    let json = modelsJson [ ("gpt-4o", "openai") ]
    let models = parseModelsResponse json
    Assert.Equal(1, models.Length)
    Assert.Equal("gpt-4o", models.[0].id)
    Assert.Equal("openai", models.[0].owned_by)
    Assert.Equal("model", models.[0].``object``)

// ─── generateConfig Preserves Existing Config ──────────────────

[<Fact>]
let ``generateConfig preserves non-provider sections`` () =
    let configContent = """{"model":"test-model","theme":"opencode","autoupdate":true,"provider":{}}"""
    let endpoint = makeEndpoint "test-ep" "Test" "https://api.test.com"
    let models = [| makeModel "gpt-4o" "openai" |]
    let result = generateConfig (fun _ _ -> None) (fun _ -> None) configContent [ (endpoint, models) ]

    Assert.Contains("\"model\":", result)
    Assert.Contains("test-model", result)
    Assert.Contains("\"theme\":", result)
    Assert.Contains("opencode", result)
