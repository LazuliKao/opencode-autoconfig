module OpenCodeAutoconfig.TUI.TerminalGui

// Terminal.Gui v2 has split namespaces (breaking change from v1)
open Terminal.Gui.App
open Terminal.Gui.Views

/// Create a Terminal.Gui v2 application instance.
/// Returns IApplication. Caller should `use` for disposal.
let createApp () : IApplication =
    Application.Create()

/// Initialize the application and return it (fluent chain).
let initApp (app: IApplication) : IApplication =
    app.Init () |> ignore
    app

/// Create a Window with the given title.
let createWindow (title: string) : Window =
    new Window(Title = title)

/// Create a Label at the specified position.
let createLabel (text: string) (x: int) (y: int) : Label =
    let label = new Label(Text = text)
    label.X <- x
    label.Y <- y
    label

/// Create a Button with the given text and click handler.
let createButton (text: string) (handler: unit -> unit) : Button =
    let button = new Button(Text = text)
    button.Accepted.Add(fun _ -> handler ())
    button

/// Create a TextField with the given initial text.
let createTextField (text: string) : TextField =
    new TextField(Text = text)

/// Create a ListView from a list of items with a display function.
let createListView (items: 'a list) (display: 'a -> string) : ListView =
    let listView = new ListView()
    let stringItems = items |> List.map display
    let collection = System.Collections.ObjectModel.ObservableCollection<string>(stringItems)
    listView.SetSource(collection)
    listView

/// Run the application with the given root window.
/// Note: In test environments, this will not actually display.
let runApp (app: IApplication) (window: Window) : unit =
    app.Run(window) |> ignore
