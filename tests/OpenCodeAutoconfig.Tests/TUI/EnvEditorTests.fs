module OpenCodeAutoconfig.Tests.TUI.EnvEditorTests

open Xunit
open OpenCodeAutoconfig.TUI.EnvEditor
open OpenCodeAutoconfig.Core.Types

let private makeEndpoint key name =
    { key = key; name = name; npm = ""; baseUrl = "https://example.com/v1"; apiKey = "sk-test"; whitelist = [| "gpt-.*" |]; blacklist = [| "bad-.*" |] }

[<Fact>]
let ``default state has no endpoint and not editing`` () =
    Assert.True(emptyEnvEditorState.currentEndpoint.IsNone)
    Assert.False(emptyEnvEditorState.isEditing)
    Assert.True(emptyEnvEditorState.editingField.IsNone)
    Assert.Equal("", emptyEnvEditorState.editingValue)

[<Fact>]
let ``openEditor sets currentEndpoint and clears editing`` () =
    let ep = makeEndpoint "ep1" "Test EP"
    let s = emptyEnvEditorState |> openEditor ep
    Assert.True(s.currentEndpoint.IsSome)
    Assert.Equal("ep1", s.currentEndpoint.Value.key)
    Assert.False(s.isEditing)
    Assert.True(s.editingField.IsNone)
    Assert.Equal("", s.editingValue)

[<Fact>]
let ``closeEditor clears all state`` () =
    let ep = makeEndpoint "ep1" "Test EP"
    let s = emptyEnvEditorState |> openEditor ep |> setEditingField "baseUrl" |> closeEditor
    Assert.True(s.currentEndpoint.IsNone)
    Assert.False(s.isEditing)
    Assert.True(s.editingField.IsNone)
    Assert.Equal("", s.editingValue)

[<Fact>]
let ``setEditingField initializes editingValue from endpoint`` () =
    let ep = makeEndpoint "ep1" "Test EP"
    let s = emptyEnvEditorState |> openEditor ep |> setEditingField "baseUrl"
    Assert.True(s.isEditing)
    Assert.Equal(Some "baseUrl", s.editingField)
    Assert.Equal("https://example.com/v1", s.editingValue)

[<Fact>]
let ``setEditingField for apiKey reads apiKey value`` () =
    let ep = makeEndpoint "ep1" "Test EP"
    let s = emptyEnvEditorState |> openEditor ep |> setEditingField "apiKey"
    Assert.Equal("sk-test", s.editingValue)

[<Fact>]
let ``setEditingField for whitelist joins array with comma`` () =
    let ep = makeEndpoint "ep1" "Test EP"
    let s = emptyEnvEditorState |> openEditor ep |> setEditingField "whitelist"
    Assert.Equal("gpt-.*", s.editingValue)

[<Fact>]
let ``setEditingField with no endpoint is no-op`` () =
    let s = emptyEnvEditorState |> setEditingField "baseUrl"
    Assert.False(s.isEditing)
    Assert.True(s.editingField.IsNone)

[<Fact>]
let ``updateEditingValue changes the editing value`` () =
    let ep = makeEndpoint "ep1" "Test EP"
    let s = emptyEnvEditorState |> openEditor ep |> setEditingField "baseUrl" |> updateEditingValue "https://new-url/v1"
    Assert.Equal("https://new-url/v1", s.editingValue)
    Assert.True(s.isEditing)  // Still in editing mode

[<Fact>]
let ``saveField applies baseUrl change to endpoint`` () =
    let ep = makeEndpoint "ep1" "Test EP"
    let s =
        emptyEnvEditorState
        |> openEditor ep
        |> setEditingField "baseUrl"
        |> updateEditingValue "https://new-url/v2"
        |> saveField
    Assert.False(s.isEditing)
    Assert.True(s.editingField.IsNone)
    Assert.Equal("", s.editingValue)
    Assert.Equal("https://new-url/v2", s.currentEndpoint.Value.baseUrl)
    // Other fields unchanged
    Assert.Equal("sk-test", s.currentEndpoint.Value.apiKey)

[<Fact>]
let ``saveField applies apiKey change to endpoint`` () =
    let ep = makeEndpoint "ep1" "Test EP"
    let s =
        emptyEnvEditorState
        |> openEditor ep
        |> setEditingField "apiKey"
        |> updateEditingValue "sk-new-key"
        |> saveField
    Assert.Equal("sk-new-key", s.currentEndpoint.Value.apiKey)

[<Fact>]
let ``saveField parses whitelist comma-separated values`` () =
    let ep = makeEndpoint "ep1" "Test EP"
    let s =
        emptyEnvEditorState
        |> openEditor ep
        |> setEditingField "whitelist"
        |> updateEditingValue "gpt-4.*, claude-.*, gemini-.*"
        |> saveField
    Assert.Equal<string>([| "gpt-4.*"; "claude-.*"; "gemini-.*" |], s.currentEndpoint.Value.whitelist)

[<Fact>]
let ``saveField parses blacklist and trims whitespace`` () =
    let ep = makeEndpoint "ep1" "Test EP"
    let s =
        emptyEnvEditorState
        |> openEditor ep
        |> setEditingField "blacklist"
        |> updateEditingValue "  bad-model  ,  deprecated-.*  "
        |> saveField
    Assert.Equal<string>([| "bad-model"; "deprecated-.*" |], s.currentEndpoint.Value.blacklist)

[<Fact>]
let ``saveField with no editing field is no-op`` () =
    let ep = makeEndpoint "ep1" "Test EP"
    let s = emptyEnvEditorState |> openEditor ep |> saveField
    Assert.Equal("ep1", s.currentEndpoint.Value.key)
    Assert.Equal("https://example.com/v1", s.currentEndpoint.Value.baseUrl)

[<Fact>]
let ``createEnvEditor returns non-null FrameView and ListView`` () =
    let state = ref emptyEnvEditorState
    let pane, listView = createEnvEditor state
    Assert.NotNull(pane)
    Assert.NotNull(listView)
    Assert.Equal("Endpoint Editor", pane.Title.ToString())
