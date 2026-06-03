module OpenCodeAutoconfig.TUI.App

open System
open System.IO
open System.Net.Http
open System.Text.Json
open Terminal.Gui
open Terminal.Gui.App
open Terminal.Gui.Views
open Terminal.Gui.ViewBase
open OpenCodeAutoconfig.Core.Types
open OpenCodeAutoconfig.Core.Config
open OpenCodeAutoconfig.Core.ApiClient
open OpenCodeAutoconfig.Core.ModelFilter
open OpenCodeAutoconfig.Core.ModelQuery
open OpenCodeAutoconfig.Core.ConfigGenerator
open OpenCodeAutoconfig.TUI.EndpointPane
open OpenCodeAutoconfig.TUI.ModelPane
open OpenCodeAutoconfig.TUI.PreviewPane
open OpenCodeAutoconfig.TUI.EnvEditor
open OpenCodeAutoconfig.TUI.TerminalGui

// ─── Testable Pure Functions ────────────────────────────────────

/// Load endpoints from env.json in the given source directory.
/// Returns empty list if env.json is missing or invalid.
let loadEndpoints (sourceDir: string) : EndpointConfig list =
    try
        let config = loadConfig sourceDir
        Array.toList config.endpoints
    with ex ->
        eprintfn "Warning: Could not load env.json: %s" ex.Message
        []

/// Parse a models API JSON response string into a ModelData array.
let parseModelsResponse (json: string) : ModelData[] =
    let response = JsonSerializer.Deserialize<ModelsResponse>(json, jsonOptions)
    response.data

/// Fetch models from an endpoint's API and apply whitelist/blacklist filtering.
/// Blocking synchronous call — appropriate for TUI event handlers.
let fetchAndFilterModels (httpClient: HttpClient) (endpoint: EndpointConfig) : ModelData[] =
    let json = (fetchModels httpClient endpoint.baseUrl endpoint.apiKey).Result
    let models = parseModelsResponse json
    filterModels models endpoint.whitelist endpoint.blacklist

/// Generate opencode.jsonc content from the existing config and collected endpoint models.
/// Uses queryModelWithPriority and getReasoningParams for model enrichment.
let generateConfig
    (queryModelWithPriority: string -> float -> ModelInfo option)
    (getReasoningParams: ModelInfo -> VariantParams)
    (configContent: string)
    (endpointModels: (EndpointConfig * ModelData[]) list)
    : string =
    replaceProvidersInConfig queryModelWithPriority getReasoningParams configContent endpointModels

// ─── TUI Wiring Helpers ────────────────────────────────────────

/// Handle endpoint selection: fetch models from the selected endpoint,
/// update the model pane state and refresh the view.
let onEndpointSelected
    (httpClient: HttpClient)
    (collectedModels: (EndpointConfig * ModelData[]) list ref)
    (modelState: ModelPaneState ref)
    (statusLabel: Label)
    (updateModelView: unit -> unit)
    (endpoints: EndpointConfig list)
    (index: int)
    : unit =
    if index >= 0 && index < List.length endpoints then
        let endpoint = endpoints.[index]
        statusLabel.Text <- $"Fetching models from {endpoint.name}..."
        try
            let models = fetchAndFilterModels httpClient endpoint
            let modelList = Array.toList models
            modelState := { !modelState with models = modelList; filteredModels = modelList }
            // Deduplicate by endpoint key — replace if already collected
            let existing = !collectedModels |> List.filter (fun (ep, _) -> ep.key <> endpoint.key)
            collectedModels := (endpoint, models) :: existing
            updateModelView ()
            statusLabel.Text <- $"Loaded {modelList.Length} model(s) from {endpoint.name}"
        with ex ->
            statusLabel.Text <- $"Error fetching: {ex.Message}"

/// Handle model selection: generate a preview of the config for the selected model.
let onModelSelected
    (modelCache: IModelCache)
    (sourceDir: string)
    (collectedModels: (EndpointConfig * ModelData[]) list)
    (previewState: PreviewPaneState ref)
    (statusLabel: Label)
    (updatePreviewView: unit -> unit)
    (models: ModelData list)
    (index: int)
    : unit =
    if index >= 0 && index < List.length models then
        try
            let queryFn id threshold = queryModelWithPriority modelCache sourceDir id threshold
            let reasoningFn = getReasoningParams
            match getUserConfigPath () with
            | Some configPath ->
                let configContent = File.ReadAllText(configPath)
                let preview = generateConfig queryFn reasoningFn configContent collectedModels
                previewState := setContent preview !previewState
                updatePreviewView ()
            | None ->
                previewState := setContent "// No existing opencode config found. Generate one first." !previewState
                updatePreviewView ()
        with ex ->
            statusLabel.Text <- $"Preview error: {ex.Message}"

