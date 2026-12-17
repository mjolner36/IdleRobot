using System;
using UnityEditor;
using UnityEngine;

namespace AnimationMontages.Editor
{
    public sealed partial class MontageEditorWindow
    {
        private const int Gutter = 138;
        private const int Row = 34;
        private const int Transport = 42;
        private const int Header = Transport + 28;
        private Vector2 tracksScroll;
        private bool draggingMarker;
        private float grabOffset;
        private float TimelineHeight => Header + (2 + Mathf.Clamp(montage.Tracks.Count, 1, 4)) * Row + 5;

        private void DrawTimeline(Rect rect, int scrubId)
        {
            GUI.BeginGroup(rect);
            UI.Fill(new Rect(Vector2.zero, rect.size), UI.Base);
            DrawTransport(rect.width);
            float width = Mathf.Max(1, rect.width - Gutter - 26);
            float bottom = rect.height - 5;
            UI.Fill(new Rect(0, Transport, Gutter - 1, bottom - Transport), UI.Bar);
            UI.Fill(new Rect(0, Transport, rect.width, 1), UI.Line);
            DrawRuler(width, bottom);
            DrawMarkers(Lane.Section, Header, width);
            DrawMarkers(Lane.Notify, Header + Row, width);

            int slotsTop = Header + 2 * Row;
            var area = new Rect(0, slotsTop, rect.width, bottom - slotsTop);
            int count = montage.Tracks.Count;
            var content = new Rect(0, 0, rect.width - 18, count * Row);
            tracksScroll = GUI.BeginScrollView(area, tracksScroll, content);
            for (int i = 0; i < count; i++)
                DrawSlot(i, width);
            GUI.EndScrollView();
            if (count == 0)
            {
                LaneLabel(Lane.Slot, slotsTop, "Slots", false);
                GUI.Label(new Rect(Gutter + 10, slotsTop, width, Row), "Add a slot to begin", UI.Caption);
            }

            float x = Mathf.Round(X(time, width));
            UI.Fill(new Rect(x - 1, Transport + 1, 2, bottom - Transport - 1), UI.Coral);
            UI.Fill(new Rect(x - 6, Transport + 1, 12, 7), UI.Coral);
            UI.Polygon(UI.Coral, new Vector2(x - 6, Transport + 8), new Vector2(x + 6, Transport + 8),
                new Vector2(x, Transport + 14));
            HandleScrub(new Rect(Gutter, Transport, width, bottom - Transport), slotsTop, scrubId);
            GUI.EndGroup();
        }

        private void DrawTransport(float width)
        {
            UI.Fill(new Rect(0, 0, width, Transport), UI.Bar);
            UI.Fill(new Rect(0, 0, width, 1), UI.Line);
            using (new EditorGUI.DisabledScope(montage.ValidationError != null))
            {
                if (StepButton(12, -1, true, "Start"))
                    Seek(0);
                if (StepButton(46, -1, false, "Previous frame"))
                    Seek((Mathf.Ceil(time * Fps - .0001f) - 1) / Fps);
                if (UI.Action(new Rect(80, 7, 42, 28), cursor == null ? "Play (Space)" : "Pause (Space)", true))
                    TogglePlayback();
                if (cursor == null)
                    UI.Triangle(100, 21, 7, Color.white);
                else
                {
                    UI.Fill(new Rect(95, 15, 4, 12), UI.Text);
                    UI.Fill(new Rect(103, 15, 4, 12), UI.Text);
                }
                if (StepButton(126, 1, false, "Next frame"))
                    Seek((Mathf.Floor(time * Fps + .0001f) + 1) / Fps);
                if (StepButton(160, 1, true, "End"))
                    Seek(montage.Duration);
            }

            UI.Fill(new Rect(204, 10, 1, 22), UI.Edge);
            GUI.Label(new Rect(219, 0, 48, Transport), "Frame", UI.Caption);
            int frame = Mathf.RoundToInt(time * Fps);
            int value = EditorGUI.DelayedIntField(new Rect(260, 11, 51, 20), frame);
            if (value != frame)
                Seek(value / Fps);

            string clock = FormattableString.Invariant($"{time:0.000}  /  {montage.Duration:0.000} s");
            GUI.Label(new Rect(327, 0, width - 615, Transport), clock, UI.Strong);
            AddButton(width - 274, 76, Lane.Slot);
            AddButton(width - 192, 92, Lane.Section);
            AddButton(width - 94, 82, Lane.Notify);
        }

