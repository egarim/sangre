# The controls

Sangre has its own way to make a window, and its own set of controls. You write them in C#; Sangre turns them into
Blood's native UI library. This page shows every control. The pictures come from one program,
[sample/Gallery.cs](../sample/Gallery.cs), which is also the best place to copy from.

```bash
sangre app sample/Gallery.cs out --name Gallery && open out/Gallery.app
```

## How a window works

A window has four parts, and nothing else.

| Part | In C# | What it is |
| --- | --- | --- |
| State | a `struct` or a `class` | Everything the window shows |
| Messages | an `enum` | Everything the user can do |
| Draw | `static void Draw(State s, View v)` | Describes the whole window from the state |
| Update | `static void On(ref State s, Msg msg, Value value)` | Changes the state for one message |

```csharp
static void Draw(State s, View v)
{
    v.Hero($"{s.Count}");
    v.Button("+", Msg.Up);
}

static void On(ref State s, Msg msg)
{
    if (msg == Msg.Up) s.Count++;
}

static void Main() => App.Run<State, Msg>("Counter", 320, 160, new State(), Draw, On);
```

A control never changes anything by itself. A click sends a message; `On` changes the state; `Draw` runs again. So
`Draw` only reads the state, and there are no events to wire and no controls to keep in fields.

A message can carry something: `value.Number` is the row, tab or button number, and `value.Text` is what was typed.
A container takes its content as `x => { ... }`, or as one control: `x => x.Label("...")`.

What there is not yet: a timer, a drawing surface, pictures, and a second window.

## Text

![Text controls](media/controls-0.jpg)

| Call | What it draws |
| --- | --- |
| `v.Title(text)` | A heading |
| `v.Label(text)` | A line of text |
| `v.Muted(text)` | Small, quiet text |
| `v.Hero(text)` | One very large line, for the number that matters |
| `v.Badge(text, Tone.Ok)` | A small coloured chip: `Neutral`, `Accent`, `Ok`, `Warn`, `Danger` |
| `v.Code(text)` | A line in a fixed-width font |
| `v.Divider()` | A thin line |

## Buttons and input

![Buttons and input](media/controls-1.jpg)

| Call | What it does |
| --- | --- |
| `v.Button(label, msg)` | A button that sends `msg` |
| `v.Button(label, msg, Kind.Danger)` | In another style: `Primary`, `Secondary`, `Ghost`, `Danger` |
| `v.Button(label, msg, number)` | The message carries `number`; a `Kind` can follow |
| `v.Switch(label, on, msg)` | Shows `on`; a click sends `msg` |
| `v.Field(label, text, msg)` | A text field; each change sends `msg` with the new text |
| `v.Tabs(labels, selected, msg)` | A strip of tabs; a click sends `msg` with the tab's number |
| `v.Progress(value, width)` | A bar; `value` goes from 0 to 1 |

## Lists and tables

![Lists and tables](media/controls-2.jpg)

| Call | What it draws |
| --- | --- |
| `v.Item(label, selected, msg, number)` | One row of a list, as wide as its column |
| `v.Item(label, selected, msg, number, indent)` | A tree row, pushed in by `indent` levels |
| `v.Item(Tone.Ok, icon, label, selected, msg, number, indent)` | A tree row whose icon has its own colour |
| `v.Cells(texts, widths)` | One row of a table; the last cell takes the rest of the width |
| `v.Cells(texts, widths, true)` | The table's header row |
| `v.Cells(texts, widths, msg, number)` | A row you can click |

## Layout

![Layout](media/controls-3.jpg)

| Call | What it does |
| --- | --- |
| `v.Row(r => { ... })` | Its content side by side |
| `v.Column(c => { ... })` | Its content one under the other |
| `v.Space()` | Pushes what follows to the far end |
| `v.Card(title, subtitle, c => { ... })` | A rounded box; empty strings leave the header out |
| `v.Scroll(s => { ... })` | Content that scrolls and takes the height that is left |
| `v.Scroll(height, s => { ... })` | The same in a fixed height |
| `v.Split(r => { ... })` | A row as tall as the window, for panels side by side |
| `v.Panel(width, p => { ... })` | A side column of fixed width with its own background |
| `v.Fill(c => { ... })` | A column that takes the space that is left |

## Tool windows

The pieces of a window in the style of Visual Studio. [Sangre Studio](../sample/Studio.cs) is made of them.

![Tool windows](media/controls-4.jpg)

| Call | What it draws |
| --- | --- |
| `v.Bar(b => { ... })` | A toolbar strip |
| `v.Tool(label, msg)`, `v.Tool(label, msg, Tone.Ok)` | A flat toolbar button; in a colour |
| `v.Tab(label, selected, msg, number)` | One document tab; put several in a `Bar` |
| `v.Header(text)` | The caption of a tool window |
| `v.Category(text)` | A group title in a property grid |
| `v.Property(name, value)` | One row of a property grid |
| `v.Property(name, value, typed, entered)` | A row whose value can be typed over; Enter sends `entered` |
| `v.Split(Layout.Edge, r => { ... })` | Panels side by side with no gap between them |
| `v.Dock(width, d => { ... })` | A docked tool column |
| `v.Pane(p => { ... })` | The column that takes the rest |
| `v.Status(text)` | The blue strip at the bottom |

