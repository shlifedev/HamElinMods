using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HamMerchant {
    internal sealed class NotebookSearch : InputField {
        bool appFocused = true, restartIme, heldIme;

        // Elin can disable IME on returning to the game. Wait until all focus
        // callbacks have run and the field has processed its own focus changes.
        internal void OnApplicationFocus(bool active) {
            appFocused = active;
            restartIme = active && isFocused;
        }

        void ReleaseIme() {
            restartIme = false;
            if (!heldIme) return;
            heldIme = false;
            var system = EventSystem.current;
            var selected = system ? system.currentSelectedGameObject : null;
            if (selected != null && selected != gameObject && EInput.isInputFieldActive) return;
            EInput.DisableIME();
        }

        protected override void OnDisable() {
            base.OnDisable();
            ReleaseIme();
        }

        // Unity's selection getters include uncommitted IME text. Delete the selected
        // range in the committed string before Unity uses those getters in Append/Delete.
        void PrepareSelection(bool notify) {
            int length = m_Text.Length;
            m_CaretPosition = Mathf.Clamp(m_CaretPosition, 0, length);
            m_CaretSelectPosition = Mathf.Clamp(m_CaretSelectPosition, 0, length);
            if (!isFocused || readOnly || m_CaretPosition == m_CaretSelectPosition || string.IsNullOrEmpty(Input.compositionString)) return;
            int start = Mathf.Min(m_CaretPosition, m_CaretSelectPosition);
            int end = Mathf.Max(m_CaretPosition, m_CaretSelectPosition);
            m_Text = m_Text.Remove(start, end - start);
            m_CaretPosition = m_CaretSelectPosition = start;
            if (notify) {
                UpdateLabel();
                onValueChanged.Invoke(m_Text);
            }
        }

        public override void OnUpdateSelected(BaseEventData eventData) {
            PrepareSelection(true);
            base.OnUpdateSelected(eventData);
        }

        protected override void LateUpdate() {
            PrepareSelection(true);
            base.LateUpdate();
            if (!isFocused || readOnly) { ReleaseIme(); return; }
            if (!appFocused) return;
            if (restartIme) EInput.ToggleIME(false);
            if (restartIme || Input.imeCompositionMode != IMECompositionMode.On) EInput.ToggleIME(true);
            heldIme = true;
            restartIme = false;
        }

        protected override void Append(char input) {
            if (readOnly || char.IsSurrogate(input) || input == '\0') return;
            PrepareSelection(false);
            int before = m_Text.Length;
            int caret = m_CaretPosition;
            base.Append(input);
            // Unity's Insert advances by the composition length too. Only committed
            // characters count when typing in the middle of an existing search.
            if (m_Text.Length > before && !string.IsNullOrEmpty(Input.compositionString)) {
                m_CaretPosition = m_CaretSelectPosition = caret + (m_Text.Length - before);
                UpdateLabel();
            }
        }
    }
}
