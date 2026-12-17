using Idle.Gameplay.Robots;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

namespace Klepa.Modular
{
    // Isolated demonstration. The character prefab itself contains no demo UI, camera or lights.
    public sealed class KlepaDemo : MonoBehaviour
    {
        public KlepaLoadout robot;
        public Animator animator;
        public Transform[] shadows;
        readonly Transform[] boots = new Transform[2];
        static readonly string[] Labels =
            { "Head", "Body", "Right Arm", "Left Arm", "Right Leg", "Left Leg" };
        static readonly string[] Motions = { "Walk_InPlace", "Run_InPlace", "Claws", "Idle" };
        static readonly string[] MotionNames = { "Walk", "Run", "Claws", "Idle" };
        static readonly Color panel = new Color32(22,31,38,249);
        static readonly Color control = new Color32(45,60,70,255);
        static readonly Color active = new Color32(252,182,99,255);
        static readonly Color bright = new Color32(234,238,240,255);
        static readonly Color dim = new Color32(160,183,196,255);
        static readonly Color ink = new Color32(40,30,22,255);
        GUIStyle small,buttonStyle,title;
        int motion;
        bool rotating;
        float PanelScale => Mathf.Max(.25f, Mathf.Min(Screen.width/1080f, Screen.height/636f));
        Vector2 PointerInPanel(Vector2 p)
        {
            float scale = PanelScale;
            return new Vector2(p.x / scale - 20, (Screen.height * .5f - p.y) / scale + 295);
        }

#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        // The new input backend feeds pointer events to the actual button rectangles.
        // IMGUI is only responsible for drawing on this path.
        InputAction press;
        InputAction move;
        Vector2? click;
        Vector2 previous;

        void OnEnable()
        {
            press = new InputAction("Select part", InputActionType.Button, "<Pointer>/press");
            move = new InputAction("Turn", InputActionType.PassThrough, "<Pointer>/position");
            press.performed += Press;
            press.canceled += Release;
            move.performed += Move;
            press.Enable();
            move.Enable();
        }

        void OnDisable()
        {
            press?.Dispose();
            move?.Dispose();
            rotating = false;
            click = null;
        }

        void Press(InputAction.CallbackContext context)
        {
            if (!(context.control.device is Pointer p)) return;
            previous = PointerInPanel(p.position.ReadValue());
            rotating = previous.x > 303;
            if (!rotating) click = previous;
        }

        void Release(InputAction.CallbackContext context) => rotating = false;

        void Move(InputAction.CallbackContext context)
        {
            if (!rotating || !robot) return;
            Vector2 next = PointerInPanel(context.ReadValue<Vector2>());
            robot.transform.Rotate(0, (previous.x-next.x)*.5f, 0, Space.World);
            previous = next;
        }
#endif

        void Start()
        {
            if (!robot) return;
            boots[0] = robot.Model.GetSocket("Boot.R");
            boots[1] = robot.Model.GetSocket("Boot.L");
            if (animator)
            {
                animator.Play(Motions[motion], 0, 0f);
            }
        }

        void LateUpdate()
        {
            if (!robot || shadows == null) return;
            for (int i = 0; i < 2 && i < shadows.Length; i++)
            {
                if (!boots[i] || !shadows[i]) continue;
                Vector3 foot = boots[i].TransformPoint(0,-.1496f,.038f);
                float size = 1f + Mathf.Clamp(foot.y,0,.08f)*2;
                shadows[i].position = new Vector3(foot.x,.0001f,foot.z);
                shadows[i].rotation = robot.transform.rotation;
                shadows[i].localScale = new Vector3(.435f*size,1,.498f*size);
            }
        }

        static void Paint(Rect r, Color color)
        {
            Color saved = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(r,Texture2D.whiteTexture);
            GUI.color = saved;
        }

        static void Label(Rect r,string text,GUIStyle font,Color color)
        {
            font.normal.textColor=color;
            GUI.Label(r,text,font);
        }

        bool Button(float x,float y,float width,string caption,bool chosen=false)
        {
            Rect rect = new Rect(x,y,width,30);
            Color back = chosen ? active : control;
            if (rect.Contains(Event.current.mousePosition)) back = Color.Lerp(back,Color.white,.12f);
            Paint(rect,back);
            Label(rect,caption,buttonStyle,chosen ? ink : bright);
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            return click.HasValue && rect.Contains(click.Value);
#else
            return GUI.Button(rect, GUIContent.none, GUIStyle.none);
#endif
        }

        void OnGUI()
        {
            if (!robot || !animator) return;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            if (Event.current.type != EventType.Repaint) return;
#endif
            if (small == null)
            {
                small=new GUIStyle(GUI.skin.label) { fontSize=13, alignment=TextAnchor.MiddleLeft };
                title=new GUIStyle(small) { fontSize=22, fontStyle=FontStyle.Bold };
                buttonStyle=new GUIStyle(small) { alignment=TextAnchor.MiddleCenter, fontSize=13 };
            }
            Matrix4x4 saved=GUI.matrix;
            float scale = PanelScale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale,scale,1));
            GUI.BeginGroup(new Rect(20,(Screen.height/scale-590)*.5f,298,590));
            Paint(new Rect(0,0,298,590),panel);
            Paint(new Rect(0,0,298,3),active);
            Label(new Rect(16,11,160,34),"Klepa",title,bright);
            Label(new Rect(210,15,80,28),"PARTS",small,dim);
            if (Button(18,53,84,"Classic")) robot.SetPreset(0);
            if (Button(107,53,84,"Concept")) robot.SetPreset(4);
            if (Button(196,53,84,"Ring")) robot.SetPreset(63);
            for (int i=0; i<6; i++)
            {
                var s=(BodyPartSlot)i;
                var piece=robot.Current(s);
                int y=92+i*57;
                Label(new Rect(16,y,260,20),Labels[i],small,bright);
                for (int j=0; j<2; ++j)
                {
                    var part=robot.Option(s,j==1);
                    if (part && Button(18+j*133,y+22,129,part.displayName,part==piece))
                        robot.SetVariant(s,j==1);
                }
            }
            Label(new Rect(16,444,260,21),"MOTION",small,dim);
            for (int i=0; i<4; i++)
            {
                if (!Button(18+(i%2)*133,471+35*(i/2),129,MotionNames[i],motion==i)) continue;
                animator.Play(Motions[i],0,0);
                motion=i;
            }
            if (Button(18,548,129,animator.speed==0 ? "Resume" : "Pause"))
                animator.speed=animator.speed==0?1:0;
            if (Button(151,548,129,"Rotate")) robot.transform.Rotate(0,45,0,Space.World);
            GUI.EndGroup();
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            click = null;
#else
            Event e=Event.current;
            if (e.type==EventType.MouseDown && e.button==0 && e.mousePosition.x>325) rotating=true;
            if (e.type==EventType.MouseUp) rotating=false;
            if (rotating && e.type==EventType.MouseDrag)
            {
                robot.transform.Rotate(0,-e.delta.x*.5f,0,Space.World);
                e.Use();
            }
#endif
            GUI.matrix = saved;
        }
    }
}
