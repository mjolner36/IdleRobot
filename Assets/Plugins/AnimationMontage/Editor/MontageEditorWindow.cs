using System.Linq;
using UnityEditor;
using UnityEngine;

namespace AnimationMontages.Editor
{
    public sealed partial class MontageEditorWindow : EditorWindow
    {
        private enum Lane { Slot, Section, Notify }

        private static readonly string[] Tabs = { "Slots", "Sections", "Notifies" };
        private static readonly string[] Lists = { "tracks", "sections", "notifies" };
        [SerializeField] private AnimationMontage montage;
        [SerializeField] private float time;
        [SerializeField] private Lane lane;
        [SerializeField] private int index;

        private readonly MontagePreview preview = new();
        private SerializedObject data;
        private MontageCursor cursor;
        private double lastTick;
        private Vector2 propertiesScroll;
        private int dirtyCount;

        private float Fps => Mathf.Max(1f, montage.Tracks.FirstOrDefault(t => t.Clip)?.Clip.frameRate ?? 60f);

        [MenuItem("Window/Animation/Animation Montage")]
        private static void ShowWindow()
        {
            var window = GetWindow<MontageEditorWindow>();
            if (Selection.activeObject is AnimationMontage selected)
                window.Edit(selected);
        }

        public static void Open(AnimationMontage montage)
        {
            GetWindow<MontageEditorWindow>().Edit(montage);
        }

        private void OnEnable()
        {
            titleContent = new GUIContent("Animation Montage");
            minSize = new Vector2(760, 510);
            wantsMouseMove = true;
            Undo.undoRedoPerformed += Refresh;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        private void OnDisable()
        {
            Undo.undoRedoPerformed -= Refresh;
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            Refresh();
        }

        private void OnPlayModeChanged(PlayModeStateChange _) => Refresh();

        private void OnProjectChange() => Refresh();

        private void Refresh()
        {
            cursor = null;
            data?.Dispose();
            data = null;
            preview.Dispose();
            Repaint();
        }

        private void Edit(AnimationMontage asset)
        {
            Refresh();
            montage = asset;
            time = 0;
            lane = Lane.Slot;
            index = 0;
            propertiesScroll = Vector2.zero;
            tracksScroll = Vector2.zero;
        }

        private void Update()
        {
            if (data != null && (!montage || dirtyCount != EditorUtility.GetDirtyCount(montage)))
                Refresh();
            if (cursor == null)
                return;

            double now = EditorApplication.timeSinceStartup;
            cursor.Advance((float)(now - lastTick));
            lastTick = now;
            time = cursor.Time;
            if (cursor.IsComplete)
                cursor = null;
            Repaint();
        }

        private void Seek(float value)
        {
            cursor = null;
            time = Mathf.Clamp(value, 0, montage.Duration);
            Repaint();
        }

        private void TogglePlayback()
        {
            if (cursor != null)
            {
                cursor = null;
                return;
            }
            if (montage.ValidationError != null)
                return;

            cursor = new MontageCursor(montage);
            if (time > 0 && time < montage.Duration)
                cursor.Seek(time);
            time = cursor.Time;
            lastTick = EditorApplication.timeSinceStartup;
        }

        private const int ToolbarHeight = 44;
        private static readonly GUIContent OrbitHint = new("Drag to orbit    ·    Scroll to zoom    ·    Double-click to reset");

        private void OnGUI()
        {
            if (Event.current.type == EventType.MouseMove)
                Repaint();

            // The selected tab can change on mouse down. Allocate before tab-specific controls.
            int scrubId = GUIUtility.GetControlID(FocusType.Passive);
            UI.Fill(new Rect(0, 0, position.width, position.height), UI.Base);
            DrawToolbar();
            if (!montage)
            {
                var center = new Rect(0, position.height * .5f - 10, position.width, 24);
                GUI.Label(center, "Choose a montage above or double-click one in the Project window.", UI.Middle);
                return;
            }

            if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Space
                && !EditorGUIUtility.editingTextField)
            {
                TogglePlayback();
                Event.current.Use();
            }

            time = Mathf.Clamp(time, 0f, montage.Duration);
            float split = Mathf.Round(position.width - Mathf.Clamp(position.width * .31f, 306f, 398f));
            float top = position.height - TimelineHeight;
            var viewport = new Rect(0, ToolbarHeight, split, top - ToolbarHeight);
            EditorGUI.BeginChangeCheck();
            preview.Draw(viewport, montage, time);
            if (EditorGUI.EndChangeCheck())
                Repaint();

            if (montage.PreviewPrefab && montage.ValidationError == null)
                DrawViewportInfo(viewport);

            UI.Fill(new Rect(split, ToolbarHeight, 1, top - ToolbarHeight), UI.Line);
            DrawProperties(new Rect(split + 1, ToolbarHeight, position.width - split - 1, top - ToolbarHeight));
            DrawTimeline(new Rect(0, top, position.width, TimelineHeight), scrubId);
            if (data.ApplyModifiedProperties())
            {
                cursor = null;
                dirtyCount = EditorUtility.GetDirtyCount(montage);
                if (!draggingMarker)
                    preview.Dispose();
                Repaint();
            }
        }

