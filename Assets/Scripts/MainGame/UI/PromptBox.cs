using UnityEngine;

// Draws the "Press E to ..." hints as a readable box at the bottom of the screen.
// Call it from OnGUI. Wrap the key in <k></k> to colour it, e.g. "Press <k>E</k> to open".
// slot 0 is the lowest row, slot 1 sits just above it (so two hints never overlap).
public static class PromptBox
{
    static readonly Color Panel = new Color(0.09f, 0.12f, 0.24f, 0.94f);   // the navy of the suspicion bar and doors
    static readonly Color Edge = new Color(0.98f, 0.82f, 0.18f, 1f);       // the yellow of the door locks
    const string KeyColour = "#FFD23F";

    static GUIStyle style;
    static Texture2D background;
    static int styledForHeight;

    public static void Draw(string text, int slot = 0)
    {
        EnsureStyle();

        string rich = text.Replace("<k>", "<color=" + KeyColour + "><b>").Replace("</k>", "</b></color>");
        var content = new GUIContent(rich);

        Vector2 size = style.CalcSize(content);
        float width = Mathf.Min(size.x, Screen.width * 0.9f);
        float height = size.y;
        float gap = Screen.height * 0.012f;
        float bottom = Screen.height * 0.05f;

        var rect = new Rect((Screen.width - width) / 2f, Screen.height - bottom - height - slot * (height + gap), width, height);
        GUI.Box(rect, content, style);
    }

    static void EnsureStyle()
    {
        if (style != null && background != null && styledForHeight == Screen.height) return;
        styledForHeight = Screen.height;

        if (background == null)
        {
            // 8x8 texture: a 2px yellow edge around a navy middle, stretched with 9-slicing
            background = new Texture2D(8, 8) { filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave };
            for (int x = 0; x < 8; x++)
                for (int y = 0; y < 8; y++)
                    background.SetPixel(x, y, x < 2 || y < 2 || x > 5 || y > 5 ? Edge : Panel);
            background.Apply();
        }

        int fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.028f), 14, 40);
        int pad = Mathf.RoundToInt(fontSize * 0.8f);

        style = new GUIStyle(GUI.skin.box)
        {
            fontSize = fontSize,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            richText = true,
            wordWrap = false,
            border = new RectOffset(3, 3, 3, 3),
            padding = new RectOffset(pad, pad, pad / 2, pad / 2),
        };
        style.normal.background = background;
        style.normal.textColor = Color.white;
    }
}
