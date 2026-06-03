module OpenCodeAutoconfig.Tests.TUI.EndpointPaneTests

open Xunit
open OpenCodeAutoconfig.TUI.EndpointPane
open OpenCodeAutoconfig.Core.Types

let private makeEndpoint key name =
    { key = key; name = name; npm = ""; baseUrl = ""; apiKey = ""; whitelist = [||]; blacklist = [||] }

[<Fact>]
let ``default state has empty endpoints`` () =
    Assert.Empty(emptyEndpointPaneState.endpoints)
    Assert.Equal(0, emptyEndpointPaneState.selectedIndex)
    Assert.False(emptyEndpointPaneState.isEditing)
    Assert.True(emptyEndpointPaneState.editingEndpoint.IsNone)

[<Fact>]
let ``createEndpointPane returns non-null FrameView`` () =
    let state = ref emptyEndpointPaneState
    let pane, _listView = createEndpointPane state
    Assert.NotNull(pane)
    Assert.Equal("Endpoints", pane.Title.ToString())

[<Fact>]
let ``addEndpoint appends to list`` () =
    let ep1 = makeEndpoint "ep1" "Endpoint 1"
    let ep2 = makeEndpoint "ep2" "Endpoint 2"
    let s = emptyEndpointPaneState |> addEndpoint ep1 |> addEndpoint ep2
    Assert.Equal(2, List.length s.endpoints)
    Assert.Equal("ep1", s.endpoints.[0].key)
    Assert.Equal("ep2", s.endpoints.[1].key)

[<Fact>]
let ``removeEndpoint removes correct item`` () =
    let ep1 = makeEndpoint "ep1" "Endpoint 1"
    let ep2 = makeEndpoint "ep2" "Endpoint 2"
    let ep3 = makeEndpoint "ep3" "Endpoint 3"
    let s = emptyEndpointPaneState |> addEndpoint ep1 |> addEndpoint ep2 |> addEndpoint ep3
    let s' = s |> removeEndpoint 1
    Assert.Equal(2, List.length s'.endpoints)
    Assert.Equal("ep1", s'.endpoints.[0].key)
    Assert.Equal("ep3", s'.endpoints.[1].key)

[<Fact>]
let ``removeEndpoint clamps selectedIndex`` () =
    let ep1 = makeEndpoint "ep1" "Endpoint 1"
    let ep2 = makeEndpoint "ep2" "Endpoint 2"
    let s = { (emptyEndpointPaneState |> addEndpoint ep1 |> addEndpoint ep2) with selectedIndex = 1 }
    let s' = s |> removeEndpoint 1
    Assert.Equal(0, s'.selectedIndex)

[<Fact>]
let ``selectEndpoint clamps to valid range`` () =
    let ep1 = makeEndpoint "ep1" "Endpoint 1"
    let ep2 = makeEndpoint "ep2" "Endpoint 2"
    let s = emptyEndpointPaneState |> addEndpoint ep1 |> addEndpoint ep2
    let s' = s |> selectEndpoint 5
    Assert.Equal(1, s'.selectedIndex)  // Clamped to max index
    let s'' = s |> selectEndpoint -3
    Assert.Equal(0, s''.selectedIndex)  // Clamped to 0

[<Fact>]
let ``selectEndpoint on empty list stays at zero`` () =
    let s = emptyEndpointPaneState |> selectEndpoint 5
    Assert.Equal(0, s.selectedIndex)

[<Fact>]
let ``setEditing toggles editing state`` () =
    let ep1 = makeEndpoint "ep1" "Endpoint 1"
    let s = emptyEndpointPaneState |> setEditing true (Some ep1)
    Assert.True(s.isEditing)
    Assert.True(s.editingEndpoint.IsSome)
    Assert.Equal("ep1", s.editingEndpoint.Value.key)
    let s' = s |> setEditing false None
    Assert.False(s'.isEditing)
    Assert.True(s'.editingEndpoint.IsNone)

[<Fact>]
let ``updateEndpoint replaces at index`` () =
    let ep1 = makeEndpoint "ep1" "Endpoint 1"
    let ep2 = makeEndpoint "ep2" "Endpoint 2"
    let s = emptyEndpointPaneState |> addEndpoint ep1 |> addEndpoint ep2
    let updated = makeEndpoint "ep1" "Updated Name"
    let s' = s |> updateEndpoint 0 updated
    Assert.Equal("Updated Name", s'.endpoints.[0].name)
    Assert.Equal("ep2", s'.endpoints.[1].key)  // Unchanged

[<Fact>]
let ``updateEndpoint ignores out-of-range index`` () =
    let ep1 = makeEndpoint "ep1" "Endpoint 1"
    let s = emptyEndpointPaneState |> addEndpoint ep1
    let s' = s |> updateEndpoint 5 (makeEndpoint "x" "X")
    Assert.Equal(1, List.length s'.endpoints)
    Assert.Equal("ep1", s'.endpoints.[0].key)