        private void DrawToolbar()
        {
            float width = position.width;
            UI.Fill(new Rect(0, 0, width, ToolbarHeight), UI.Bar);
            UI.Fill(new Rect(0, ToolbarHeight - 1, width, 1), UI.Line);
            UI.Fill(new Rect(14, 10, 24, 24), UI.Accent, 5);
            UI.Triangle(26, 22, 5, Color.white);
            for (int i = 0; i < 3; i++)
            {
                UI.Fill(new Rect(18 + 6 * i, 13, 4, 2), Color.white);
                UI.Fill(new Rect(18 + 6 * i, 29, 4, 2), Color.white);
            }
            GUI.Label(new Rect(47, 0, 82, ToolbarHeight), "Montage", UI.Title);
            float divider = Mathf.Round(width * .53f);
            var field = new Rect(123, 12, divider - 140, 20);
            var asset = (AnimationMontage)EditorGUI.ObjectField(field, montage, typeof(AnimationMontage), false);
            if (asset != montage)
                Edit(asset);
            if (!montage)
                return;
            if (data == null)
            {
                data = new SerializedObject(montage);
                dirtyCount = EditorUtility.GetDirtyCount(montage);
            }
            data.Update();

            UI.Fill(new Rect(divider, 10, 1, 24), UI.Edge);
            GUI.Label(new Rect(divider + 16, 0, 60, ToolbarHeight), "Preview", UI.Strong);
            EditorGUI.PropertyField(new Rect(divider + 79, 12, width - divider - 191, 20),
                data.FindProperty("previewPrefab"), GUIContent.none);
            var save = new Rect(width - 96, 8, 82, 28);
            if (UI.Action(save, "Save montage", EditorUtility.IsDirty(montage)))
            {
                GUI.FocusControl(null);
                AssetDatabase.SaveAssetIfDirty(montage);
            }
            UI.Fill(new Rect(save.x + 12, 15, 14, 14), UI.Text, 2);
            UI.Fill(new Rect(save.x + 15, 15, 7, 5), UI.Bar);
            UI.Fill(new Rect(save.x + 19, 16, 2, 3), UI.Text);
            UI.Fill(new Rect(save.x + 14, 22, 10, 5), UI.Bar, 1);
            GUI.Label(new Rect(save.x + 34, save.y, 44, save.height), "Save", UI.Strong);
        }

