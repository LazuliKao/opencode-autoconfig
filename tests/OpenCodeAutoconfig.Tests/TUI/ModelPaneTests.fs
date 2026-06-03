module OpenCodeAutoconfig.Tests.TUI.ModelPaneTests

open Xunit
open OpenCodeAutoconfig.TUI.ModelPane
open OpenCodeAutoconfig.Core.Types

let private makeModel id ownedBy =
    { id = id; ``object`` = "model"; created = 0L; owned_by = ownedBy }

[<Fact>]
let ``default state has empty models`` () =
    Assert.Empty(emptyModelPaneState.models)
    Assert.Empty(emptyModelPaneState.filteredModels)
    Assert.Empty(emptyModelPaneState.selectedModels)
    Assert.Equal("", emptyModelPaneState.filterText)
    Assert.False(emptyModelPaneState.isFiltering)

[<Fact>]
let ``applyFilter with matching text returns filtered models`` () =
    let models = [ makeModel "gpt-4" "openai"; makeModel "claude-3" "anthropic"; makeModel "gpt-3.5" "openai" ]
    let filtered = applyFilter "gpt" models
    Assert.Equal(2, List.length filtered)
    Assert.Equal("gpt-4", filtered.[0].id)
    Assert.Equal("gpt-3.5", filtered.[1].id)

[<Fact>]
let ``applyFilter with empty text returns all models`` () =
    let models = [ makeModel "gpt-4" "openai"; makeModel "claude-3" "anthropic" ]
    let filtered = applyFilter "" models
    Assert.Equal(2, List.length filtered)

[<Fact>]
let ``applyFilter is case-insensitive`` () =
    let models = [ makeModel "GPT-4" "openai"; makeModel "Claude-3" "anthropic" ]
    let filtered = applyFilter "gpt" models
    Assert.Equal(1, List.length filtered)
    Assert.Equal("GPT-4", filtered.[0].id)

    let filtered2 = applyFilter "CLAUDE" models
    Assert.Equal(1, List.length filtered2)
    Assert.Equal("Claude-3", filtered2.[0].id)

[<Fact>]
let ``toggleSelection toggles model index`` () =
    let models = [ makeModel "gpt-4" "openai"; makeModel "claude-3" "anthropic" ]
    let state = { emptyModelPaneState with models = models; filteredModels = models }
    let s1 = state |> toggleSelection 0
    Assert.True(s1.selectedModels.Contains 0)
    Assert.False(s1.selectedModels.Contains 1)

    let s2 = s1 |> toggleSelection 0
    Assert.False(s2.selectedModels.Contains 0)

[<Fact>]
let ``selectAll selects all filtered models`` () =
    let models = [ makeModel "gpt-4" "openai"; makeModel "claude-3" "anthropic"; makeModel "gemini" "google" ]
    let state = { emptyModelPaneState with models = models; filteredModels = models }
    let s = state |> selectAll
    Assert.Equal(3, Set.count s.selectedModels)
    Assert.True(s.selectedModels.Contains 0)
    Assert.True(s.selectedModels.Contains 1)
    Assert.True(s.selectedModels.Contains 2)

[<Fact>]
let ``deselectAll clears selection`` () =
    let models = [ makeModel "gpt-4" "openai"; makeModel "claude-3" "anthropic" ]
    let state = { emptyModelPaneState with models = models; filteredModels = models; selectedModels = set [0; 1] }
    let s = state |> deselectAll
    Assert.Empty(s.selectedModels)

[<Fact>]
let ``setFilter updates filterText and filteredModels`` () =
    let models = [ makeModel "gpt-4" "openai"; makeModel "claude-3" "anthropic"; makeModel "gpt-3.5" "openai" ]
    let state = { emptyModelPaneState with models = models; filteredModels = models }
    let s = state |> setFilter "gpt"
    Assert.Equal("gpt", s.filterText)
    Assert.True(s.isFiltering)
    Assert.Equal(2, List.length s.filteredModels)
    Assert.Equal("gpt-4", s.filteredModels.[0].id)

    let s2 = s |> setFilter ""
    Assert.Equal("", s2.filterText)
    Assert.False(s2.isFiltering)
    Assert.Equal(3, List.length s2.filteredModels)
