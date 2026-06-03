module OpenCodeAutoconfig.TUI.Dashboard

open Terminal.Gui
open Terminal.Gui.App
open Terminal.Gui.Views
open Terminal.Gui.ViewBase
open OpenCodeAutoconfig.Core.Types

/// Dashboard state — holds all data for the split-pane TUI.
type DashboardState = {
    endpoints: EndpointConfig list
    selectedEndpoint: int
    models: ModelData list
    selectedModels: Set<int>
    previewJson: string
    statusMessage: string
}

/// Create a default empty dashboard state.
let emptyState : DashboardState = {
    endpoints = []
    selectedEndpoint = 0
    models = []
    selectedModels = Set.empty
    previewJson = ""
    statusMessage = "Ready"
}

/// Create the split-pane dashboard layout:
/// - Left pane: endpoint list (30% width)
/// - Right pane: model list / preview (70% width)
/// - Bottom status bar (1 line)
let createDashboard (state: DashboardState ref) =
    let window = new Window(Title = "OpenCode Autoconfig Dashboard")

    // ── Left pane: Endpoint list (30% width) ──
    let leftPane = new FrameView(Title = "Endpoints")
    leftPane.X <- 0
    leftPane.Y <- 0
    leftPane.Width <- Dim.Percent(30)
    leftPane.Height <- Dim.Fill(1)  // Reserve 1 line for status bar

    let endpointList = new ListView()
    endpointList.X <- 0
    endpointList.Y <- 0
    endpointList.Width <- Dim.Fill()
    endpointList.Height <- Dim.Fill()
    leftPane.Add(endpointList) |> ignore

    // ── Right pane: Model list / preview (70% width) ──
    let rightPane = new FrameView(Title = "Models / Preview")
    rightPane.X <- Pos.Percent(30)
    rightPane.Y <- 0
    rightPane.Width <- Dim.Percent(70)
    rightPane.Height <- Dim.Fill(1)

    let modelList = new ListView()
    modelList.X <- 0
    modelList.Y <- 0
    modelList.Width <- Dim.Fill()
    modelList.Height <- Dim.Percent(60)
    rightPane.Add(modelList) |> ignore

    // Preview area below model list
    let previewLabel = new Label(Text = "Preview:")
    previewLabel.X <- 0
    previewLabel.Y <- Pos.Percent(60)
    rightPane.Add(previewLabel) |> ignore

    let previewText = new Label(Text = "")
    previewText.X <- 0
    previewText.Y <- Pos.Percent(61)  // +1 from label
    previewText.Width <- Dim.Fill()
    previewText.Height <- Dim.Fill()
    rightPane.Add(previewText) |> ignore

    // ── Bottom status bar (1 line) ──
    let statusBar = new Label(Text = (!state).statusMessage)
    statusBar.X <- 0
    statusBar.Y <- Pos.AnchorEnd(1)
    statusBar.Width <- Dim.Fill()

    // ── Add all to window ──
    window.Add(leftPane) |> ignore
    window.Add(rightPane) |> ignore
    window.Add(statusBar) |> ignore

    // ── Update helper: refreshes all views from state ──
    let updateViews () =
        let s = !state
        // Update endpoint list
        let endpointNames = s.endpoints |> List.map (fun ep -> $"{ep.key} - {ep.name}")
        let collection = System.Collections.ObjectModel.ObservableCollection<string>(endpointNames)
        endpointList.SetSource(collection)

        // Update model list
        let modelNames = s.models |> List.map (fun m -> m.id)
        let modelCollection = System.Collections.ObjectModel.ObservableCollection<string>(modelNames)
        modelList.SetSource(modelCollection)

        // Update preview
        previewText.Text <- s.previewJson

        // Update status
        statusBar.Text <- s.statusMessage

    window, updateViews
