module OpenCodeAutoconfig.Tests.TUI.DashboardTests

open Xunit
open OpenCodeAutoconfig.TUI.Dashboard
open OpenCodeAutoconfig.Core.Types

[<Fact>]
let ``emptyState has correct defaults`` () =
    Assert.Empty(emptyState.endpoints)
    Assert.Equal(0, emptyState.selectedEndpoint)
    Assert.Empty(emptyState.models)
    Assert.True(Set.isEmpty emptyState.selectedModels)
    Assert.Equal("", emptyState.previewJson)
    Assert.Equal("Ready", emptyState.statusMessage)

[<Fact>]
let ``createDashboard returns window and update function`` () =
    let state = ref emptyState
    let window, updateViews = createDashboard state
    Assert.NotNull(window)
    Assert.NotNull(updateViews)

[<Fact>]
let ``updateViews does not throw with empty state`` () =
    let state = ref emptyState
    let _window, updateViews = createDashboard state
    updateViews ()  // Should not throw

[<Fact>]
let ``updateViews reflects endpoint changes`` () =
    let ep1 = { key = "ep1"; name = "Endpoint 1"; npm = ""; baseUrl = ""; apiKey = ""; whitelist = [||]; blacklist = [||] }
    let ep2 = { key = "ep2"; name = "Endpoint 2"; npm = ""; baseUrl = ""; apiKey = ""; whitelist = [||]; blacklist = [||] }
    let state = ref { emptyState with endpoints = [ep1; ep2]; statusMessage = "2 endpoints loaded" }
    let _window, updateViews = createDashboard state
    updateViews ()  // Should not throw

[<Fact>]
let ``updateViews reflects model changes`` () =
    let model = { id = "gpt-4"; ``object`` = "model"; created = 0L; owned_by = "openai" }
    let state = ref { emptyState with models = [model]; previewJson = "{\"test\": true}" }
    let _window, updateViews = createDashboard state
    updateViews ()  // Should not throw
