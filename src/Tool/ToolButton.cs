using System;
using ColossalFramework.UI;
using UnityEngine;

namespace GantryTool.Tool
{
    /// <summary>
    /// Floating toggle button, used when Unified UI isn't enabled, or as well as it if the player asks for it in the
    /// options. Drag it by its top strip. (The shortcut is handled by HotkeyListener.)
    /// </summary>
    public sealed class ToolButton : UIButton
    {
        public GantryPlaceTool Tool;

        private UIDragHandle _drag;

        private static ToolButton _instance;
        private static GantryPlaceTool _tool;
        private static bool _inUnifiedUi;

        /// <summary>Called once the tool is there; <paramref name="inUnifiedUi"/> says whether Unified UI has a button for it.</summary>
        public static void Install(GantryPlaceTool tool, bool inUnifiedUi)
        {
            _tool = tool;
            _inUnifiedUi = inUnifiedUi;
            Refresh();
        }

        public static void Uninstall()
        {
            _tool = null;
            Refresh();
        }

        /// <summary>Shows or removes the button to match the options. Does nothing outside a city.</summary>
        public static void Refresh()
        {
            bool wanted = _tool != null && (!_inUnifiedUi || Settings.Current.AlwaysShowButton);
            if (wanted && _instance == null)
            {
                _instance = (ToolButton)UIView.GetAView().AddUIComponent(typeof(ToolButton));
                _instance.Tool = _tool;
            }
            else if (!wanted && _instance != null)
            {
                UnityEngine.Object.Destroy(_instance.gameObject);
                _instance = null;
            }
        }

        public override void Awake()
        {
            base.Awake();
            name = "GantryToolButton";
            size = new Vector2(46f, 46f);
            normalBgSprite = "OptionBase";
            hoveredBgSprite = "OptionBaseHovered";
            pressedBgSprite = "OptionBasePressed";
            focusedBgSprite = "OptionBase";
            text = "Π";
            textScale = 1.6f;
            textVerticalAlignment = UIVerticalAlignment.Middle;
            textHorizontalAlignment = UIHorizontalAlignment.Center;
            tooltip = "Gantry and Signs Tool (" + HotkeyListener.Current + ")";

            _drag = AddUIComponent<UIDragHandle>();
            _drag.width = width;
            _drag.height = 12f;
            _drag.relativePosition = Vector3.zero;
            _drag.target = this;
        }

        public override void Start()
        {
            base.Start();
            // Next to where Reversible Lanes puts its button (260,10) so both stay visible.
            relativePosition = new Vector3(316f, 10f);
            BringToFront();   // another mod's button may sit in the same place
        }

        protected override void OnClick(UIMouseEventParameter p)
        {
            base.OnClick(p);
            ToggleTool();
        }

        private void ToggleTool()
        {
            HotkeyListener.Toggle(Tool);
        }
    }
}
