module OpenCodeAutoconfig.Core.Config

open System
open System.IO
open System.Text.Encodings.Web
open System.Text.Json
open System.Text.Json.Nodes
open OpenCodeAutoconfig.Core.Types

// JSON serialization options
let jsonOptions = JsonSerializerOptions()
jsonOptions.PropertyNameCaseInsensitive <- true
jsonOptions.WriteIndented <- true
jsonOptions.ReadCommentHandling <- JsonCommentHandling.Skip
jsonOptions.AllowTrailingCommas <- true
jsonOptions.Encoder <- JavaScriptEncoder.UnsafeRelaxedJsonEscaping // 避免中文字符被转义为\uXXXX

let docOptions =
    JsonDocumentOptions(CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true)

let nodeOptions = JsonNodeOptions()

/// Load configuration from env.json
let loadConfig (sourceDirectory: string) =
    let configPath = Path.Combine(sourceDirectory, "env.json")

    if not (File.Exists configPath) then
        failwith "env.json not found. Please create it based on env.json.example"

    let jsonContent = File.ReadAllText configPath
    JsonSerializer.Deserialize<EnvConfig>(jsonContent, jsonOptions)

/// Save configuration to env.json
let saveConfig (sourceDirectory: string) (config: EnvConfig) =
    let configPath = Path.Combine(sourceDirectory, "env.json")
    let jsonContent = JsonSerializer.Serialize(config, jsonOptions)
    File.WriteAllText(configPath, jsonContent)

/// Get user config path dynamically using environment variables for better compatibility
let getUserConfigPath () =
    let userProfile =
        match Environment.GetEnvironmentVariable "USERPROFILE" with
        | null
        | "" ->
            // Fallback to HOME for Unix-like systems
            match Environment.GetEnvironmentVariable "HOME" with
            | null
            | "" -> Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)
            | home -> home
        | profile -> profile

    let configDir = Path.Combine(userProfile, ".config", "opencode")

    // Try to find config file with either .jsonc or .json extension
    let jsoncPath = Path.Combine(configDir, "opencode.jsonc")
    let jsonPath = Path.Combine(configDir, "opencode.json")

    if File.Exists jsoncPath then
        Some jsoncPath
    elif File.Exists jsonPath then
        Some jsonPath
    else
        None
