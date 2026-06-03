module OpenCodeAutoconfig.TUI.EndpointPane

open Terminal.Gui
open Terminal.Gui.App
open Terminal.Gui.Views
open Terminal.Gui.ViewBase
open OpenCodeAutoconfig.Core.Types

/// State for the endpoint list pane.
type EndpointPaneState = {
    endpoints: EndpointConfig list
    selectedIndex: int
    isEditing: bool
    editingEndpoint: EndpointConfig option
}

/// Create a default empty endpoint pane state.
let emptyEndpointPaneState : EndpointPaneState = {
    endpoints = []
    selectedIndex = 0
    isEditing = false
    editingEndpoint = None
}

/// Pure state transformations ────────────────────────────────────────

/// Add an endpoint to the state.
let addEndpoint (endpoint: EndpointConfig) (state: EndpointPaneState) : EndpointPaneState =
    { state with endpoints = state.endpoints @ [endpoint] }

/// Remove an endpoint by index. Clamps selectedIndex to valid range.
let removeEndpoint (index: int) (state: EndpointPaneState) : EndpointPaneState =
    if index < 0 || index >= List.length state.endpoints then state
    else
        let newEndpoints = state.endpoints |> List.mapi (fun i ep -> (i, ep)) |> List.filter (fun (i, _) -> i <> index) |> List.map snd
        let newSelected =
            if List.isEmpty newEndpoints then 0
            elif state.selectedIndex >= List.length newEndpoints then List.length newEndpoints - 1
            else state.selectedIndex
        { state with endpoints = newEndpoints; selectedIndex = newSelected }

/// Select a different endpoint by index (clamped to valid range).
let selectEndpoint (index: int) (state: EndpointPaneState) : EndpointPaneState =
    if List.isEmpty state.endpoints then { state with selectedIndex = 0 }
    else
        let clamped = max 0 (min index (List.length state.endpoints - 1))
        { state with selectedIndex = clamped }

/// Set the editing state.
let setEditing (editing: bool) (endpoint: EndpointConfig option) (state: EndpointPaneState) : EndpointPaneState =
    { state with isEditing = editing; editingEndpoint = endpoint }

/// Update an endpoint at the given index.
let updateEndpoint (index: int) (endpoint: EndpointConfig) (state: EndpointPaneState) : EndpointPaneState =
    if index < 0 || index >= List.length state.endpoints then state
    else
        let newEndpoints = state.endpoints |> List.mapi (fun i ep -> if i = index then endpoint else ep)
        { state with endpoints = newEndpoints }

/// View creation ─────────────────────────────────────────────────────

/// Create the endpoint pane FrameView with a ListView inside.
/// Returns (pane, listView) so callers can wire up events.
let createEndpointPane (state: EndpointPaneState ref) : FrameView * ListView =
    let pane = new FrameView(Title = "Endpoints")
    pane.X <- 0
    pane.Y <- 0
    pane.Width <- Dim.Percent(30)
    pane.Height <- Dim.Fill(1)  // Reserve 1 line for status bar

    let listView = new ListView()
    listView.X <- 0
    listView.Y <- 0
    listView.Width <- Dim.Fill()
    listView.Height <- Dim.Fill()

    pane.Add(listView) |> ignore

    pane, listView

/// Refresh the ListView source from current state and restore selection.
let updateEndpointPane (state: EndpointPaneState ref) (pane: FrameView) (listView: ListView) (onSelect: int -> unit) : unit =
    let s = !state
    let names = s.endpoints |> List.map (fun ep -> $"{ep.key} - {ep.name}")
    let collection = System.Collections.ObjectModel.ObservableCollection<string>(names)
    listView.SetSource(collection)

    // Update title with count
    pane.Title <- $"Endpoints ({List.length s.endpoints})"
