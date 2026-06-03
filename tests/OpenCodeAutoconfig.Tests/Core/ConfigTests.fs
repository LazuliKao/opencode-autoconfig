module OpenCodeAutoconfig.Tests.Core.ConfigTests

open System
open System.IO
open Xunit
open OpenCodeAutoconfig.Core.Config
open OpenCodeAutoconfig.Core.Types

[<Fact>]
let ``loadConfig with valid env.json should succeed`` () =
    let tempDir = Path.Combine(Path.GetTempPath(), "test-config-" + Guid.NewGuid().ToString("N"))
    Directory.CreateDirectory(tempDir) |> ignore

    try
        let json =
            """{
  "endpoints": [
    {
      "key": "test",
      "name": "Test",
      "npm": "@ai-sdk/openai-compatible",
      "baseUrl": "https://example.com/v1",
      "apiKey": "test-key",
      "whitelist": ["gpt-.*"],
      "blacklist": []
    }
  ]
}"""

        File.WriteAllText(Path.Combine(tempDir, "env.json"), json)
        let config = loadConfig tempDir
        Assert.NotNull(config)
        Assert.Single(config.endpoints) |> ignore
        Assert.Equal("test", config.endpoints.[0].key)
    finally
        Directory.Delete(tempDir, true)

[<Fact>]
let ``loadConfig with missing file should throw`` () =
    let tempDir = Path.Combine(Path.GetTempPath(), "test-config-" + Guid.NewGuid().ToString("N"))
    Directory.CreateDirectory(tempDir) |> ignore

    try
        Assert.ThrowsAny<exn>(fun () -> loadConfig tempDir |> ignore)
    finally
        Directory.Delete(tempDir, true)

[<Fact>]
let ``saveConfig and loadConfig round-trip should succeed`` () =
    let tempDir = Path.Combine(Path.GetTempPath(), "test-config-" + Guid.NewGuid().ToString("N"))
    Directory.CreateDirectory(tempDir) |> ignore

    try
        let original: EnvConfig =
            { endpoints =
                [| { key = "roundtrip"
                     name = "RoundTrip"
                     npm = "@ai-sdk/openai-compatible"
                     baseUrl = "https://example.com/v1"
                     apiKey = "key-123"
                     whitelist = [| "gpt-.*" |]
                     blacklist = [| ".*-old.*" |] } |] }

        saveConfig tempDir original
        let loaded = loadConfig tempDir
        Assert.Equal(original.endpoints.[0].key, loaded.endpoints.[0].key)
        Assert.Equal(original.endpoints.[0].name, loaded.endpoints.[0].name)
        Assert.Equal(original.endpoints.[0].apiKey, loaded.endpoints.[0].apiKey)
        Assert.Equal<string[]>(original.endpoints.[0].whitelist, loaded.endpoints.[0].whitelist)
        Assert.Equal<string[]>(original.endpoints.[0].blacklist, loaded.endpoints.[0].blacklist)
    finally
        Directory.Delete(tempDir, true)

[<Fact>]
let ``JSON options should handle comments and trailing commas`` () =
    let tempDir = Path.Combine(Path.GetTempPath(), "test-config-" + Guid.NewGuid().ToString("N"))
    Directory.CreateDirectory(tempDir) |> ignore

    try
        // JSON with comments and trailing commas — our options should handle this
        let json =
            """{
  // This is a comment
  "endpoints": [
    {
      "key": "test",
      "name": "Test",
      "npm": "@ai-sdk/openai-compatible",
      "baseUrl": "https://example.com/v1",
      "apiKey": "test-key", // trailing comma comment
      "whitelist": ["gpt-.*"],
      "blacklist": [] // trailing comma
    }, // trailing comma after element
  ]
}"""

        File.WriteAllText(Path.Combine(tempDir, "env.json"), json)
        let config = loadConfig tempDir
        Assert.NotNull(config)
        Assert.Single(config.endpoints) |> ignore
        Assert.Equal("test", config.endpoints.[0].key)
    finally
        Directory.Delete(tempDir, true)

[<Fact>]
let ``getUserConfigPath should return option type`` () =
    // Just verify it compiles and runs without throwing
    // The actual result depends on the system's home directory
    let result = getUserConfigPath ()
    // result is Option<string> - could be Some or None depending on whether config files exist
    match result with
    | Some path -> Assert.True(File.Exists path || (not (String.IsNullOrEmpty path)))
    | None -> () // Acceptable if no config file exists
