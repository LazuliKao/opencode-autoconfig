module OpenCodeAutoconfig.Tests.Core.TypesTests

open System
open System.Text.Json
open Xunit
open OpenCodeAutoconfig.Core.Types

[<Fact>]
let ``Cost record can be created`` () =
    let cost: Cost = { input = 0.001; output = 0.002 }
    Assert.Equal(0.001, cost.input)
    Assert.Equal(0.002, cost.output)

[<Fact>]
let ``EndpointConfig record can be created with CLIMutable`` () =
    let config =
        { key = "test-key"
          name = "Test"
          npm = "@ai-sdk/openai-compatible"
          baseUrl = "https://example.com/v1"
          apiKey = "sk-test"
          whitelist = [| "gpt-.*" |]
          blacklist = [||] }
    Assert.Equal("test-key", config.key)
    Assert.Equal("Test", config.name)
    Assert.Single(config.whitelist) |> ignore

[<Fact>]
let ``ModelData record can be created`` () =
    let data =
        { id = "gpt-4o"
          ``object`` = "model"
          created = 1234567890L
          owned_by = "openai" }
    Assert.Equal("gpt-4o", data.id)
    Assert.Equal(1234567890L, data.created)

[<Fact>]
let ``EnvConfig can be deserialized from JSON`` () =
    let json =
        """
        {
          "endpoints": [
            {
              "key": "home-openai",
              "name": "Home-OpenAI",
              "npm": "@ai-sdk/openai-compatible",
              "baseUrl": "https://api.example.com/v1",
              "apiKey": "sk-test",
              "whitelist": ["gpt-.*"],
              "blacklist": []
            }
          ]
        }
        """
    let config = JsonSerializer.Deserialize<EnvConfig>(json)
    Assert.NotNull(config)
    Assert.Single(config.endpoints) |> ignore
    Assert.Equal("home-openai", config.endpoints[0].key)
    Assert.Equal("https://api.example.com/v1", config.endpoints[0].baseUrl)
