module OpenCodeAutoconfig.Core.ConfigGenerator

open System
open System.Text
open System.Text.Json
open System.Text.Json.Nodes
open OpenCodeAutoconfig.Core.Types
open OpenCodeAutoconfig.Core.Config
open OpenCodeAutoconfig.Core.ModelFilter

/// Set optional string value on a JsonObject
let setOptionalString (node: JsonObject) (key: string) (value: string option) =
    match value with
    | Some v -> node.[key] <- v
    | None -> ()

/// Set optional string list value on a JsonObject
let setOptionalStringList (node: JsonObject) (key: string) (value: string list option) =
    match value with
    | Some values ->
        let items = JsonArray()
        values |> List.iter items.Add
        node.[key] <- items
    | None -> ()

/// Build JSON node for model options
let buildModelOptionsNode (options: ModelOptions) =
    let optionsNode = JsonObject()

    match options.thinking with
    | Some thinking ->
        let thinkingNode = JsonObject()
        thinkingNode.["type"] <- thinking.``type``

        match thinking.budgetTokens with
        | Some budgetTokens -> thinkingNode.["budgetTokens"] <- budgetTokens
        | None -> ()

        optionsNode.["thinking"] <- thinkingNode
    | None -> ()

    setOptionalString optionsNode "reasoningEffort" options.reasoningEffort
    setOptionalString optionsNode "textVerbosity" options.textVerbosity
    setOptionalString optionsNode "reasoningSummary" options.reasoningSummary
    setOptionalStringList optionsNode "include" options.``include``
    optionsNode

/// Build JSON node for model variants
let buildVariantsNode (variants: ModelVariant list) =
    let variantsNode = JsonObject()

    variants
    |> List.iter (fun variant -> variantsNode.[variant.name] <- buildModelOptionsNode variant.options)

    variantsNode

/// Replace providers section in config using JsonNode
/// DI: queryModelWithPriority function parameter
let replaceProvidersInConfig
    (queryModelWithPriority: string -> float -> ModelInfo option)
    (getReasoningParams: ModelInfo -> VariantParams)
    (configContent: string)
    (endpoints: (EndpointConfig * ModelData[]) list)
    =
    try
        // Parse the original config
        let configNode = JsonNode.Parse(configContent, JsonNodeOptions(), docOptions)

        // Create new providers object
        let providersNode = JsonObject()

        for endpoint, models in endpoints do
            let providerKey = endpoint.key
            let providerNode = JsonObject()

            // Add name
            providerNode.["name"] <- endpoint.name
            providerNode.["npm"] <- endpoint.npm

            // Add options
            let optionsNode = JsonObject()

            match endpoint.npm with
            | "@ai-sdk/open-responses" -> optionsNode.["url"] <- endpoint.baseUrl + "/v1/responses"
            | "@ai-sdk/google" -> optionsNode.["baseURL"] <- endpoint.baseUrl + "/v1beta"
            | _ -> optionsNode.["baseURL"] <- endpoint.baseUrl + "/v1"

            optionsNode.["apiKey"] <- endpoint.apiKey
            providerNode.["options"] <- optionsNode

            // Add models
            let modelsNode = JsonObject()

            for model in models do
                let mutable modelNode = JsonObject()

                match queryModelWithPriority (normalizeModelId model.id) 0.75 with
                | Some info ->
                    modelNode <- JsonNode.Parse(info.raw.GetRawText(), JsonNodeOptions(), docOptions).AsObject()
                    modelNode.["id"] <- model.id

                    if
                        String.Equals(
                            info.name.Replace("-", " "),
                            model.id.Replace("-", " "),
                            StringComparison.OrdinalIgnoreCase
                        )
                    then
                        modelNode["name"] <- info.name
                    else
                        modelNode["name"] <- $"{info.name} ({model.id})"

                    modelNode.Remove "provider" |> ignore
                    modelNode.Remove "experimental" |> ignore

                    match requireFixContextOverflow model info with
                    | Default -> ()
                    | DoubleOutput ->
                        let originalCtx = modelNode.["limit"].["context"].AsValue().GetValue<int>()
                        let originalOutput = modelNode.["limit"].["output"].AsValue().GetValue<int>()
                        let limit = originalCtx * 2

                        printfn
                            "Original context: %d, output: %d for model %s (overflow: %b)"
                            originalCtx
                            originalOutput
                            model.id
                            (limit > originalCtx)

                        if originalCtx > 2 * originalOutput then
                            modelNode["limit"]["context"] <- limit
                    | Fixed limit ->
                        let originalCtx = modelNode.["limit"].["context"].AsValue().GetValue<int>()
                        let originalOutput = modelNode.["limit"].["output"].AsValue().GetValue<int>()

                        printfn
                            "Original context: %d, output: %d for model %s (overflow: %b)"
                            originalCtx
                            originalOutput
                            model.id
                            (limit > originalCtx)

                    match getReasoningParams info with
                    | Some rp ->
                        match rp.options with
                        | Some options ->
                            let optionsNode = buildModelOptionsNode options

                            if optionsNode.Count > 0 then
                                modelNode.["options"] <- optionsNode
                        | _ -> ()

                        match rp.variants with
                        | variants when not variants.IsEmpty -> modelNode.["variants"] <- buildVariantsNode variants
                        | _ -> ()
                    | None -> ()
                | None -> modelNode.["name"] <- model.id

                modelsNode.[model.id] <- modelNode

            providerNode.["models"] <- modelsNode

            providersNode.[providerKey] <- providerNode

        // Replace provider section in config
        configNode.AsObject().["provider"] <- providersNode

        // Serialize back to string
        configNode.ToJsonString jsonOptions
    with ex ->
        printfn "Error: Failed to process config: %s" ex.Message
        configContent

