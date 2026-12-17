using System;
using HamMerchant;
using UnityEngine;
using UnityEngine.UI;

// Model the composition offset used by uGUI. The notebook's overrides run unchanged.
namespace UnityEngine {
    enum IMECompositionMode { Off, On }
    static class Input {
        internal static string compositionString = "";
        internal static IMECompositionMode imeCompositionMode;
    }
    static class Mathf {
        internal static int Clamp(int value, int min, int max) => Math.Clamp(value, min, max);
        internal static int Min(int a, int b) => Math.Min(a, b);
        internal static int Max(int a, int b) => Math.Max(a, b);
    }
    namespace EventSystems {
        class BaseEventData { }
        class EventSystem {
            internal static EventSystem current = new EventSystem();
            internal object currentSelectedGameObject;
            public static implicit operator bool(EventSystem system) => system != null;
        }
    }
    namespace UI {
        class InputField {
            protected string m_Text = "";
            protected int m_CaretPosition, m_CaretSelectPosition;
            internal bool isFocused = true, readOnly;
            internal Action<string> onValueChanged = _ => { };
            internal string Text => m_Text;
            internal int Caret => m_CaretPosition;
            internal int Anchor => m_CaretSelectPosition;
            internal void Select(string text, int caret, int anchor) {
                m_Text = text;
                m_CaretPosition = caret;
                m_CaretSelectPosition = anchor;
            }

            protected void UpdateLabel() { }
            public virtual void OnUpdateSelected(EventSystems.BaseEventData data) { }
            internal object gameObject = new object();
            protected virtual void OnDisable() { isFocused = false; }
            internal void Disable() => OnDisable();
            protected virtual void LateUpdate() { }
            internal void Frame() => LateUpdate();
            internal void Commit(char c) => Append(c);
            protected virtual void Append(char c) {
                if (readOnly) return;
                int offset = Input.compositionString.Length;
                if (Caret != Anchor) {
                    int start = Math.Min(Caret, Anchor) + offset;
                    m_Text = m_Text.Remove(start, Math.Abs(Caret - Anchor));
                    m_CaretPosition = start;
                }
                m_Text = m_Text.Insert(Caret, c.ToString());
                m_CaretPosition = m_CaretSelectPosition = Math.Min(m_Text.Length, Caret + 1 + offset);
                onValueChanged(m_Text);
            }
        }
    }
}

static class EInput {
    internal static bool isInputFieldActive;
    internal static int enables, disables;
    internal static void ToggleIME(bool on) {
        if (on) enables++;
        else disables++;
        Input.imeCompositionMode = on ? IMECompositionMode.On : IMECompositionMode.Off;
    }
    internal static void DisableIME() => ToggleIME(false);
}

public static class SearchChecks {
    static int count;
    static void Check(bool ok, string name) {
        if (!ok) throw new Exception(name);
        count++;
    }

    public static int Run() {
        Input.compositionString = "한";
        var original = new InputField();
        original.Select("shop", 0, 4);
        bool reproduced = false;
        try { original.Commit('한'); }
        catch (ArgumentOutOfRangeException) { reproduced = true; }
        Check(reproduced, "the unguarded field exceeds the committed text length");

        var search = new NotebookSearch();
        int changes = 0;
        string query = "";
        search.onValueChanged = text => { changes++; query = text; };
        search.Select("shop", 0, 4);
        search.Commit('한');
        Check(search.Text == "한" && query == "한" && changes == 1, "replace all with a single edit");
        search.Select("abcdef", 4, 1);
        search.OnUpdateSelected(null);
        search.Frame();
        Check(query == "aef" && changes == 2 && search.Caret == 1 && search.Anchor == 1, "reverse selection consumed once");
        search.Commit('가');
        search.Commit('게');
        Check(query == "a가게ef" && search.Caret == 3 && search.Anchor == 3, "no composition offset in committed caret");
        search.Select("ab", 0, 4);
        Input.compositionString = "";
        search.Commit('x');
        Check(query == "x" && search.Caret == 1, "stale selection after text shrinks");
        search.Select("abc", 2, 1);
        search.Frame();
        Check(search.Text == "abc" && search.Anchor == 1, "ordinary selection is left alone");
        Input.compositionString = "中";
        search.readOnly = true;
        search.Frame();
        search.Commit('中');
        Check(search.Text == "abc", "read-only field");
        search.readOnly = false;
        search.isFocused = false;
        search.Frame();
        Check(search.Text == "abc", "another field is composing");
        search.isFocused = true;
        search.Frame();
        Check(search.Text == "ac" && query == "ac", "selection prepared before rendering");
        Input.compositionString = "";
        var system = UnityEngine.EventSystems.EventSystem.current;
        system.currentSelectedGameObject = search.gameObject;
        int enables = EInput.enables, disables = EInput.disables;
        search.OnApplicationFocus(false);
        Input.imeCompositionMode = IMECompositionMode.Off;
        search.Frame();
        Check(EInput.enables == enables, "no background activation");
        search.OnApplicationFocus(true);
        search.Frame();
        Check(Input.imeCompositionMode == IMECompositionMode.On && EInput.enables == enables + 1 && EInput.disables == disables + 1, "restart after Alt+Tab");
        search.Frame();
        Check(EInput.enables == enables + 1, "no repeated restart");
        Input.imeCompositionMode = IMECompositionMode.Off;
        search.Frame();
        Check(Input.imeCompositionMode == IMECompositionMode.On, "re-enable during retained focus");
        search.isFocused = false;
        search.Frame();
        Check(Input.imeCompositionMode == IMECompositionMode.Off, "release on blur");
        search.OnApplicationFocus(true);
        search.Frame();
        Check(Input.imeCompositionMode == IMECompositionMode.Off, "unfocused field ignores app focus");
        search.isFocused = true;
        search.Frame();
        search.Disable();
        Check(Input.imeCompositionMode == IMECompositionMode.Off, "release on window close");
        search.isFocused = true;
        search.Frame();
        system.currentSelectedGameObject = new object();
        EInput.isInputFieldActive = true;
        search.Disable();
        Check(Input.imeCompositionMode == IMECompositionMode.On, "preserve another field's ownership");
        return count;
    }
}
