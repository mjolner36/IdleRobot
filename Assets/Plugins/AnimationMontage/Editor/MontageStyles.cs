using UnityEditor;
using UnityEngine;

namespace AnimationMontages.Editor
{
    public sealed partial class MontageEditorWindow
    {
        // Initialize styles on the first GUI pass, when the editor skin is available.
        private static class UI
        {
            public static readonly Color Base = new Color32(27, 30, 36, 255);
            public static readonly Color Bar = new Color32(37, 41, 49, 255);
            public static readonly Color Line = new Color32(18, 21, 26, 255);
            public static readonly Color Edge = new Color32(66, 73, 86, 255);
            public static readonly Color Button = new Color32(49, 55, 65, 255);
            public static readonly Color Hover = new Color32(63, 71, 84, 255);
            public static readonly Color Text = new Color32(233, 237, 245, 255);
            public static readonly Color Muted = new Color32(172, 182, 199, 255);
            public static readonly Color Blue = new Color32(124, 180, 255, 255);
            public static readonly Color Green = new Color32(87, 215, 187, 255);
            public static readonly Color Amber = new Color32(255, 190, 95, 255);
            public static readonly Color Coral = new Color32(255, 112, 107, 255);
            public static readonly Color Accent = new Color32(50, 111, 205, 255);
            public static readonly Color Panel = EditorGUIUtility.isProSkin ? new Color32(42, 46, 54, 255)
                : new Color32(202, 206, 212, 255);
            public static readonly GUIStyle Title = Label(14, Text, bold: true);
            public static readonly GUIStyle Body = Label(12, Text);
            public static readonly GUIStyle Strong = Label(12, Text, bold: true);
            public static readonly GUIStyle Middle = Label(12, Text, TextAnchor.MiddleCenter, true);
            public static readonly GUIStyle Caption = Label(11, Muted);
            public static readonly GUIStyle Center = Label(11, Muted, TextAnchor.MiddleCenter);
            public static readonly GUIStyle End = Label(11, Muted, TextAnchor.MiddleRight);
            public static readonly GUIStyle Section = Label(12, new Color32(190, 244, 231, 255), bold: true);
            public static readonly GUIStyle Notify = Label(12, Amber, bold: true);
            public static readonly GUIStyle Heading = Label(13, EditorGUIUtility.isProSkin ? Text : Base, bold: true);
            public static readonly GUIStyle FieldLabel = Label(11, EditorGUIUtility.isProSkin ? Muted : Bar);

            private static GUIStyle Label(int size, Color color, TextAnchor alignment = TextAnchor.MiddleLeft,
                bool bold = false)
            {
                return new GUIStyle(EditorStyles.label)
                {
                    fontSize = size,
                    fontStyle = bold ? FontStyle.Bold : FontStyle.Normal,
                    alignment = alignment,
                    clipping = TextClipping.Clip,
                    padding = new RectOffset(),
                    normal = { textColor = color }
                };
            }

            public static void Fill(Rect rect, Color color, float radius = 0f)
            {
                if (Event.current.type != EventType.Repaint || rect.width <= 0 || rect.height <= 0)
                    return;

                if (radius == 0)
                    EditorGUI.DrawRect(rect, color);
                else
                    GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, color, 0f, radius);
            }

            public static void Polygon(Color color, params Vector3[] points)
            {
                if (Event.current.type != EventType.Repaint)
                    return;

                using var scope = new Handles.DrawingScope(color);
                Handles.DrawAAConvexPolygon(points);
            }

            public static void Diamond(float x, float y, float r, Color color)
            {
                Polygon(color, new Vector2(x, y - r), new Vector2(x + r, y),
                    new Vector2(x, y + r), new Vector2(x - r, y));
            }

            public static void Triangle(float x, float y, float size, Color color)
            {
                float height = Mathf.Abs(size);
                Polygon(color, new Vector2(x - size * .6f, y - height),
                    new Vector2(x + size, y), new Vector2(x - size * .6f, y + height));
            }

            public static void Plus(float x, float y, Color color)
            {
                Fill(new Rect(x - 5, y - 1, 10, 2), color);
                Fill(new Rect(x - 1, y - 5, 2, 10), color);
            }

            public static bool Action(Rect rect, string tooltip, bool primary = false)
            {
                bool hover = GUI.enabled && rect.Contains(Event.current.mousePosition);
                var surface = primary ? Accent : Button;
                if (hover)
                    surface = primary ? Color.Lerp(Accent, Blue, .35f) : Hover;
                Fill(rect, primary ? surface : Edge, 4);
                if (!primary)
                    Fill(new Rect(rect.x + 1, rect.y + 1, rect.width - 2, rect.height - 2), surface, 3);
                if (GUI.enabled)
                    EditorGUIUtility.AddCursorRect(rect, MouseCursor.Link);
                return GUI.Button(rect, new GUIContent("", tooltip), GUIStyle.none);
            }

            public static bool TextButton(Rect rect, string label, string tooltip = null)
            {
                bool clicked = Action(rect, tooltip ?? label);
                GUI.Label(rect, label, Middle);
                return clicked;
            }

            public static Color Tint(Lane target) => target switch
            {
                Lane.Section => Green,
                Lane.Notify => Amber,
                _ => Blue
            };

            public static void TrackIcon(Lane target, float x, float y)
            {
                Color color = Tint(target);
                switch (target)
                {
                    case Lane.Section:
                        Fill(new Rect(x - 5, y - 6, 2, 13), color);
                        Fill(new Rect(x - 3, y - 6, 9, 7), color, 1f);
                        break;
                    case Lane.Notify:
                        Diamond(x, y, 6, color);
                        break;
                    default:
                        Fill(new Rect(x - 6, y - 5, 12, 3), color, 1f);
                        Fill(new Rect(x - 6, y, 8, 3), color, 1f);
                        Fill(new Rect(x - 6, y + 5, 10, 2), color, 1f);
                        break;
                }
            }
        }
    }
}
