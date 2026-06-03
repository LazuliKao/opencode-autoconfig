module OpenCodeAutoconfig.TUI.ModelPane

open Terminal.Gui
open Terminal.Gui.App
open Terminal.Gui.Views
open Terminal.Gui.ViewBase
open OpenCodeAutoconfig.Core.Types

/// State for the model list pane.
type ModelPaneState = {
    models: ModelData list
    filteredModels: ModelData list
    selectedModels: Set<int>
    filterText: string
    isFiltering: bool
}

/// Create a default empty model pane state.
let emptyModelPaneState : ModelPaneState = {
    models = []
    filteredModels = []
    selectedModels = Set.empty
    filterText = ""
    isFiltering = false
}

/// Pure state transformations ────────────────────────────────────────

/// Filter models by id containing the filter text (case-insensitive).
let applyFilter (filterText: string) (models: ModelData list) : ModelData list =
    if System.String.IsNullOrEmpty(filterText) then models
    else
        let lower = filterText.ToLowerInvariant()
        models |> List.filter (fun m -> m.id.ToLowerInvariant().Contains(lower))

/// Toggle selection of model at index in filteredModels.
let toggleSelection (index: int) (state: ModelPaneState) : ModelPaneState =
    if index < 0 || index >= List.length state.filteredModels then state
    else
        let newSelected =
            if state.selectedModels.Contains index then
                state.selectedModels.Remove index
            else
                state.selectedModels.Add index
        { state with selectedModels = newSelected }

/// Select all filtered models.
let selectAll (state: ModelPaneState) : ModelPaneState =
    let allIndices = [ 0 .. List.length state.filteredModels - 1 ] |> Set.ofList
    { state with selectedModels = allIndices }

/// Deselect all models.
let deselectAll (state: ModelPaneState) : ModelPaneState =
    { state with selectedModels = Set.empty }

/// Set filter text and update filteredModels.
let setFilter (text: string) (state: ModelPaneState) : ModelPaneState =
    let filtered = applyFilter text state.models
    { state with filterText = text; filteredModels = filtered; isFiltering = not (System.String.IsNullOrEmpty(text)) }

/// View creation ─────────────────────────────────────────────────────

/// Create the model pane FrameView with a ListView inside.
/// Returns (pane, listView) so callers can wire up events.
let createModelPane (state: ModelPaneState ref) : FrameView * ListView =
    let pane = new FrameView(Title = "Models")
    pane.X <- Pos.Percent(30)
    pane.Y <- 0
    pane.Width <- Dim.Percent(70)
    pane.Height <- Dim.Fill(1)  // Reserve 1 line for status bar

    let listView = new ListView()
    listView.X <- 0
    listView.Y <- 0
    listView.Width <- Dim.Fill()
    listView.Height <- Dim.Fill()

    pane.Add(listView) |> ignore

    pane, listView

/// Refresh the ListView source from current state.
let updateModelPane (state: ModelPaneState ref) (pane: FrameView) (listView: ListView) : unit =
    let s = !state
    let names = s.filteredModels |> List.map (fun m -> m.id)
    let collection = System.Collections.ObjectModel.ObservableCollection<string>(names)
    listView.SetSource(collection)

    // Update title with count and filter indicator
    let filterSuffix = if s.isFiltering then $" [filter: {s.filterText}]" else ""
    pane.Title <- $"Models ({List.length s.filteredModels}/{List.length s.models}){filterSuffix}"
