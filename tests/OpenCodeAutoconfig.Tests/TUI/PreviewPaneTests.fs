module OpenCodeAutoconfig.Tests.TUI.PreviewPaneTests

open Xunit
open OpenCodeAutoconfig.TUI.PreviewPane

[<Fact>]
let ``default state has empty content`` () =
    Assert.Equal("", emptyPreviewPaneState.jsonContent)
    Assert.Equal(0, emptyPreviewPaneState.scrollPosition)
    Assert.False(emptyPreviewPaneState.isUpdating)

[<Fact>]
let ``setContent updates jsonContent and resets scrollPosition`` () =
    let s = { emptyPreviewPaneState with scrollPosition = 10 }
    let s' = s |> setContent "{ \"key\": \"value\" }"
    Assert.Equal("{ \"key\": \"value\" }", s'.jsonContent)
    Assert.Equal(0, s'.scrollPosition)

[<Fact>]
let ``scrollDown increases scrollPosition`` () =
    let content = [ 1..30 ] |> List.map (fun i -> $"line {i}") |> String.concat "\n"
    let s = emptyPreviewPaneState |> setContent content
    let s' = s |> scrollDown 5
    Assert.Equal(5, s'.scrollPosition)

[<Fact>]
let ``scrollUp decreases scrollPosition`` () =
    let content = [ 1..30 ] |> List.map (fun i -> $"line {i}") |> String.concat "\n"
    let s = { (emptyPreviewPaneState |> setContent content) with scrollPosition = 10 }
    let s' = s |> scrollUp 3
    Assert.Equal(7, s'.scrollPosition)

[<Fact>]
let ``scrollDown clamps to content length`` () =
    let content = [ 1..25 ] |> List.map (fun i -> $"line {i}") |> String.concat "\n"
    let s = emptyPreviewPaneState |> setContent content
    let s' = s |> scrollDown 100
    // maxScroll = max 0 (25 - 20) = 5, so clamped to 5
    Assert.Equal(5, s'.scrollPosition)

[<Fact>]
let ``scrollUp clamps to 0`` () =
    let content = [ 1..30 ] |> List.map (fun i -> $"line {i}") |> String.concat "\n"
    let s = { (emptyPreviewPaneState |> setContent content) with scrollPosition = 3 }
    let s' = s |> scrollUp 10
    Assert.Equal(0, s'.scrollPosition)

[<Fact>]
let ``createPreviewPane returns non-null views`` () =
    let frameView, titleLabel, contentLabel = createPreviewPane ()
    Assert.NotNull(frameView)
    Assert.NotNull(titleLabel)
    Assert.NotNull(contentLabel)
    Assert.Equal("Preview", frameView.Title.ToString())

[<Fact>]
let ``setContent with empty string preserves empty state`` () =
    let s = emptyPreviewPaneState |> setContent ""
    Assert.Equal("", s.jsonContent)
    Assert.Equal(0, s.scrollPosition)
