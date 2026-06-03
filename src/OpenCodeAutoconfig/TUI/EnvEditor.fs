module OpenCodeAutoconfig.TUI.EnvEditor

open Terminal.Gui
open Terminal.Gui.App
open Terminal.Gui.Views
open Terminal.Gui.ViewBase
open OpenCodeAutoconfig.Core.Types

/// Editable field names for an endpoint.
let editableFields = [ "baseUrl"; "apiKey"; "whitelist"; "blacklist" ]

/// State for the env.json endpoint editor pane.
type EnvEditorState = {
    currentEndpoint: EndpointConfig option
    isEditing: bool
    editingField: string option
    editingValue: string
}

/// Create a default empty env editor state.
let emptyEnvEditorState : EnvEditorState = {
    currentEndpoint = None
    isEditing = false
    editingField = None
    editingValue = ""
}

/// Pure state transformations ────────────────────────────────────────

/// Open the editor with the given endpoint.
let openEditor (endpoint: EndpointConfig) (state: EnvEditorState) : EnvEditorState =
    { state with
        currentEndpoint = Some endpoint
        isEditing = false
        editingField = None
        editingValue = "" }

/// Close the editor, clearing all editing state.
let closeEditor (state: EnvEditorState) : EnvEditorState =
    { state with
        currentEndpoint = None
        isEditing = false
        editingField = None
        editingValue = "" }

/// Set which field is being edited and initialize editingValue from the endpoint.
let setEditingField (field: string) (state: EnvEditorState) : EnvEditorState =
    match state.currentEndpoint with
    | None -> state
    | Some ep ->
        let currentValue =
            match field with
            | "baseUrl" -> ep.baseUrl
            | "apiKey" -> ep.apiKey
            | "whitelist" -> ep.whitelist |> String.concat ", "
            | "blacklist" -> ep.blacklist |> String.concat ", "
            | _ -> ""
        { state with
            isEditing = true
            editingField = Some field
            editingValue = currentValue }

/// Update the in-progress editing value.
let updateEditingValue (value: string) (state: EnvEditorState) : EnvEditorState =
    { state with editingValue = value }

/// Apply the editingValue to the endpoint field and return updated state.
/// Returns the state with the updated endpoint and clears editing mode.
let saveField (state: EnvEditorState) : EnvEditorState =
    match state.currentEndpoint, state.editingField with
    | Some ep, Some field ->
        let updated =
            match field with
            | "baseUrl" -> { ep with baseUrl = state.editingValue }
            | "apiKey" -> { ep with apiKey = state.editingValue }
            | "whitelist" ->
                let items =
                    state.editingValue.Split(',')
                    |> Array.map (fun s -> s.Trim())
                    |> Array.filter (fun s -> not (System.String.IsNullOrWhiteSpace(s)))
                { ep with whitelist = items }
            | "blacklist" ->
                let items =
                    state.editingValue.Split(',')
                    |> Array.map (fun s -> s.Trim())
                    |> Array.filter (fun s -> not (System.String.IsNullOrWhiteSpace(s)))
                { ep with blacklist = items }
            | _ -> ep
        { state with
            currentEndpoint = Some updated
            isEditing = false
            editingField = None
            editingValue = "" }
    | _ -> state

/// Get the display value for a field from an endpoint.
let getFieldValue (field: string) (ep: EndpointConfig) : string =
    match field with
    | "baseUrl" -> ep.baseUrl
    | "apiKey" -> ep.apiKey
    | "whitelist" -> ep.whitelist |> String.concat ", "
    | "blacklist" -> ep.blacklist |> String.concat ", "
    | _ -> ""

/// View creation ─────────────────────────────────────────────────────

/// Create the env editor pane FrameView with a ListView inside.
/// Returns (pane, listView) so callers can wire up events.
let createEnvEditor (state: EnvEditorState ref) : FrameView * ListView =
    let pane = new FrameView(Title = "Endpoint Editor")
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
let updateEnvEditor (state: EnvEditorState ref) (pane: FrameView) (listView: ListView) : unit =
    let s = !state
    match s.currentEndpoint with
    | None ->
        let items = System.Collections.ObjectModel.ObservableCollection<string>([ "(no endpoint selected)" ])
        listView.SetSource(items)
        pane.Title <- "Endpoint Editor"
    | Some ep ->
        let fieldLines =
            editableFields
            |> List.map (fun field ->
                let value = getFieldValue field ep
                let marker =
                    if s.isEditing && s.editingField = Some field then
                        $" [editing: {s.editingValue}]"
                    else
                        ""
                $"  {field}: {value}{marker}")
        let header = $"{ep.key} — {ep.name}"
        let items = System.Collections.ObjectModel.ObservableCollection<string>(header :: fieldLines)
        listView.SetSource(items)
        pane.Title <- $"Endpoint Editor — {ep.key}"
