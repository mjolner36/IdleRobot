using System;
using System.Collections.Generic;
using System.Linq;
using GameplayAbilitySystem.Abilities;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEditor.SceneManagement;
using UnityEngine;
using Tab = GameplayAbilitySystem.Editor.GameplayInspectorTable.Tab;

namespace GameplayAbilitySystem.Editor
{
    public sealed class GameplayAttributesWindow : EditorWindow
    {
        [SerializeField] private GameObject observed;
        [SerializeField] private bool locked;
        [SerializeField] private bool assignedOnly;
        [SerializeField] private bool directOnly;
        [SerializeField] private Tab tab;

        private static readonly GUIContent[] Tabs =
        {
            new("Attributes", "Current attribute values"),
            new("Effects", "Active Gameplay Effects"),
            new("Owned Tags", "Owned Gameplay Tags, including parents"),
            new("Abilities", "Granted Gameplay Abilities")
        };

        private readonly GameplayInspectorTable table = new();
        private readonly string[] searches = new string[Tabs.Length];
        private readonly Vector2[] scrolls = new Vector2[Tabs.Length];

        private bool showObjects;
        private bool objectsDirty;
        private string objectSearch = "";
        private SearchField objectFilter;
        private SearchField tableFilter;
        private Vector2 objectScroll;
        private readonly List<(GameObject Object, string Path)> objects = new();

        private AbilitySystemComponent owner;
        private string message;
        private GUIStyle number;
        private GUIStyle heading;
        private GUIStyle activeState;

        [MenuItem("Tools/Gameplay Attributes")]
        private static void Open() => GetWindow<GameplayAttributesWindow>("Gameplay Attributes");

        [MenuItem("CONTEXT/AbilitySystemComponent/Show Gameplay Attributes")]
        private static void OpenForComponent(MenuCommand command)
        {
            var window = GetWindow<GameplayAttributesWindow>("Gameplay Attributes");
            window.Observe(((AbilitySystemComponent)command.context).gameObject);
        }

        private void OnEnable()
        {
            minSize = new Vector2(335, 200);
            objectFilter = new SearchField();
            tableFilter = new SearchField();
            objectsDirty = true;
            OnSelectionChange();
        }

        private void OnSelectionChange()
        {
            if ((!locked || observed == null) && IsSceneObject(Selection.activeGameObject))
                Observe(Selection.activeGameObject);
        }

        private void OnHierarchyChange()
        {
            objectsDirty = true;
            Repaint();
        }

        private void OnInspectorUpdate()
        {
            if (observed != null && !showObjects)
                Repaint();
        }

        private static bool IsSceneObject(GameObject obj) =>
            obj != null && obj.scene.IsValid() && obj.scene.isLoaded && !EditorSceneManager.IsPreviewSceneObject(obj);

        private void Observe(GameObject obj)
        {
            showObjects = false;
            observed = obj;
            if (observed == null)
                locked = false;
            Array.Clear(scrolls, 0, scrolls.Length);
            Repaint();
        }

        private static string ObjectPath(GameObject obj)
        {
            string path = obj.name;
            for (var parent = obj.transform.parent; parent != null; parent = parent.parent)
                path = parent.name + "  ›  " + path;
            return obj.scene.name + "  ›  " + path;
        }

        // Discover both directly attached components and providers with a separate owner.
        private void RefreshObjects()
        {
            objectsDirty = false;
            objects.Clear();
            var candidates = FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include)
                .Where(component => component is AbilitySystemComponent or IAbilitySystemInterface)
                .Select(component => component.gameObject).Where(IsSceneObject).Distinct().GroupBy(ObjectPath).OrderBy(group => group.Key, StringComparer.OrdinalIgnoreCase);

            foreach (var group in candidates)
            {
                int index = 0;
                foreach (var obj in group)
                {
                    string label = group.Key;
                    if (group.Count() > 1)
                        label += $"  ({++index})";
                    if (!obj.activeInHierarchy)
                        label += "  [inactive]";
                    objects.Add((obj, label));
                }
            }
        }

        private void DrawObjects()
        {
            if (objects.Count == 0)
            {
                EditorGUILayout.HelpBox("No ability systems found. Open a scene with an AbilitySystemComponent " +
                    "or enter Play Mode to see spawned objects.", MessageType.Info);
                return;
            }

            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                objectSearch = objectFilter.OnToolbarGUI(objectSearch);
                GUILayout.Label($"Total {objects.Count}", EditorStyles.miniLabel, GUILayout.ExpandWidth(false));
            }