/// Map npm package name to OMP API identifier
let getOmpApiType (npm: string) =
    match npm with
    | "@ai-sdk/openai" -> "openai-responses"
    | "@ai-sdk/openai-compatible" -> "openai-completions"
    | "@ai-sdk/anthropic" -> "anthropic-messages"
    | "@ai-sdk/google" -> "google-generative-ai"
    | _ -> "openai-completions"

/// Generate OMP models.yml content from endpoint data
/// DI: queryModelWithPriority function parameter
let generateOmpModelsYml
    (queryModelWithPriority: string -> float -> ModelInfo option)
    (endpoints: (EndpointConfig * ModelData[]) list)
    =
    let sb = StringBuilder()

    sb.AppendLine "providers:" |> ignore

    for endpoint, models in endpoints do
        let apiType = getOmpApiType endpoint.npm
        sb.AppendLine $"  {endpoint.key}:" |> ignore
        sb.AppendLine $"    baseUrl: {endpoint.baseUrl}/v1" |> ignore
        sb.AppendLine $"    apiKey: {endpoint.apiKey}" |> ignore
        sb.AppendLine $"    api: {apiType}" |> ignore

        if models.Length > 0 then
            sb.AppendLine "    models:" |> ignore

            for model in models do
                sb.AppendLine $"      - id: {model.id}" |> ignore

                match queryModelWithPriority (normalizeModelId model.id) 0.75 with
                | Some info ->
                    sb.AppendLine $"        name: {info.name}" |> ignore
                    sb.AppendLine $"        reasoning: {info.reasoning.ToString().ToLower()}" |> ignore
                    let inputStr = info.modalities.input |> List.filter (fun m -> m = "text" || m = "image") |> String.concat ", "
                    sb.AppendLine $"        input: [{inputStr}]" |> ignore
                    sb.AppendLine $"        cost:" |> ignore
                    sb.AppendLine $"          input: {info.cost.input}" |> ignore
                    sb.AppendLine $"          output: {info.cost.output}" |> ignore
                    sb.AppendLine $"          cacheRead: 0" |> ignore
                    sb.AppendLine $"          cacheWrite: 0" |> ignore
                    sb.AppendLine $"        contextWindow: {info.limit.context}" |> ignore
                    sb.AppendLine $"        maxTokens: {info.limit.output}" |> ignore
                | None ->
                    sb.AppendLine $"        name: {model.id}" |> ignore
                    sb.AppendLine $"        reasoning: false" |> ignore
                    sb.AppendLine $"        input: [text]" |> ignore
                    sb.AppendLine $"        cost:" |> ignore
                    sb.AppendLine $"          input: 0" |> ignore
                    sb.AppendLine $"          output: 0" |> ignore
                    sb.AppendLine $"          cacheRead: 0" |> ignore
                    sb.AppendLine $"          cacheWrite: 0" |> ignore
                    sb.AppendLine $"        contextWindow: 128000" |> ignore
                    sb.AppendLine $"        maxTokens: 16384" |> ignore

    sb.ToString()