        private void DrawViewportInfo(Rect viewport)
        {
            // The playhead can be scrubbed independently of the selection.
            MontageSection current = null;
            foreach (var section in montage.Sections)
                if (section.Time <= time && (current == null || section.Time > current.Time))
                    current = section;

            var backdrop = new Color(.06f, .08f, .11f, .78f);
            if (current != null)
            {
                float width = Mathf.Min(viewport.width * .4f, UI.Strong.CalcSize(new GUIContent(current.Name)).x + 40);
                UI.Fill(new Rect(14, viewport.y + 13, width, 24), backdrop, 4);
                UI.TrackIcon(Lane.Section, 29, viewport.y + 25);
                GUI.Label(new Rect(42, viewport.y + 13, width - 32, 24), current.Name, UI.Strong);
            }
            if (viewport.height > 250f && viewport.width > 390f)
            {
                var hint = new Rect(viewport.x + 12, viewport.yMax - 32, UI.Center.CalcSize(OrbitHint).x + 22, 22);
                UI.Fill(hint, backdrop, 4);
                GUI.Label(hint, OrbitHint, UI.Center);
            }
        }

        private void DrawProperties(Rect rect)
        {
            UI.Fill(rect, UI.Panel);
            GUILayout.BeginArea(rect);
            propertiesScroll = EditorGUILayout.BeginScrollView(propertiesScroll, false, false);
            float labelWidth = EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth = 94f;
            GUILayout.Space(10);
            var heading = EditorGUILayout.GetControlRect(false, 21);
            GUI.Label(new Rect(heading.x + 12, heading.y, 104, 21), "Playback", UI.Heading);
            var duration = new Rect(heading.xMax - 147, heading.y, 134, 21);
            GUI.Label(duration, $"{Mathf.RoundToInt(montage.Duration * Fps)} frames   /   {Fps:0.##} fps",
                EditorGUIUtility.isProSkin ? UI.End : EditorStyles.miniLabel);
            GUILayout.Space(5);
            var parameters = EditorGUILayout.GetControlRect(false, 42);
            float cell = Mathf.Floor((parameters.width - 24f) / 3);
            PlaybackField(parameters.x + 12, parameters.y, cell, "Play rate", "playRate");
            PlaybackField(parameters.x + 12 + cell, parameters.y, cell, "Blend in (s)", "blendIn");
            PlaybackField(parameters.x + 12 + cell * 2, parameters.y, cell, "Blend out (s)", "blendOut");
            GUILayout.Space(11);
            DrawTabs(EditorGUILayout.GetControlRect(false, 35));
            GUILayout.Space(10);

            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Space(12);
                using (new EditorGUILayout.VerticalScope())
                {
                    DrawSelection();
                    if (montage.ValidationError is string error)
                        EditorGUILayout.HelpBox(error, MessageType.Warning);
                    GUILayout.Space(3);
                }
                GUILayout.Space(12);
            }
            EditorGUIUtility.labelWidth = labelWidth;
            EditorGUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void PlaybackField(float x, float y, float width, string label, string property)
        {
            GUI.Label(new Rect(x, y, width, 17), label, UI.FieldLabel);
            EditorGUI.PropertyField(new Rect(x, y + 20, width - 7, 21), data.FindProperty(property), GUIContent.none);
        }

        private void DrawTabs(Rect area)
        {
            UI.Fill(area, UI.Base);
            float width = area.width / Tabs.Length;
            for (int i = 0; i < Tabs.Length; i++)
            {
                var tab = (Lane)i;
                var rect = new Rect(area.x + i * width, area.y, width, area.height);
                bool active = tab == lane;
                Color color = UI.Tint(tab);
                if (active)
                {
                    UI.Fill(rect, Color.Lerp(UI.Base, color, .13f));
                    UI.Fill(new Rect(rect.x, rect.yMax - 2, width, 2), color);
                }
                else if (rect.Contains(Event.current.mousePosition))
                    UI.Fill(rect, UI.Button);

                UI.TrackIcon(tab, rect.center.x - 31, rect.center.y);
                GUI.Label(new Rect(rect.x + 14, rect.y, width - 10, rect.height), Tabs[i], UI.Middle);
                EditorGUIUtility.AddCursorRect(rect, MouseCursor.Link);
                if (GUI.Button(rect, GUIContent.none, GUIStyle.none) && !active)
                    Select(tab, 0);
            }
        }

