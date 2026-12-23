using System.Reflection;
using ColossalFramework.UI;
using UnityEngine;

namespace GantryTool.UI
{
    /// <summary>
    /// Copy, cut, paste and select all in the mod's text boxes. The game's own only know Ctrl, never Cmd, and its clipboard
    /// doesn't always give Chinese, Japanese or Korean text on a Mac, so this reads Unity's.
    /// </summary>
    public static class TextKeys
    {
        private static readonly FieldInfo Cursor = typeof(UITextField).GetField("m_CursorIndex", BindingFlags.Instance | BindingFlags.NonPublic);

        public static bool Command
        {
            get { return Input.GetKey(KeyCode.LeftCommand) || Input.GetKey(KeyCode.RightCommand); }
        }

        public static void Attach(UITextField field)
        {
            field.eventKeyDown += OnKeyDown;
            field.eventKeyPress += (c, p) =>
            {
                if (Command)
                {
                    p.Use(); // Cmd+V shouldn't type a v as well
                }
            };
        }

        private static void OnKeyDown(UIComponent c, UIKeyEventParameter p)
        {
            var field = c as UITextField;
            if (field == null || p.used || !(p.control || Command))
            {
                return;
            }

            switch (p.keycode)
            {
                case KeyCode.A:
                    field.SelectAll();
                    break;
                case KeyCode.C:
                case KeyCode.X:
                    int from = Mathf.Min(field.selectionStart, field.selectionEnd), length = Mathf.Abs(field.selectionEnd - field.selectionStart);
                    if (length > 0)
                    {
                        GUIUtility.systemCopyBuffer = field.text.Substring(from, length);
                        if (p.keycode == KeyCode.X)
                        {
                            Insert(field, "");
                        }
                    }

                    break;
                case KeyCode.V:
                    string text = GUIUtility.systemCopyBuffer;
                    string own = ColossalFramework.Clipboard.text;
                    Log.Debug("Pasting " + Describe(text) + "; the game's own clipboard has " + Describe(own));
                    Insert(field, Clean(string.IsNullOrEmpty(text) ? own : text));
                    break;
                default:
                    return;
            }

            p.Use();
        }

        /// <summary>What kind of text it is, not what it says.</summary>
        private static string Describe(string text)
        {
            int other = 0;
            foreach (char c in text ?? "")
            {
                other += c > 127 ? 1 : 0;
            }

            return (text ?? "").Length + " letters, " + other + " of them not plain English";
        }

        /// <summary>One line of text, without tabs, line ends or anything else that can't be typed.</summary>
        public static string Clean(string text)
        {
            var clean = new System.Text.StringBuilder();
            foreach (char c in text ?? "")
            {
                if (!char.IsControl(c))
                {
                    clean.Append(c);
                }
            }

            return clean.ToString();
        }

        /// <summary>Text with some put in place of what's selected, or at the cursor; no longer than <paramref name="max"/>.</summary>
        public static string Put(string text, int start, int end, int cursor, string added, int max, out int after)
        {
            int from = Mathf.Clamp(start != end ? Mathf.Min(start, end) : cursor, 0, text.Length);
            int to = Mathf.Clamp(start != end ? Mathf.Max(start, end) : cursor, 0, text.Length);
            int room = Mathf.Max(0, max - (text.Length - (to - from)));
            added = added.Length > room ? added.Substring(0, room) : added;
            after = from + added.Length;
            return text.Substring(0, from) + added + text.Substring(to);
        }

        private static void Insert(UITextField field, string added)
        {
            int cursor = Cursor != null ? (int)Cursor.GetValue(field) : field.text.Length;
            int after;
            field.text = Put(field.text, field.selectionStart, field.selectionEnd, cursor, added, field.maxLength, out after);
            field.MoveToEnd();
            for (int i = field.text.Length; i > after; i--)
            {
                field.MoveToPreviousChar();
            }
        }
    }
}
