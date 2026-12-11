using Jotunn.Managers;
using UnityEngine;
using UnityEngine.UI;
using static ValeriusUI.NativeUI;

namespace ValeriusUI
{
    public static partial class UI
    {
        public sealed class Notification
        {
            public GameObject Root;
            public Text Title;
            public Text Detail;

            public void SetTitle(string title) { if (Title.text != title) Title.text = title; }
            public void SetText(string detail) { if (Detail.text != detail) Detail.text = detail; }
            public void SetTitleFont(Font font) => SetTextFont(Title, font ?? NativeHeadingFont());
            public void SetDetailFont(Font font) => SetTextFont(Detail, font);
        }

        public static Notification CreateNotification(Transform parent, string title, string detail,
            Font titleFont = null, Font detailFont = null)
        {
            GameObject panel = GUIManager.Instance.CreateWoodpanel(parent,
                new Vector2(0.5f, 0.86f), new Vector2(0.5f, 0.86f),
                Vector2.zero, 560f, 90f, false);
            panel.name = "UI_Notification";
            return new Notification
            {
                Root = panel,
                Title = CreateText(panel.transform, title, new Rect(12, 9, 536, 35), 23, titleFont ?? NativeHeadingFont(), NativeHeadingColor),
                Detail = CreateText(panel.transform, detail, new Rect(12, 44, 536, 33), 16, detailFont)
            };
        }
    }
}
