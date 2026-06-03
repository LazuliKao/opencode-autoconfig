module OpenCodeAutoconfig.TUI.Prototype

// Terminal.Gui v2 has split namespaces (breaking change from v1)
open Terminal.Gui.App
open Terminal.Gui.Views

/// Minimal prototype to verify Terminal.Gui v2 F# compatibility.
/// Creates a basic TUI app with Window, Label, and Button.
/// NOT called from Program.fs — compilation verification only.
let runPrototype () =
    // v2 API: Application.Create() returns IApplication (not Application instance)
    use app = Application.Create()

    // v2 API: Initialize on the instance (returns IApplication, fluent chain)
    app.Init () |> ignore

    // Create a window with title
    let window = new Window(Title = "Prototype")

    // Create a label using F# object initializer syntax (v2 uses plain string, not ustring)
    let label = new Label(Text = "Hello Terminal.Gui v2 from F#")

    // Create a button using F# object initializer syntax
    let button = new Button(Text = "Click me")

    // Wire button event using F# event syntax (v2 uses Accepted, not Clicked)
    // The Accepted event is on the View base class with EventHandler<CommandContext> delegate
    button.Accepted.Add(fun _ -> label.Text <- "Clicked!")

    // Add views to window
    window.Add(label) |> ignore
    window.Add(button) |> ignore

    // Run the application (v2 API: app.Run<T>())
    // Commented out — agent environment cannot display terminal UI
    // app.Run<Window>() |> ignore

    // Dispose to clean up (v2 API: Dispose, not Shutdown)
    // app.Dispose() called automatically by 'use' binding