            using var view = new EditorGUILayout.ScrollViewScope(objectScroll);
            objectScroll = view.scrollPosition;
            int visible = 0;
            foreach (var (obj, path) in objects)
            {
                if (obj == null || path.IndexOf(objectSearch, StringComparison.OrdinalIgnoreCase) < 0)
                    continue;

                var rect = RowRect(visible++);
                if (obj == observed || rect.Contains(Event.current.mousePosition))
                    EditorGUI.DrawRect(rect, new Color(0.2f, 0.5f, 0.85f, obj == observed ? 0.35f : 0.15f));
                rect.xMin += 6;
                var label = new GUIContent(path, EditorGUIUtility.IconContent("GameObject Icon").image, path);
                if (GUI.Button(rect, label, EditorStyles.label))
                {
                    GUI.FocusControl(null);
                    Observe(obj);
                }
            }
            if (visible == 0)
                EditorGUILayout.HelpBox("No matching objects.", MessageType.Info);
        }

        private AbilitySystemComponent ResolveOwner()
        {
            if (!IsSceneObject(observed))
                return null;

            for (var current = observed.transform; current != null; current = current.parent)
            {
                if (current.TryGetComponent(out AbilitySystemComponent component))
                    return component;
                if (current.TryGetComponent(out IAbilitySystemInterface provider))
                    return provider.GetAbilitySystemComponent();
            }
            return null;
        }

        private void ReadValues()
        {
            message = null;
            owner = null;
            try
            {
                owner = ResolveOwner();
            }
            catch (UnassignedReferenceException exception)
            {
                message = exception.Message;
                return;
            }

            if (owner == null)
            {
                message = observed == null
                    ? "Select an object in the Scene or Hierarchy, or choose one from Scene Objects."
                    : "No ability system found on this object or its parents. Choose an owner from Scene Objects.";
                return;
            }
            if (!EditorApplication.isPlaying)
            {
                message = "Enter Play Mode to inspect this object's ability system.";
                return;
            }

            table.Read(owner, tab);
        }

        private void OnGUI()
        {
            if (Event.current.type == EventType.Layout)
            {
                if (observed == null)
                {
                    // Drop Unity's serialized "Missing" reference after a runtime object despawns.
                    observed = null;
                    locked = false;
                }
                if (!showObjects)
                    ReadValues();
                else if (objectsDirty)
                    RefreshObjects();
            }

            DrawToolbar();
            if (showObjects)
                DrawObjects();
            else
                DrawInspector();
        }

        private void DrawToolbar()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                bool open = GUILayout.Toggle(showObjects, "Scene Objects", EditorStyles.toolbarDropDown, GUILayout.Width(112));
                if (open != showObjects)
                {
                    showObjects = open;
                    objectsDirty = true;
                    objectSearch = "";
                    objectScroll = Vector2.zero;
                    GUI.FocusControl(null);
                    GUIUtility.ExitGUI();
                }

                EditorGUI.BeginChangeCheck();
                var next = (GameObject)EditorGUILayout.ObjectField(observed, typeof(GameObject), true);
                if (EditorGUI.EndChangeCheck() && (next == null || IsSceneObject(next)))
                    Observe(next);

                using var disabled = new EditorGUI.DisabledScope(observed == null);
                bool pin = GUILayout.Toggle(locked, new GUIContent("Lock", "Keep this object when the scene selection changes."),
                    EditorStyles.toolbarButton, GUILayout.Width(44));
                if (pin != locked)
                {
                    locked = pin;
                    if (!locked)
                        OnSelectionChange();
                }
            }
        }

        private void DrawInspector()
        {
            if (owner != null)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Space(6);
                    GUILayout.Label(new GUIContent("ASC  ·  " + owner.name, ObjectPath(owner.gameObject)), EditorStyles.boldLabel);
                    if (GUILayout.Button("Ping ASC", EditorStyles.miniButton, GUILayout.Width(74)))
                        EditorGUIUtility.PingObject(owner.gameObject);
                    GUILayout.Space(4);
                }
            }

            var nextTab = (Tab)GUILayout.Toolbar((int)tab, Tabs, EditorStyles.toolbarButton);
            if (nextTab != tab)
            {
                tab = nextTab;
                GUI.FocusControl(null);
                Repaint();
                GUIUtility.ExitGUI();
            }

            if (message != null)
            {
                EditorGUILayout.HelpBox(message, MessageType.Info);
                return;
            }

            DrawTable((int)tab);
            DrawStatus();
        }

        private void DrawTable(int index)
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                EditorGUI.BeginChangeCheck();
                searches[index] = tableFilter.OnToolbarGUI(searches[index] ?? "");
                if (tab == Tab.Attributes)
                    assignedOnly = GUILayout.Toggle(assignedOnly, "Assigned only", EditorStyles.toolbarButton, GUILayout.Width(100));
                if (tab == Tab.OwnedTags)
                    directOnly = GUILayout.Toggle(directOnly, "Direct only", EditorStyles.toolbarButton, GUILayout.Width(90));
                if (EditorGUI.EndChangeCheck())
                    scrolls[index] = Vector2.zero;
            }

            heading ??= new GUIStyle(EditorStyles.miniBoldLabel) { alignment = TextAnchor.MiddleRight };
            number ??= new GUIStyle(EditorStyles.boldLabel) { alignment = TextAnchor.MiddleRight };
            activeState ??= new GUIStyle(number)
            {
                normal = { textColor = EditorGUIUtility.isProSkin ? new Color(0.4f, 0.86f, 0.62f) : new Color(0, 0.4f, 0.2f) }
            };
            DrawHeader();

            using (var view = new EditorGUILayout.ScrollViewScope(scrolls[index]))
            {
                scrolls[index] = view.scrollPosition;
                int visible = 0;
                string search = searches[index];
                bool hideMuted = (tab == Tab.Attributes && assignedOnly) || (tab == Tab.OwnedTags && directOnly);
                foreach (var row in table.Rows)
                {
                    if (hideMuted && row.Muted)
                        continue;
                    if (!string.IsNullOrEmpty(search) && row.Name.IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0
                        && (row.Detail == null || row.Detail.IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0))
                        continue;

                    DrawRow(row, visible++);
                }
                if (visible == 0)
                {
                    bool empty = table.Rows.Count == 0 || (hideMuted && table.Rows.All(row => row.Muted));
                    EditorGUILayout.HelpBox(empty ? table.EmptyMessage : "No matching entries.", MessageType.Info);
                }
            }
        }

        private void DrawStatus()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                GUILayout.Space(8);
                bool paused = EditorApplication.isPaused;
                var marker = GUILayoutUtility.GetRect(7, 7, GUILayout.Width(7));
                marker.y += 3;
                EditorGUI.DrawRect(marker, paused ? new Color(1f, 0.7f, 0.25f) : new Color(0.3f, 0.8f, 0.55f));
                GUILayout.Space(4);
                GUILayout.Label(paused ? "Paused" : "Live", EditorStyles.miniLabel);
                GUILayout.FlexibleSpace();
                GUILayout.Label(table.Summary, EditorStyles.miniLabel);
                GUILayout.Space(6);
            }
        }

        private static Rect RowRect(int index, float height = 22)
        {
            var rect = EditorGUILayout.GetControlRect(false, height);
            if (index % 2 == 0)
                EditorGUI.DrawRect(rect, new Color(0, 0, 0, 0.07f));
            return rect;
        }

        private float ValueWidth => tab == Tab.Attributes ? 104 : 64;
        private const float MiddleWidth = 56;

        private void DrawHeader()
        {
            var columns = table.Columns;
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                GUILayout.Space(8);
                GUILayout.Label(columns.Name, EditorStyles.miniBoldLabel);
                GUILayout.FlexibleSpace();
                if (columns.Middle != null)
                    GUILayout.Label(columns.Middle, heading, GUILayout.Width(MiddleWidth));
                GUILayout.Label(columns.Value, heading, GUILayout.Width(ValueWidth));
                GUILayout.Space(8);
            }
        }

        private void DrawRow(GameplayInspectorTable.Row row, int index)
        {
            bool details = !string.IsNullOrEmpty(row.Detail);
            var rect = RowRect(index, details ? 38 : 22);
            var valueRect = new Rect(rect.xMax - ValueWidth - 10, rect.y, ValueWidth, rect.height);
            var middleRect = new Rect(valueRect.x - MiddleWidth, rect.y, MiddleWidth, rect.height);
            float end = row.Middle != null ? middleRect.x : valueRect.x;
            var nameRect = new Rect(rect.x + 8, rect.y, end - rect.x - 12, details ? 20 : rect.height);
            string tooltip = row.Name;
            if (details)
                tooltip += "\n" + row.Detail;
            if (!string.IsNullOrEmpty(row.Tooltip))
                tooltip += "\n" + row.Tooltip;

            using (new EditorGUI.DisabledScope(row.Muted))
            {
                var label = new GUIContent(row.Name, tooltip);
                var style = EditorStyles.label.CalcSize(label).x <= nameRect.width ? EditorStyles.label : EditorStyles.miniLabel;
                GUI.Label(nameRect, label, style);
                if (details)
                {
                    nameRect.y += 18;
                    GUI.Label(nameRect, new GUIContent(row.Detail, tooltip), EditorStyles.miniLabel);
                }
                if (row.Middle != null)
                    GUI.Label(middleRect, new GUIContent(row.Middle, tooltip), row.Active ? activeState : number);
                GUI.Label(valueRect, new GUIContent(row.Value, tooltip), number);
            }

            if (row.TimeFraction > 0)
            {
                var bar = new Rect(valueRect.x + 16, rect.yMax - 3, valueRect.width - 16, 2);
                EditorGUI.DrawRect(bar, new Color(0, 0, 0, 0.2f));
                bar.width *= Mathf.Clamp01(row.TimeFraction);
                EditorGUI.DrawRect(bar, new Color(0.32f, 0.64f, 0.92f));
            }
        }
    }
}