        private static bool StepButton(float x, int direction, bool jump, string hint)
        {
            bool clicked = UI.Action(new Rect(x, 7, 30, 28), hint);
            Color color = GUI.enabled ? UI.Text : UI.Muted;
            UI.Triangle(x + 15, 21, direction * 5, color);
            UI.Fill(new Rect(x + 14 + (jump ? 6 : -6) * direction, 16, 2, 10), color);
            return clicked;
        }

        private void AddButton(float x, float width, Lane target)
        {
            string label = target.ToString();
            if (UI.Action(new Rect(x, 7, width, 28), "Add " + label.ToLowerInvariant()))
                AddItem(target);
            UI.Plus(x + 16, 21, UI.Tint(target));
            GUI.Label(new Rect(x + 29, 0, width - 29, Transport), label, UI.Strong);
        }

        private float X(float value, float width) => Gutter + width * Mathf.Clamp01(value / Mathf.Max(montage.Duration, .0001f));

        private void DrawRuler(float width, float bottom)
        {
            GUI.Label(new Rect(15, Transport, Gutter - 21, Header - Transport), "Time  (s)", UI.Caption);
            if (montage.Duration <= 0)
                return;
            float unit = montage.Duration * 63 / width;
            float decade = Mathf.Pow(10, Mathf.Floor(Mathf.Log10(unit)));
            float step = decade * (unit <= decade * 2 ? 2 : unit <= decade * 5 ? 5 : 10);
            for (int i = 0; i * step / 5 <= montage.Duration; i++)
            {
                float seconds = i * step / 5;
                float x = Mathf.Round(X(seconds, width));
                bool major = i % 5 == 0;
                UI.Fill(new Rect(x, Header - (major ? 8 : 4), 1, major ? 8 : 4), major ? UI.Muted : UI.Edge);
                if (!major)
                    continue;
                UI.Fill(new Rect(x, Header, 1, bottom - Header), UI.Button);
                GUI.Label(new Rect(x - 24, Transport + 1, 48, 18),
                    seconds.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture), UI.Center);
            }
        }

        private static void LaneLabel(Lane target, float y, string text, bool selected)
        {
            if (selected)
            {
                UI.Fill(new Rect(0, y, Gutter - 1, Row), UI.Button);
                UI.Fill(new Rect(0, y, 3, Row), UI.Tint(target));
            }
            UI.TrackIcon(target, 21, y + Row / 2);
            GUI.Label(new Rect(38, y, Gutter - 44, Row), text, UI.Strong);
            UI.Fill(new Rect(0, y, Gutter - 1, 1), UI.Line);
        }

        private void DrawSlot(int i, float width)
        {
            var track = montage.Tracks[i];
            bool selected = lane == Lane.Slot && index == i;
            float y = i * Row;
            LaneLabel(Lane.Slot, y, track.Slot, selected);
            if (GUI.Button(new Rect(0, y, Gutter - 1, Row), GUIContent.none, GUIStyle.none))
                Select(Lane.Slot, i);
            float length = track.Clip ? X(track.Clip.length, width) - Gutter : width;
            var bar = new Rect(Gutter, y + 3, length, Row - 6);
            UI.Fill(bar, selected ? UI.Blue : new Color32(72, 109, 156, 255), 4);
            UI.Fill(new Rect(bar.x + 1, bar.y + 1, length - 2, bar.height - 2),
                selected ? new Color32(43, 82, 132, 255) : new Color32(40, 63, 93, 255), 3);
            if (length < 42)
                return;
            UI.Triangle(Gutter + 14, y + Row / 2, 5, UI.Blue);
            string name = track.Clip ? track.Clip.name : "Assign an animation clip";
            if (track.Mask)
                name += "    /    " + track.Mask.name;
            bool showTime = track.Clip && length > 205;
            GUI.Label(new Rect(Gutter + 28, y, length - (showTime ? 112 : 32), Row), name, UI.Strong);
            if (showTime)
                GUI.Label(new Rect(bar.xMax - 83, y, 71, Row), FormattableString.Invariant($"{track.Clip.length:0.###} s"), UI.End);
        }