        private void DrawSelection()
        {
            var list = data.FindProperty(Lists[(int)lane]);
            index = Mathf.Clamp(index, 0, Mathf.Max(0, list.arraySize - 1));
            var row = EditorGUILayout.GetControlRect(false, 26);
            var picker = new Rect(row.x, row.y + 2, row.width - 65, 22);
            if (list.arraySize > 0)
            {
                string[] names = new string[list.arraySize];
                for (int i = 0; i < list.arraySize; i++)
                    names[i] = $"{i + 1}.  {NameOf(list.GetArrayElementAtIndex(i), lane).stringValue}";
                int selected = EditorGUI.Popup(picker, index, names);
                if (selected != index)
                    Select(lane, selected);
            }
            else
                GUI.Label(picker, "No " + Tabs[(int)lane].ToLowerInvariant(), UI.Heading);

            var add = new Rect(row.xMax - 57, row.y, 26, 26);
            if (UI.Action(add, $"Add {lane.ToString().ToLowerInvariant()}"))
                AddItem(lane);
            UI.Plus(add.center.x, add.center.y, UI.Tint(lane));
            var remove = new Rect(row.xMax - 26, row.y, 26, 26);
            using (new EditorGUI.DisabledScope(list.arraySize == 0))
            {
                if (UI.Action(remove, $"Remove {lane.ToString().ToLowerInvariant()}"))
                {
                    if (lane == Lane.Section)
                        Relink(list, NameOf(list.GetArrayElementAtIndex(index), lane).stringValue, "");
                    list.DeleteArrayElementAtIndex(index);
                    index = Mathf.Max(index - 1, 0);
                }
                UI.Fill(new Rect(remove.center.x - 5, remove.center.y - 1, 10, 2), GUI.enabled ? UI.Text : UI.Edge);
            }

            GUILayout.Space(10);
            if (list.arraySize > 0)
                DrawItem(list, list.GetArrayElementAtIndex(index));
            else if (lane == Lane.Notify)
                GUILayout.Label("Move the playhead and add a notify at that time.", EditorStyles.wordWrappedMiniLabel);
            else if (lane == Lane.Section)
                GUILayout.Label("Add a section at the playhead to define a new transition.", EditorStyles.wordWrappedMiniLabel);
        }

        private void DrawItem(SerializedProperty list, SerializedProperty item)
        {
            var name = NameOf(item, lane);
            if (lane == Lane.Slot)
            {
                EditorGUILayout.PropertyField(name);
                GUILayout.Space(6);
                EditorGUILayout.PropertyField(item.FindPropertyRelative("clip"));
                GUILayout.Space(6);
                DrawMask(item.FindPropertyRelative("mask"));
                if (list.arraySize > 1)
                {
                    using var row = new EditorGUILayout.HorizontalScope();
                    MoveSlot(list, -1, "Move up");
                    MoveSlot(list, 1, "Move down");
                }
                return;
            }

            string value = EditorGUILayout.DelayedTextField("Name", name.stringValue).Trim();
            if (value != name.stringValue)
            {
                if (lane == Lane.Section)
                    Relink(list, name.stringValue, value);
                name.stringValue = value;
            }
            GUILayout.Space(6);
            var start = item.FindPropertyRelative("time");
            float seconds = EditorGUILayout.DelayedFloatField("Time (s)", start.floatValue);
            if (seconds != start.floatValue)
                SetTime(start, seconds);
            if (lane == Lane.Section)
            {
                GUILayout.Space(6);
                var next = item.FindPropertyRelative("next");
                string[] choices = new string[list.arraySize + 2];
                choices[0] = "Sequential";
                choices[1] = "End montage";
                int choice = next.stringValue switch { "" => 0, "$end" => 1, _ => -1 };
                for (int i = 0; i < list.arraySize; i++)
                {
                    string target = NameOf(list.GetArrayElementAtIndex(i), lane).stringValue;
                    choices[i + 2] = i == index ? $"Loop ({target})" : target;
                    if (next.stringValue == target)
                        choice = i + 2;
                }
                int result = EditorGUILayout.Popup("Next", choice, choices);
                if (result != choice)
                    next.stringValue = result switch
                    {
                        0 => "",
                        1 => "$end",
                        _ => NameOf(list.GetArrayElementAtIndex(result - 2), lane).stringValue
                    };
            }
            GUILayout.Space(9);
            var actions = EditorGUILayout.GetControlRect(false, 27);
            float half = (actions.width - 6) * .5f;
            if (UI.TextButton(new Rect(actions.x, actions.y, half, actions.height), "Go to marker"))
                Seek(start.floatValue);
            if (UI.TextButton(new Rect(actions.x + half + 6, actions.y, half, actions.height), "Set to playhead"))
                SetTime(start, time);
        }

