module OpenCodeAutoconfig.TUI.PreviewPane

open Terminal.Gui
open Terminal.Gui.App
open Terminal.Gui.Views
open Terminal.Gui.ViewBase

/// Estimated number of visible lines in the preview pane.
let private visibleLineCount = 20

/// State for the JSON preview pane.
type PreviewPaneState = {
    jsonContent: string
    scrollPosition: int
    isUpdating: bool
}

/// Create a default empty preview pane state.
let emptyPreviewPaneState : PreviewPaneState = {
    jsonContent = ""
    scrollPosition = 0
    isUpdating = false
}

/// Pure state transformations ────────────────────────────────────────

/// Set JSON content and reset scroll position to 0.
let setContent (content: string) (state: PreviewPaneState) : PreviewPaneState =
    { state with jsonContent = content; scrollPosition = 0 }

/// Get the total number of lines in the content.
let private lineCount (content: string) : int =
    if System.String.IsNullOrEmpty(content) then 0
    else content.Split('\n').Length

/// Scroll down by the given number of lines, clamped to content length.
let scrollDown (count: int) (state: PreviewPaneState) : PreviewPaneState =
    let totalLines = lineCount state.jsonContent
    let maxScroll = max 0 (totalLines - visibleLineCount)
    let newPos = min (state.scrollPosition + count) maxScroll
    { state with scrollPosition = newPos }

/// Scroll up by the given number of lines, clamped to 0.
let scrollUp (count: int) (state: PreviewPaneState) : PreviewPaneState =
    let newPos = max 0 (state.scrollPosition - count)
    { state with scrollPosition = newPos }

/// View creation ─────────────────────────────────────────────────────

/// Create the preview pane FrameView with a title label and content label inside.
/// Returns (frameView, titleLabel, contentLabel) so callers can update content.
let createPreviewPane () : FrameView * Label * Label =
    let frameView = new FrameView(Title = "Preview")
    frameView.X <- Pos.Percent(30)
    frameView.Y <- Pos.Percent(60)
    frameView.Width <- Dim.Percent(70)
    frameView.Height <- Dim.Fill(1)

    let titleLabel = new Label(Text = "JSON Preview")
    titleLabel.X <- 0
    titleLabel.Y <- 0
    titleLabel.Width <- Dim.Fill()

    let contentLabel = new Label(Text = "")
    contentLabel.X <- 0
    contentLabel.Y <- 1
    contentLabel.Width <- Dim.Fill()
    contentLabel.Height <- Dim.Fill()

    frameView.Add(titleLabel) |> ignore
    frameView.Add(contentLabel) |> ignore

    frameView, titleLabel, contentLabel

/// Update the content label text from state, showing the visible portion
/// of content starting at scrollPosition.
let updatePreviewPane (state: PreviewPaneState ref) (contentLabel: Label) : unit =
    let s = !state
    if System.String.IsNullOrEmpty(s.jsonContent) then
        contentLabel.Text <- "(no content)"
    else
        let lines = s.jsonContent.Split('\n')
        let startIdx = min s.scrollPosition (max 0 (lines.Length - visibleLineCount))
        let endIdx = min (startIdx + visibleLineCount) lines.Length
        let visible =
            if startIdx >= lines.Length then ""
            else
                lines.[startIdx .. endIdx - 1]
                |> String.concat "\n"
        let totalLines = lines.Length
        let scrollInfo = $"[Line {startIdx + 1}-{endIdx} of {totalLines}]"
        contentLabel.Text <- $"{scrollInfo}\n{visible}"
