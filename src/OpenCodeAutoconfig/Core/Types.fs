module OpenCodeAutoconfig.Core.Types

open System.Text.Json

// From models.fsx — domain model types

type Cost = { input: float; output: float }

type Limit = { context: int; output: int }

type Modalities =
    { input: string list
      output: string list }

type ModelInfo =
    { raw: JsonElement
      id: string
      name: string
      family: string
      cost: Cost
      limit: Limit
      modalities: Modalities
      reasoning: bool
      tool_call: bool
      open_weights: bool
      release_date: string option }

// 推理参数类型
type ThinkingParams =
    { ``type``: string
      budgetTokens: int option }

type ModelOptions =
    { thinking: ThinkingParams option
      reasoningEffort: string option
      textVerbosity: string option
      reasoningSummary: string option
      ``include``: string list option }

type ModelVariant = { name: string; options: ModelOptions }

type ModelConfig =
    { options: ModelOptions option
      variants: ModelVariant list }

type VariantParams = ModelConfig option

type ProviderModels =
    { id: string
      name: string
      models: ModelInfo list }

// From fetch-models.fsx — config/API types

[<CLIMutable>]
type EndpointConfig =
    { key: string
      name: string
      npm: string
      baseUrl: string
      apiKey: string
      whitelist: string[]
      blacklist: string[] }

[<CLIMutable>]
type EnvConfig = { endpoints: EndpointConfig[] }

// Data models for API
[<CLIMutable>]
type ModelData =
    { id: string
      ``object``: string
      created: int64
      owned_by: string }

[<CLIMutable>]
type ModelsResponse =
    { ``object``: string
      data: ModelData[] }
