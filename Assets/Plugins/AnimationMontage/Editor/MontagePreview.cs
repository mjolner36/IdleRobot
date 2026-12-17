using System;
using UnityEditor;
using UnityEngine;

namespace AnimationMontages.Editor
{
    internal sealed class MontagePreview : IDisposable
    {
        private PreviewRenderUtility scene;
        private MontageSampler sampler;
        private Mesh quad;
        private Material studio;
        private Bounds bounds;
        private string error;
        private GUIStyle hint;
        private float yaw = 36f;
        private float pitch = 16f;
        private float zoom = 1f;

        public void Dispose()
        {
            sampler?.Dispose();
            sampler = null;
            scene?.Cleanup();
            scene = null;
            if (studio)
                UnityEngine.Object.DestroyImmediate(studio);
            studio = null;
            error = null;
        }

        public void Draw(Rect rect, AnimationMontage montage, float time)
        {
            EditorGUI.DrawRect(rect, new Color(.12f, .15f, .19f));
            if (!montage.PreviewPrefab || montage.ValidationError != null)
            {
                hint ??= new GUIStyle(EditorStyles.whiteLabel) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
                GUI.Label(rect, montage.ValidationError ?? "Choose a preview prefab with an Animator.",
                    hint);
                return;
            }

            Orbit(rect);
            if (Event.current.type != EventType.Repaint)
                return;

            if (error == null)
            {
                try
                {
                    if (scene == null)
                        Create(montage);
                    sampler.Sample(time);
                    Render(rect);
                    return;
                }
                catch (Exception exception)
                {
                    Dispose();
                    error = exception.Message;
                }
            }

            EditorGUI.HelpBox(new Rect(rect.x + 12, rect.y + 12, rect.width - 24, 60), error, MessageType.Warning);
        }

        private void Create(AnimationMontage montage)
        {
            scene = new PreviewRenderUtility();
            var instance = scene.InstantiatePrefabInScene(montage.PreviewPrefab);
            instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            instance.SetActive(true);
            var animator = instance.GetComponentInChildren<Animator>();
            if (!animator)
                throw new InvalidOperationException("The preview prefab needs an Animator.");

            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            sampler = new MontageSampler(animator, montage);
            sampler.Sample(0f);
            bounds = default;
            foreach (var renderer in instance.GetComponentsInChildren<Renderer>())
            {
                if (!renderer.enabled || renderer is not (MeshRenderer or SkinnedMeshRenderer))
                    continue;
                if (bounds.size == Vector3.zero)
                    bounds = renderer.bounds;
                else
                    bounds.Encapsulate(renderer.bounds);
            }
            if (bounds.size == Vector3.zero)
                throw new InvalidOperationException("The preview prefab has no visible mesh.");

            var shader = Shader.Find("Hidden/AnimationMontage/Studio");
            if (shader && shader.isSupported)
            {
                quad = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
                studio = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                float size = Mathf.Max(bounds.size.y, bounds.size.x * .75f, bounds.size.z * .75f);
                studio.SetVector("_Floor", new Vector4(bounds.center.x, bounds.min.y, bounds.center.z, 1f / size));
            }

            scene.camera.clearFlags = CameraClearFlags.SolidColor;
            scene.camera.backgroundColor = new Color(.18f, .21f, .25f);
            scene.camera.fieldOfView = 24f;
            scene.ambientColor = new Color(.55f, .59f, .69f);
            scene.lights[0].transform.rotation = Quaternion.Euler(30, 205, 0);
            scene.lights[0].intensity = 1.6f;
            scene.lights[1].transform.rotation = Quaternion.Euler(36, 35, 0);
            scene.lights[1].intensity = 1.5f;
        }

        private void Render(Rect rect)
        {
            var camera = scene.camera;
            float radius = Mathf.Max(bounds.extents.y, bounds.extents.x * rect.height / rect.width);
            float distance = (1.28f * radius / Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad / 2f)
                + bounds.extents.z) * zoom;
            camera.nearClipPlane = Mathf.Max(.001f, distance * .01f);
            camera.farClipPlane = distance + 4 * bounds.size.magnitude;
            camera.transform.position = bounds.center + Quaternion.Euler(-pitch, yaw, 0) * Vector3.forward * distance;
            camera.transform.LookAt(bounds.center);
            scene.BeginPreview(rect, GUIStyle.none);
            Texture image;
            try
            {
                if (studio)
                {
                    float span = distance * Mathf.Max(1f, rect.width / rect.height);
                    var plane = Matrix4x4.TRS(bounds.center, camera.transform.rotation, Vector3.one * span);
                    scene.DrawMesh(quad, plane, studio, 0);
                }
                scene.Render(true);
            }
            finally
            {
                image = scene.EndPreview();
            }
            GUI.DrawTexture(rect, image, ScaleMode.StretchToFill, false);
        }

        private void Orbit(Rect rect)
        {
            var e = Event.current;
            int id = GUIUtility.GetControlID(FocusType.Passive);
            EditorGUIUtility.AddCursorRect(rect, MouseCursor.Orbit);
            switch (e.GetTypeForControl(id))
            {
                case EventType.ScrollWheel when rect.Contains(e.mousePosition):
                    zoom = Mathf.Clamp(zoom * Mathf.Exp(.05f * e.delta.y), .3f, 3f);
                    break;
                case EventType.MouseDown when e.button == 0 && rect.Contains(e.mousePosition):
                    GUIUtility.hotControl = id;
                    if (e.clickCount == 2)
                        (yaw, pitch, zoom) = (36f, 16f, 1f);
                    break;
                case EventType.MouseDrag when GUIUtility.hotControl == id:
                    yaw += e.delta.x * .5f;
                    pitch = Mathf.Clamp(pitch + e.delta.y * .5f, -85f, 85f);
                    break;
                case EventType.MouseUp when GUIUtility.hotControl == id:
                    GUIUtility.hotControl = 0;
                    break;
                default:
                    return;
            }
            GUI.changed = true;
            e.Use();
        }
    }
}