Pass `Layout.Edge` as the last argument of `App.Run` and the content reaches the window's edges.

## Menus and keys

![Menus and keys](media/controls-5.jpg)

| Call | What it does |
| --- | --- |
| `v.Layers(l => { ... })` | Children lying over each other: the page first, then its `Popup`s |
| `v.Menu(titles, open, msg)` | The row of menu titles. A click sends the title's place, or -1 when it was open |
| `v.Popup(open, left, top, width, close, number, p => { ... })` | A panel floating over the window: a menu's list, a dialog. A click outside it, or Escape, sends `close` |
| `v.MenuItem(text, keys, msg)` | One row of a menu, with its keys shown at the right |
| `v.Shortcut("Cmd+S", msg)` | A key that works wherever the caret is: `Cmd`, `Shift`, `Alt`, a letter, `F5`, `Enter` |

## Editor

![Editor](media/controls-6.jpg)

| Call | What it does |
| --- | --- |
| `v.Editor(lines, msg)` | A `List<string>` you can type in, one line each |
| `v.Editor(lines, msg, mark, tone, top)` | With line `mark` tinted, drawn from line `top` on |
| `v.Editor(lines, msg, mark, tone, top, caret, Pieces)` | In colour; see the [guide](GUIDE.md#a-window) |

The editor sends its message for every change: `value.Number` is the line, and `value.Change` is 0 when the line now
reads `value.Text`, 1 to add an empty line after it, 2 to remove it, 3 when only the caret moved.

## Forms

[Form.cs](../sample/Form.cs) is a data form next to a grid you can sort and page, with a dialog that asks before it
removes anything.

![A form and a grid](media/form-plain.jpg)

| Call | What it does |
| --- | --- |
| `v.Checkbox(label, on, msg)` | A tick box |
| `v.Radio(labels, selected, msg)` | One of several, one under the other. A click sends `value.Number` |
| `v.Segments(labels, selected, width, msg)` | One of several, side by side in one strip |
| `v.Select(placeholder, options, selected, open, toggle, pick)` | A dropdown. `toggle` opens and closes it; `pick` carries `value.Number`; -1 is nothing chosen |
| `v.Slider(label, value, min, max, msg)` | Whole numbers. Dragging sends `value.Number` |
| `v.Area(label, text, height, msg)` | A `Field` with a height, for longer text. Enter does not start a new line yet |
| `v.Cells(texts, widths, true, msg, number)` | A table header you can click, to sort |
| `v.Callout(tone, title, message)` | A coloured note under a form |
| `v.Spinner()` | A turning ring, for "working" |
| `v.Dialog(open, title, close, d => { ... })` | A box over the dimmed window. Put it after the page inside `v.Layers` |
| `v.Page(p => { ... })` | A `Pane` with room around its content: the page of a `Layout.Edge` window |

The dropdown open, and the dialog:

![Dropdown](media/form-select.jpg)
![Dialog](media/form-dialog.jpg)

### A form from a schema

[Schema.cs](../sample/Schema.cs) holds no field of its own. It reads a JSON Schema with `Json`, draws one control for
each property (a text field, a dropdown for an `enum`, a tick box for a `boolean`), checks `required` and `integer`
on Save, and shows the JSON document a server would get. Change the schema text and the form changes.

![A form drawn from a JSON Schema](media/schema-filled.jpg)

Controls drawn in a loop take one more argument, a number, so the message says which one it was:
`v.Field(label, text, msg, i)`, `v.Checkbox(label, on, msg, i)` and
`v.Select(placeholder, options, selected, open, toggle, pick, i)`, where `toggle` carries it in `value.Number` and
`pick` in `value.Change`.

A date is a `Field` for now: there is no calendar control yet. Sorting and paging are yours to write, as in
[Form.cs](../sample/Form.cs): the grid draws the rows you give it.

## Pictures and time

| Call | What it draws |
|---|---|
| `v.Image("photo.png", 320, 160)` | A PNG, JPEG, GIF or WebP file, at that size. |
| `v.Avatar("face.png", "AO", 48)` | The picture cut round, or the initials when the file is "" or cannot be read. |

A picture is loaded the first time it is drawn and kept; a file that is not a picture stays empty and is not tried
again. The path is read from the folder the program runs in.

For a clock, or to ask a server for news, `App.Run` takes two more arguments after the layout: a message and how
often it is sent, in milliseconds.

```csharp
App.Run<State, Msg>("Clock", 400, 300, new State(), Draw, On, Layout.Padded, Msg.Tick, 1000);
```

`Layout.Padded` is the usual margin, `Layout.Edge` reaches the window's edges. See `sample/Pictures.cs`.

![Pictures and avatars](media/pictures.jpg)

## Making the pictures again

```bash
./sangre.sh build sample/Gallery.cs && for p in 0 1 2 3 4 5 6; do GALLERY_PAGE=$p ./shot.sh gallery out/g$p.png; done
```

`GALLERY_PAGE` picks the page the window opens on, and `GALLERY_MENU=0` opens the File menu. `shot.sh` renders the
window to a file without showing it. The form's pictures: `FORM_SHOW=select ./shot.sh form out/f.png` (or `dialog`,
or nothing).
