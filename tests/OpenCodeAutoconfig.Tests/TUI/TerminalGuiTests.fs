module OpenCodeAutoconfig.Tests.TUI.TerminalGuiTests

open Xunit
open OpenCodeAutoconfig.TUI.TerminalGui

[<Fact>]
let ``createWindow returns a Window with correct title`` () =
    let window = createWindow "Test Window"
    Assert.Equal("Test Window", string window.Title)

[<Fact>]
let ``createLabel returns a Label with correct text`` () =
    let label = createLabel "Hello" 5 10
    Assert.Equal("Hello", string label.Text)

[<Fact>]
let ``createTextField returns a TextField with initial value`` () =
    let field = createTextField "initial text"
    Assert.Equal("initial text", string field.Text)

[<Fact>]
let ``createButton returns a Button with correct text`` () =
    let mutable clicked = false
    let button = createButton "Click Me" (fun () -> clicked <- true)
    Assert.Equal("Click Me", string button.Text)

[<Fact>]
let ``createListView returns a non-null ListView`` () =
    let listView = createListView ["alpha"; "beta"; "gamma"] id
    Assert.NotNull(listView)
