module OpenCodeAutoconfig.Tests.Core.ModelFilterTests

open Xunit
open OpenCodeAutoconfig.Core.Types
open OpenCodeAutoconfig.Core.ModelFilter

[<Fact>]
let ``filterModels with whitelist should include matching models`` () =
    let models =
        [| { id = "gpt-4o"; ``object`` = "model"; created = 0L; owned_by = "openai" }
           { id = "claude-3"; ``object`` = "model"; created = 0L; owned_by = "anthropic" }
           { id = "gemini-pro"; ``object`` = "model"; created = 0L; owned_by = "google" } |]

    let result = filterModels models [| "gpt-.*" |] [||]
    Assert.Single(result) |> ignore
    Assert.Equal("gpt-4o", result.[0].id)

[<Fact>]
let ``filterModels with blacklist should exclude matching models`` () =
    let models =
        [| { id = "gpt-4o"; ``object`` = "model"; created = 0L; owned_by = "openai" }
           { id = "claude-3"; ``object`` = "model"; created = 0L; owned_by = "anthropic" } |]

    let result = filterModels models [||] [| "gpt-.*" |]
    Assert.Single(result) |> ignore
    Assert.Equal("claude-3", result.[0].id)

[<Fact>]
let ``filterModels with empty lists should return all models`` () =
    let models =
        [| { id = "gpt-4o"; ``object`` = "model"; created = 0L; owned_by = "openai" }
           { id = "claude-3"; ``object`` = "model"; created = 0L; owned_by = "anthropic" } |]

    let result = filterModels models [||] [||]
    Assert.Equal(2, result.Length)

[<Fact>]
let ``filterModels with invalid regex should not crash`` () =
    let models =
        [| { id = "gpt-4o"; ``object`` = "model"; created = 0L; owned_by = "openai" } |]

    // Invalid regex pattern - should return all models (pattern doesn't match)
    let result = filterModels models [| "[invalid" |] [||]
    Assert.Empty(result)

[<Fact>]
let ``normalizeModelId should strip slash prefix`` () =
    Assert.Equal("gpt-4o", normalizeModelId "openai/gpt-4o")

[<Fact>]
let ``normalizeModelId should map known IDs`` () =
    // copilot/raptor-mini -> slash stripped to raptor-mini -> mapped to gpt-5-mini
    Assert.Equal("gpt-5-mini", normalizeModelId "copilot/raptor-mini")
    Assert.Equal("claude-sonnet-4-6", normalizeModelId "kiro-auto")

[<Fact>]
let ``normalizeModelId should strip -low and -high suffixes`` () =
    Assert.Equal("gpt-5", normalizeModelId "gpt-5-low")
    Assert.Equal("gpt-5", normalizeModelId "gpt-5-high")

[<Fact>]
let ``requireFixContextOverflow for mimo model should return Fixed`` () =
    let data = { id = "mimo-test"; ``object`` = "model"; created = 0L; owned_by = "test" }
    let info =
        { raw = Unchecked.defaultof<_>
          id = "mimo-test"
          name = "MiMo Test"
          family = "mimo"
          cost = { input = 0.0; output = 0.0 }
          limit = { context = 128000; output = 16384 }
          modalities = { input = []; output = [] }
          reasoning = false
          tool_call = false
          open_weights = false
          release_date = None }

    match requireFixContextOverflow data info with
    | Fixed n -> Assert.Equal(150000, n)
    | _ -> failwith "Expected Fixed 150000"

[<Fact>]
let ``requireFixContextOverflow for gemini model should return DoubleOutput`` () =
    let data = { id = "gemini-pro"; ``object`` = "model"; created = 0L; owned_by = "google" }
    let info =
        { raw = Unchecked.defaultof<_>
          id = "gemini-pro"
          name = "Gemini Pro"
          family = "gemini"
          cost = { input = 0.0; output = 0.0 }
          limit = { context = 128000; output = 16384 }
          modalities = { input = []; output = [] }
          reasoning = false
          tool_call = false
          open_weights = false
          release_date = None }

    match requireFixContextOverflow data info with
    | DoubleOutput -> ()
    | _ -> failwith "Expected DoubleOutput"
