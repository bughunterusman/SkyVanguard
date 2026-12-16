using UnityEngine;

namespace SkyVanguard
{
    public static class ViperTheme
    {
        public static readonly Color Obsidian = new Color(0.032f, 0.042f, 0.056f, 0.94f);
        public static readonly Color PanelInk = new Color(0.055f, 0.070f, 0.092f, 0.88f);
        public static readonly Color CardBg = new Color(0.082f, 0.102f, 0.128f, 0.90f);
        public static readonly Color CardHover = new Color(0.14f, 0.175f, 0.215f, 0.96f);
        public static readonly Color Gold = new Color(0.95f, 0.72f, 0.34f, 1f);
        public static readonly Color GoldDim = new Color(0.75f, 0.54f, 0.24f, 0.65f);
        public static readonly Color White = new Color(0.95f, 0.94f, 0.92f, 1f);
        public static readonly Color Muted = new Color(0.76f, 0.80f, 0.85f, 1f);
        public static readonly Color HudGreen = new Color(0.36f, 0.92f, 0.64f, 1f);
        public static readonly Color Danger = new Color(0.95f, 0.28f, 0.24f, 1f);

        private static GUIStyle labelCache;

        public static void Box(Rect r, Color c)
        {
            Color prev = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = prev;
        }

        public static void Line(Vector2 a, Vector2 b, Color color, float width)
        {
            Matrix4x4 saved = GUI.matrix;
            Vector2 d = b - a;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, a);
            Box(new Rect(a.x, a.y - width * 0.5f, d.magnitude, width), color);
            GUI.matrix = saved;
        }

        public static void Outline(Rect r, Color c, float thickness = 1f)
        {
            Box(new Rect(r.x, r.y, r.width, thickness), c);
            Box(new Rect(r.x, r.yMax - thickness, r.width, thickness), c);
            Box(new Rect(r.x, r.y, thickness, r.height), c);
            Box(new Rect(r.xMax - thickness, r.y, thickness, r.height), c);
        }

        public static void Text(Rect r, string text, int size, Color color, TextAnchor align = TextAnchor.UpperLeft, bool bold = false)
        {
            if (labelCache == null) labelCache = new GUIStyle(GUI.skin.label) { wordWrap = true };
            labelCache.fontSize = size;
            labelCache.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            labelCache.alignment = align;
            labelCache.normal.textColor = color;
            GUI.Label(r, text, labelCache);
        }

        public static void Text(float x, float y, float w, string text, int size, Color color, bool bold = false, TextAnchor align = TextAnchor.UpperLeft)
        {
            Text(new Rect(x, y, w, size * 2.2f), text, size, color, align, bold);
        }

        public static void ShadowText(Rect r, string text, int size, Color color, TextAnchor align = TextAnchor.UpperLeft, bool bold = false)
        {
            Rect s = new Rect(r.x + 1.5f, r.y + 1.5f, r.width, r.height);
            Text(s, text, size, new Color(0f, 0f, 0f, 0.68f), align, bold);
            Text(r, text, size, color, align, bold);
        }

        public static void ShadowText(float x, float y, float w, string text, int size, Color color, bool bold = false, TextAnchor align = TextAnchor.UpperLeft)
        {
            ShadowText(new Rect(x, y, w, size * 2.2f), text, size, color, align, bold);
        }

        public static bool Button(Rect rect, string caption, bool primary = false, string subtitle = null)
        {
            bool hover = rect.Contains(Event.current.mousePosition);
            Color bg = primary
                ? (hover ? new Color(1f, 0.80f, 0.45f) : Gold)
                : (hover ? CardHover : CardBg);
            Box(rect, bg);
            if (!primary) Outline(rect, hover ? Gold : new Color(1f, 1f, 1f, 0.12f), 1f);

            Color fg = primary ? Color.black : White;
            if (string.IsNullOrEmpty(subtitle))
            {
                Text(new Rect(rect.x + 16, rect.y, rect.width - 28, rect.height), caption, 16, fg, TextAnchor.MiddleLeft, primary);
            }
            else
            {
                Text(new Rect(rect.x + 16, rect.y + 6, rect.width - 28, 22), caption, 16, fg, TextAnchor.UpperLeft, true);
                Text(new Rect(rect.x + 16, rect.y + 26, rect.width - 28, 18), subtitle, 11, primary ? new Color(0.15f, 0.12f, 0.08f) : Muted);
            }
            return GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }

        public static void ProgressBar(Rect r, float fill01, Color fillCol, Color bgCol)
        {
            Box(r, bgCol);
            float clamped = Mathf.Clamp01(fill01);
            if (clamped > 0.001f)
                Box(new Rect(r.x, r.y, r.width * clamped, r.height), fillCol);
        }
    }
}
