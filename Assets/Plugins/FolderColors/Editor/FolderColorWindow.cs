using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace FolderColors
{
#if UNITY_7000_0_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    internal sealed class FolderColorWindow : EditorWindow
    {
        private const int BaseHeight = 340;
        private const int Columns = 9;
        private const int Pitch = 28;
        private static readonly Rect Wheel = new(17, 51, 198, 198);
        private static readonly Rect Brightness = new(239, 51, 18, 198);
        private static readonly GUIContent AddSwatch = new("+", "Save current color");

        private FolderColorSettings settings;
        private HashSet<string> folders;
        private GUIContent caption;
        private string hex;
        private float hue, saturation, value;
        private Texture2D wheelTexture, brightnessTexture;
        private Vector2 scroll;

        private Color Current => Color.HSVToRGB(hue, saturation, value);

        internal static void Open(FolderColorSettings settings, HashSet<string> folders)
        {
            var window = CreateInstance<FolderColorWindow>();
            window.settings = settings;
            window.folders = folders;
            var first = folders.First();
            var title = folders.Count > 1 ? $"{folders.Count} folders" :
                Path.GetFileName(AssetDatabase.GUIDToAssetPath(first));
            window.caption = new GUIContent(title, title);
            Color initial = settings.TryGetColor(first, out var color) ? color : new Color32(82, 173, 255, 255);
            window.SyncColor(initial, preview: false);
            window.wantsMouseMove = true;
            var anchor = Event.current != null
                ? GUIUtility.GUIToScreenPoint(Event.current.mousePosition)
                : focusedWindow ? focusedWindow.position.center : new Vector2(300, 300);
            int rows = settings.Palette.Count < Columns ? 1 : 2;
            window.ShowAsDropDown(new Rect(anchor, Vector2.zero), new Vector2(280, BaseHeight + rows * Pitch));
        }

        private void OnDisable()
        {
            FolderColorProject.Preview();
            DestroyImmediate(wheelTexture);
            DestroyImmediate(brightnessTexture);
        }

        private void OnGUI()
        {
            var evt = Event.current;
            if (!settings || folders == null || evt.type == EventType.KeyDown && evt.keyCode == KeyCode.Escape)
            {
                Close();
                return;
            }

            if (evt.type == EventType.MouseMove)
                Repaint();

            DrawPicker();
            FolderColorProject.DrawIcon(new Rect(12, 7, 30, 30), Current);
            GUI.Label(new Rect(48, 12, 132, 20), caption, EditorStyles.boldLabel);
            var input = EditorGUI.TextField(new Rect(186, 12, 80, 20), hex).Trim();
            var code = input.StartsWith("#", StringComparison.Ordinal) ? input : "#" + input;
            bool valid = ColorUtility.TryParseHtmlString(code, out var parsed) && code.Length == 7;
            if (input != hex && valid)
                SyncColor(parsed);
            else
                hex = input;

            DrawPalette(valid);
            float y = position.height - 38;
            bool reset = GUI.Button(new Rect(14, y, 64, 24), "Reset");
            bool cancel = GUI.Button(new Rect(112, y, 72, 24), "Cancel");

            using var disabled = new EditorGUI.DisabledScope(!valid);
            var background = GUI.backgroundColor;
            GUI.backgroundColor = new Color(0.48f, 0.78f, 1f);
            bool apply = GUI.Button(new Rect(190, y, 76, 24), "Apply");
            GUI.backgroundColor = background;
            bool submit = reset || apply || (valid && evt.type == EventType.KeyDown && evt.keyCode == KeyCode.Return);
            if (submit)
                Save("Set Folder Color", () => settings.SetColor(folders, reset ? null : Current));
            if (cancel || submit)
                Close();
        }

        private void SyncColor(Color? rgb = null, bool preview = true)
        {
            // Preserve hue and saturation when dragging brightness all the way to black.
            if (rgb.HasValue)
                Color.RGBToHSV(rgb.Value, out hue, out saturation, out value);
            var color = Current;
            hex = "#" + ColorUtility.ToHtmlStringRGB(color);
            if (!preview)
                return;

            FolderColorProject.Preview(folders, color);
            Repaint();
        }

        private void Save(string label, Action edit)
        {
            Undo.RecordObject(settings, label);
            edit();
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssetIfDirty(settings);
        }

        private void DrawPalette(bool valid)
        {
            GUI.Label(new Rect(14, 261, 120, 18), "Saved colors", EditorStyles.boldLabel);
            GUI.Label(new Rect(155, 261, 112, 18), "Right-click to remove", EditorStyles.miniLabel);
            var palette = settings.Palette;
            var viewport = new Rect(14, 285, 264, position.height - BaseHeight);
            var content = new Rect(0, 0, Columns * Pitch - 4, Pitch * (palette.Count / Columns + 1));
            scroll = GUI.BeginScrollView(viewport, scroll, content);
            int first = Mathf.Max(0, Mathf.FloorToInt(scroll.y / Pitch)) * Columns;
            int end = Mathf.CeilToInt((scroll.y + viewport.height) / Pitch) * Columns;
            for (int i = first; i < end && i < palette.Count; i++)
            {
                var rect = Cell(i);
                var swatch = palette[i];
                var code = "#" + swatch;
                if (!ColorUtility.TryParseHtmlString(code, out var color))
                    continue;

                var evt = Event.current;
                bool hover = rect.Contains(evt.mousePosition);
                if (hover && evt.type == EventType.MouseDown && evt.button == 1)
                {
                    evt.Use();
                    Save("Remove Saved Color", () => settings.RemoveSwatch(swatch));
                    break;
                }

                if (GUI.Button(rect, new GUIContent("", code), GUIStyle.none))
                {
                    GUI.FocusControl(null);
                    SyncColor(color);
                }

                if (hover || hex == code)
                    Fill(rect, Color.white, 5);
                Fill(new Rect(rect.x + 2, rect.y + 2, 20, 20), color, 4);
            }

            using (new EditorGUI.DisabledScope(!valid))
                if (GUI.Button(Cell(palette.Count), AddSwatch))
                    Save("Save Folder Color", () => settings.SaveSwatch(Current));
            GUI.EndScrollView();
        }

        private static Rect Cell(int index) => new(index % Columns * Pitch, index / Columns * Pitch, 24, 24);

        private void DrawPicker()
        {
            var mouse = Event.current.mousePosition;
            float radius = Wheel.width / 2;
            var offset = (mouse - Wheel.center) / radius;
            if (Drag(offset.sqrMagnitude <= 1))
            {
                hue = HueAt(offset.x, -offset.y);
                saturation = Mathf.Clamp01(offset.magnitude);
                SyncColor();
            }
            if (Drag(Brightness.Contains(mouse)))
            {
                value = Mathf.InverseLerp(Brightness.yMax, Brightness.y, mouse.y);
                SyncColor();
            }

            if (Event.current.type != EventType.Repaint)
                return;
            if (!wheelTexture)
                CreateTextures();
            GUI.DrawTexture(Wheel, wheelTexture, ScaleMode.StretchToFill, true, 0, new Color(value, value, value), 0, 0);
            GUI.DrawTexture(Brightness, brightnessTexture, ScaleMode.StretchToFill, true, 0,
                Color.HSVToRGB(hue, saturation, 1), 0, 3);

            float angle = hue * 2 * Mathf.PI;
            Handle(Wheel.center + radius * saturation * new Vector2(Mathf.Cos(angle), -Mathf.Sin(angle)));
            Handle(new Vector2(Brightness.center.x, Brightness.yMax - value * Brightness.height));
        }

        private static bool Drag(bool inside)
        {
            int id = GUIUtility.GetControlID(FocusType.Passive);
            var evt = Event.current;
            if (evt.type == EventType.MouseDown && inside && evt.button == 0)
            {
                GUI.FocusControl(null);
                GUIUtility.hotControl = id;
            }
            else if (GUIUtility.hotControl != id || evt.type is not (EventType.MouseDrag or EventType.MouseUp))
                return false;

            if (evt.type == EventType.MouseUp)
                GUIUtility.hotControl = 0;
            evt.Use();
            return GUIUtility.hotControl == id;
        }

        private static void Fill(Rect rect, Color color, float radius) =>
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, color, 0, radius);

        private void Handle(Vector2 point)
        {
            Fill(new Rect(point.x - 8, point.y - 8, 16, 16), Color.black, 8);
            Fill(new Rect(point.x - 7, point.y - 7, 14, 14), Color.white, 7);
            Fill(new Rect(point.x - 5, point.y - 5, 10, 10), Current, 5);
        }

        private static float HueAt(float x, float y) => Mathf.Repeat(Mathf.Atan2(y, x) / (2 * Mathf.PI), 1);

        private void CreateTextures()
        {
            const int size = 400;
            wheelTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
                { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f) / (size / 2f) - Vector2.one;
                float distance = p.magnitude;
                if (distance > 1)
                    continue;

                var color = Color.HSVToRGB(HueAt(p.x, p.y), distance, 1);
                color.a = Mathf.Clamp01((1 - distance) * size / 4);
                pixels[y * size + x] = color;
            }
            wheelTexture.SetPixels32(pixels);
            wheelTexture.Apply(false, true);

            brightnessTexture = new Texture2D(1, 256, TextureFormat.RGBA32, false)
                { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 256; y++)
                brightnessTexture.SetPixel(0, y, Color.Lerp(Color.black, Color.white, y / 255f));
            brightnessTexture.Apply(false, true);
        }
    }
}
