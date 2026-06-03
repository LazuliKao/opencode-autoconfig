module OpenCodeAutoconfig.Core.ModelFilter

open System
open System.Text.RegularExpressions
open OpenCodeAutoconfig.Core.Types

/// Filter models based on whitelist and blacklist regex patterns
let filterModels (models: ModelData[]) (whitelist: string[]) (blacklist: string[]) =
    let matchesPattern (pattern: string) (text: string) =
        try
            Regex.IsMatch(text, pattern)
        with ex ->
            printfn "Warning: Invalid regex pattern '%s': %s" pattern ex.Message
            false

    let matchesAnyPattern (patterns: string[]) (text: string) =
        patterns |> Array.exists (fun pattern -> matchesPattern pattern text)

    models
    |> Array.filter (fun model ->
        // If whitelist is not empty, model must match at least one whitelist pattern
        let passesWhitelist =
            if whitelist.Length = 0 then
                true
            else
                matchesAnyPattern whitelist model.id

        // Model must not match any blacklist pattern
        let passesBlacklist =
            if blacklist.Length = 0 then
                true
            else
                not (matchesAnyPattern blacklist model.id)

        passesWhitelist && passesBlacklist)

/// Context overflow handling type
type ContextOverflowType =
    | Default
    | Fixed of int
    | DoubleOutput

/// Determine if a model needs context overflow fix
let requireFixContextOverflow (data: ModelData) (info: ModelInfo) =
    match info with
    | _ when info.name.Contains("mimo", StringComparison.OrdinalIgnoreCase) -> Fixed 150000
    | _ when info.name.Contains("gemini", StringComparison.OrdinalIgnoreCase) -> DoubleOutput
    | _ -> Default

/// Normalize model ID by removing prefixes and applying known mappings
let normalizeModelId (modelId: string) =
    let modelId =
        match modelId with
        | _ when modelId.Contains "/" -> modelId.Substring(modelId.LastIndexOf '/' + 1)
        | _ -> modelId

    match modelId with
    | "raptor-mini" -> "gpt-5-mini"
    | "kiro-auto" -> "claude-sonnet-4-6"
    | _ when modelId.EndsWith "-low" || modelId.EndsWith "-high" -> modelId.Substring(0, modelId.LastIndexOf '-')
    | _ when modelId.StartsWith "gemini-claude" -> modelId.Substring("gemini-".Length)
    | _ when modelId.StartsWith "kiro" -> modelId.Substring("kiro-".Length)
    | _ -> modelId