/// Generate opencode.jsonc and write it to disk.
let generateAndWrite
    (modelCache: IModelCache)
    (sourceDir: string)
    (collectedModels: (EndpointConfig * ModelData[]) list)
    (statusLabel: Label)
    : unit =
    if List.isEmpty collectedModels then
        statusLabel.Text <- "No models fetched yet. Select an endpoint first."
    else
        try
            let queryFn id threshold = queryModelWithPriority modelCache sourceDir id threshold
            let reasoningFn = getReasoningParams
            match getUserConfigPath () with
            | Some configPath ->
                let configContent = File.ReadAllText(configPath)
                let newConfig = generateConfig queryFn reasoningFn configContent collectedModels
                let outputPath = Path.Combine(sourceDir, "opencode.jsonc")
                File.WriteAllText(outputPath, newConfig)
                statusLabel.Text <- $"Generated: {outputPath}"
            | None ->
                statusLabel.Text <- "No existing opencode config found."
        with ex ->
            statusLabel.Text <- $"Generation error: {ex.Message}"

// ─── Main TUI Entry Point ──────────────────────────────────────

/// Run the complete TUI application.
/// Loads config, creates dashboard with all panes, wires event handlers,
/// and runs the Terminal.Gui event loop.
let run () =
    use app = createApp ()
    initApp app |> ignore

    let sourceDir = Directory.GetCurrentDirectory()

    // Load configuration
    let endpoints = loadEndpoints sourceDir

    // Shared dependencies
    let httpClient = new HttpClient()
    let modelCache = ModelCache()

    // Create pane states
    let epState = ref { emptyEndpointPaneState with endpoints = endpoints }
    let modelState = ref emptyModelPaneState
    let previewState = ref emptyPreviewPaneState
    let envState = ref emptyEnvEditorState
    let collectedModels : (EndpointConfig * ModelData[]) list ref = ref []

    // Create main window
    let window = createWindow "OpenCode Autoconfig"

    // Create pane views
    let (epPane, epListView) = createEndpointPane epState
    let (modelPane, modelListView) = createModelPane modelState
    let (previewFrame, _previewTitle, previewContent) = createPreviewPane ()
    let (envPane, envListView) = createEnvEditor envState

    // ── Layout ──────────────────────────────────────────────────

    // Left: Endpoints (30% width, leave room for button + status bar)
    epPane.X <- 0
    epPane.Y <- 0
    epPane.Width <- Dim.Percent(30)
    epPane.Height <- Dim.Fill(2)

    // Right top: Models (70% width, 60% height)
    modelPane.X <- Pos.Percent(30)
    modelPane.Y <- 0
    modelPane.Width <- Dim.Percent(70)
    modelPane.Height <- Dim.Percent(60)

    // Right bottom: Preview (70% width, fill remaining above button/status)
    previewFrame.X <- Pos.Percent(30)
    previewFrame.Y <- Pos.Percent(60)
    previewFrame.Width <- Dim.Percent(70)
    previewFrame.Height <- Dim.Fill(2)

    // Env editor (hidden initially, overlaps model + preview when visible)
    envPane.X <- Pos.Percent(30)
    envPane.Y <- 0
    envPane.Width <- Dim.Percent(70)
    envPane.Height <- Dim.Fill(2)
    envPane.Visible <- false

    // Status bar
    let statusLabel = new Label(Text = $"Ready — {endpoints.Length} endpoint(s) loaded")
    statusLabel.X <- 0
    statusLabel.Y <- Pos.AnchorEnd(1)
    statusLabel.Width <- Dim.Fill()

    // Generate button
    let generateBtn = createButton "Generate opencode.jsonc" (fun () ->
        generateAndWrite modelCache sourceDir !collectedModels statusLabel
    )
    generateBtn.X <- 0
    generateBtn.Y <- Pos.AnchorEnd(2)
    generateBtn.Width <- Dim.Percent(30)

    // ── Wire Events ─────────────────────────────────────────────

    // Endpoint activation → fetch models from that endpoint
    epListView.Accepted.Add(fun _ ->
        let idx = if epListView.SelectedItem.HasValue then epListView.SelectedItem.Value else -1
        onEndpointSelected httpClient collectedModels modelState statusLabel
            (fun () -> updateModelPane modelState modelPane modelListView) endpoints idx
    )

    // Model activation → generate preview with all collected models
    modelListView.Accepted.Add(fun _ ->
        let idx = if modelListView.SelectedItem.HasValue then modelListView.SelectedItem.Value else -1
        onModelSelected modelCache sourceDir !collectedModels previewState statusLabel
            (fun () -> updatePreviewPane previewState previewContent)
            (!modelState).filteredModels idx
    )

    // ── Add views to window ─────────────────────────────────────
    window.Add(epPane) |> ignore
    window.Add(modelPane) |> ignore
    window.Add(previewFrame) |> ignore
    window.Add(envPane) |> ignore
    window.Add(generateBtn) |> ignore
    window.Add(statusLabel) |> ignore

    // ── Initial view refresh ────────────────────────────────────
    updateEndpointPane epState epPane epListView (fun _ -> ())
    updateModelPane modelState modelPane modelListView
    updatePreviewPane previewState previewContent
    updateEnvEditor envState envPane envListView

    // ── Run ─────────────────────────────────────────────────────
    runApp app window

    // Cleanup
    httpClient.Dispose()