        private void MoveSlot(SerializedProperty list, int delta, string label)
        {
            int target = index + delta;
            using (new EditorGUI.DisabledScope(target < 0 || target >= list.arraySize))
            {
                if (GUILayout.Button(label))
                {
                    list.MoveArrayElement(index, target);
                    index = target;
                }
            }
        }

        private static SerializedProperty NameOf(SerializedProperty item, Lane lane) =>
            item.FindPropertyRelative(lane == Lane.Slot ? "slot" : "name");

        private static void Relink(SerializedProperty sections, string from, string to)
        {
            if (string.IsNullOrEmpty(from) || from == "$end")
                return;
            for (int i = 0; i < sections.arraySize; i++)
            {
                var link = sections.GetArrayElementAtIndex(i).FindPropertyRelative("next");
                if (link.stringValue == from)
                    link.stringValue = to;
            }
        }

        private void SetTime(SerializedProperty marker, float seconds)
        {
            float end = lane == Lane.Section ? Mathf.Max(0, montage.Duration - .0001f) : montage.Duration;
            Seek(Mathf.Clamp(seconds, 0, end));
            marker.floatValue = time;
        }

        private void Select(Lane target, int selected)
        {
            lane = target;
            index = selected;
            GUI.FocusControl(null);
            if (lane == Lane.Section && index < montage.Sections.Count)
                Seek(montage.Sections[index].Time);
            if (lane == Lane.Notify && index < montage.Notifies.Count)
                Seek(montage.Notifies[index].Time);
            Repaint();
        }

        private void AddItem(Lane target)
        {
            var list = data.FindProperty(Lists[(int)target]);
            Select(target, list.arraySize);
            string[] taken = new string[list.arraySize];
            for (int i = 0; i < taken.Length; i++)
                taken[i] = NameOf(list.GetArrayElementAtIndex(i), lane).stringValue;
            int suffix = taken.Length + 1;
            while (taken.Contains($"{lane}{suffix}"))
                suffix++;
            list.arraySize++;
            var item = list.GetArrayElementAtIndex(index);
            NameOf(item, lane).stringValue = $"{lane}{suffix}";
            if (lane == Lane.Slot)
            {
                item.FindPropertyRelative("clip").objectReferenceValue = null;
                item.FindPropertyRelative("mask").objectReferenceValue = null;
                return;
            }
            if (lane == Lane.Section)
            {
                item.FindPropertyRelative("next").stringValue = "";
                if (time >= montage.Duration)
                    time = Mathf.Max(0, montage.Duration - 1f / Fps);
                for (int i = 0; i < montage.Sections.Count && montage.Sections.Any(s => s.Time == time); i++)
                    time = time + 1f / Fps < montage.Duration ? time + 1f / Fps : 0;
            }
            SetTime(item.FindPropertyRelative("time"), time);
        }
    }
}
