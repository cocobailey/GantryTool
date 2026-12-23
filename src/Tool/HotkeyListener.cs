using System;
using UnityEngine;

namespace GantryTool.Tool
{
    /// <summary>
    /// The shortcut (Ctrl+Shift+G unless changed in the options) toggles the gantry tool. Lives on its own GameObject so it works whether the tool's button
    /// is our floating one or Unified UI's.
    /// </summary>
    public sealed class HotkeyListener : MonoBehaviour
    {
        public GantryPlaceTool Tool;

        /// <summary>The shortcuts to choose from. Saved by index, so only add at the end.</summary>
        public static readonly string[] Choices =
        {
            "Ctrl+Shift+G", "Ctrl+Alt+G", "Alt+Shift+G", "Ctrl+Shift+Y", "Ctrl+Alt+Y", "None"
        };

        public static string Current => Choices[Settings.Current.Hotkey < Choices.Length ? Settings.Current.Hotkey : 0];

        /// <summary>True if a shortcut's modifiers are held, and no others, so Ctrl+Shift+Alt+G isn't Ctrl+Shift+G.</summary>
        public static bool Matches(string choice, char key, bool ctrl, bool shift, bool alt)
        {
            return choice.EndsWith("+" + key, StringComparison.Ordinal) && ctrl == choice.Contains("Ctrl") &&
                   shift == choice.Contains("Shift") && alt == choice.Contains("Alt");
        }

        public static HotkeyListener Create(GantryPlaceTool tool)
        {
            var go = new GameObject("GantryToolHotkey");
            var listener = go.AddComponent<HotkeyListener>();
            listener.Tool = tool;
            return listener;
        }

        private void Update()
        {
            char key = Input.GetKeyDown(KeyCode.G) ? 'G' : Input.GetKeyDown(KeyCode.Y) ? 'Y' : '\0';
            if (key != '\0' && !ColossalFramework.UI.UIView.HasInputFocus() && Matches(Current, key,
                Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl),
                Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift),
                Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt)))
            {
                Toggle(Tool);
            }
        }

        /// <summary>Activates the tool, or returns to the default tool if it's already active.</summary>
        public static void Toggle(GantryPlaceTool tool)
        {
            try
            {
                if (tool == null)
                {
                    return;
                }

                ToolController controller = ToolsModifierControl.toolController;
                if (controller.CurrentTool == tool)
                {
                    ToolsModifierControl.SetTool<DefaultTool>();
                }
                else
                {
                    controller.CurrentTool = tool;
                }
            }
            catch (Exception e)
            {
                Log.Error("Toggle tool failed", e);
            }
        }
    }
}
