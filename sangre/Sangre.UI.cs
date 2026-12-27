// The C# face of Blood's native UI library. Sangre reads these declarations to type-check
// your program and replaces every call with the Blood equivalent, so the bodies are empty:
// a UI program runs only as a Sangre native build, not on .NET.
using System;

namespace Sangre
{
    public sealed class View
    {
        public void Label(string text) { }
        public void Button<TMsg>(string label, TMsg msg) where TMsg : Enum { }
        public void Switch<TMsg>(string label, bool on, TMsg msg) where TMsg : Enum { }
        public void Row(Action<View> body) { }
        public void Column(Action<View> body) { }
        public void Space() { }
    }

    public delegate void Update<TState, TMsg>(ref TState state, TMsg msg);

    public static class App
    {
        // Opens one window. `draw` describes the window from the state; `update` changes the state for a message.
        public static void Run<TState, TMsg>(string title, int width, int height, TState state,
            Action<TState, View> draw, Update<TState, TMsg> update) where TState : struct where TMsg : Enum { }
    }
}