        private void DrawMarkers(Lane target, int y, float width)
        {
            bool section = target == Lane.Section;
            LaneLabel(target, y, Tabs[(int)target], lane == target);
            UI.Fill(new Rect(Gutter, y, width, 1), UI.Line);
            int count = section ? montage.Sections.Count : montage.Notifies.Count;
            if (count == 0)
                GUI.Label(new Rect(Gutter + 12, y, width - 20, Row), section ? "No sections" : "No notifies", UI.Caption);
            for (int i = 0; i < count; i++)
            {
                float x = Mathf.Round(X(MarkerTime(target, i), width));
                float right = Gutter + width;
                for (int j = 0; j < count; j++)
                {
                    float other = Mathf.Round(X(MarkerTime(target, j), width));
                    if (other > x)
                        right = Mathf.Min(right, other);
                }
                bool selected = target == lane && index == i;
                float span = right - x;
                if (section)
                {
                    UI.Fill(new Rect(x, y + 3, span - 2, Row - 6),
                        selected ? new Color32(36, 98, 91, 255) : new Color32(33, 65, 66, 255), 3);
                    UI.Fill(new Rect(x, y + 3, span - 2, 2), selected ? UI.Green : new Color32(55, 135, 120, 255));
                    UI.Fill(new Rect(x, y + 3, 2, Row - 6), UI.Green);
                    if (span > 16)
                        GUI.Label(new Rect(x + 12, y + 1, span - 16, Row), montage.Sections[i].Name, UI.Section);
                }
                else
                {
                    UI.Diamond(x, y + Row / 2, selected ? 8 : 6, UI.Amber);
                    if (selected)
                        UI.Diamond(x, y + Row / 2, 3, UI.Base);
                    if (span > 16)
                        GUI.Label(new Rect(x + 12, y, span - 16, Row), montage.Notifies[i].Name, UI.Notify);
                }
                EditorGUIUtility.AddCursorRect(new Rect(x - 6, y, 12, Row), MouseCursor.SlideArrow);
            }
        }

        private float MarkerTime(Lane target, int i) =>
            target == Lane.Section ? montage.Sections[i].Time : montage.Notifies[i].Time;

        private void HandleScrub(Rect body, int slotsTop, int id)
        {
            var e = Event.current;
            var mouse = e.mousePosition;
            float value = (mouse.x - Gutter) / body.width * montage.Duration;
            switch (e.GetTypeForControl(id))
            {
                case EventType.MouseDown when e.button == 0 && body.Contains(mouse):
                    GUIUtility.hotControl = id;
                    GUI.FocusControl(null);
                    draggingMarker = false;
                    if (mouse.y >= Header && mouse.y < slotsTop)
                    {
                        var target = mouse.y < Header + Row ? Lane.Section : Lane.Notify;
                        int count = target == Lane.Section ? montage.Sections.Count : montage.Notifies.Count;
                        for (int i = 0; i < count; i++)
                        {
                            float marker = MarkerTime(target, i);
                            if (Mathf.Abs(X(marker, body.width) - mouse.x) > 6)
                                continue;
                            Select(target, i);
                            draggingMarker = true;
                            grabOffset = marker - value;
                            break;
                        }
                    }
                    else if (mouse.y >= slotsTop)
                    {
                        int track = Mathf.FloorToInt((mouse.y - slotsTop + tracksScroll.y) / Row);
                        if (track < montage.Tracks.Count)
                            Select(Lane.Slot, track);
                    }
                    if (!draggingMarker)
                        Seek(value);
                    break;
                case EventType.MouseDrag when GUIUtility.hotControl == id:
                    if (draggingMarker)
                    {
                        var item = data.FindProperty(Lists[(int)lane]).GetArrayElementAtIndex(index);
                        value += grabOffset;
                        SetTime(item.FindPropertyRelative("time"), e.shift ? Mathf.Round(value * Fps) / Fps : value);
                    }
                    else
                        Seek(value);
                    break;
                case EventType.MouseUp when GUIUtility.hotControl == id:
                    GUIUtility.hotControl = 0;
                    draggingMarker = false;
                    break;
                default:
                    return;
            }
            e.Use();
        }
    }
}
