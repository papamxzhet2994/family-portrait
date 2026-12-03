using UnityEngine;
using UnityEngine.InputSystem;

namespace FamilyPortrait.Childhood
{
    [DisallowMultipleComponent]
    public sealed class Stage02Hud : MonoBehaviour
    {
        [SerializeField] private Stage02Run run;
        [SerializeField] private Texture2D photograph;
        [SerializeField] private bool debugView;
        [SerializeField] private Font lettering;

        private static readonly Color Ink = new(.055f, .046f, .044f, .93f);
        private static readonly Color Paper = new(.87f, .79f, .65f);
        private static readonly Color Rust = new(.61f, .25f, .18f);
        private GUIStyle label, small, heading, button;
        private string notice, detail;
        private string debug;
        private float until, noticeDuration, nextSample;
        private float averageFrame = 1f / 60f;

        public void Announce(string title, string body, float seconds)
        {
            notice = title;
            detail = body;
            noticeDuration = seconds;
            until = Time.unscaledTime + seconds;
        }

        private void Update()
        {
            if (Keyboard.current?.f3Key.wasPressedThisFrame == true)
                debugView = !debugView;
            if (!debugView)
                return;
            averageFrame = Mathf.Lerp(averageFrame, Mathf.Max(.0001f, Time.unscaledDeltaTime), .09f);
            if (Time.unscaledTime < nextSample || run.Player == null)
                return;
            nextSample = Time.unscaledTime + .28f;
            debug = run.Player.DebugText + $"  |  {1f / averageFrame:0} FPS  |  врагов: {run.EnemyCount}";
        }

        private void OnGUI()
        {
            if (run == null || run.Health == null)
                return;
            Styles();
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            if (scale <= 0f)
                return;
            Matrix4x4 oldMatrix = GUI.matrix;
            Color oldColor = GUI.color;
            float w = Screen.width / scale, h = Screen.height / scale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            if (run.Dead || run.Paused)
            {
                Overlay(w, h);
            }
            else
            {
                Vitals();
                if (debugView)
                {
                    Fill(new Rect(30, 104, 650, 32), Ink);
                    GUI.Label(new Rect(44, 104, 626, 32), debug ?? string.Empty, small);
                }
                if (run.CanTakeItem)
                {
                    Fill(new Rect(w * .5f - 115, h - 86, 230, 34), Ink);
                    Center("[E]  ПОДНЯТЬ", new Rect(w * .5f - 110, h - 86, 220, 34), label);
                }
                if (Time.unscaledTime < until)
                    Notice(w, h);
            }
            GUI.matrix = oldMatrix;
            GUI.color = oldColor;
        }

        private void Styles()
        {
            if (label != null)
                return;
            label = new GUIStyle(GUI.skin.label)
            {
                fontSize = 17, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft
            };
            label.normal.textColor = Paper;
            if (lettering != null)
                label.font = lettering;
            small = new GUIStyle(label) { fontSize = 13, fontStyle = FontStyle.Normal };
            heading = new GUIStyle(label) { fontSize = 29 };
            button = new GUIStyle(GUI.skin.button)
            {
                font = label.font, fontSize = 17, fontStyle = FontStyle.Bold
            };
            button.normal.textColor = Paper;
        }

        private void Vitals()
        {
            Fill(new Rect(30, 27, 194, 62), Ink);
            Fill(new Rect(30, 27, 4, 62), Rust);
            GUI.Label(new Rect(45, 28, 168, 29), "ПУЛЬС  /  АДАМ", small);
            int segments = Mathf.Clamp(Mathf.CeilToInt(run.Health.Max), 1, 12);
            float width = 151f / segments;
            for (int i = 0; i < segments; ++i)
            {
                var cell = new Rect(45 + i * width, 59, width - 3, 10 + i % 2);
                Fill(cell, new Color(.29f, .22f, .19f));
                cell.width *= Mathf.Clamp01(run.Health.Current / run.Health.Max * segments - i);
                Fill(cell, Paper);
            }
        }

        private void Notice(float w, float h)
        {
            float left = until - Time.unscaledTime;
            GUI.color = new Color(1, 1, 1, Mathf.Min(Mathf.Clamp01((noticeDuration - left) * 5), Mathf.Clamp01(left * 3f)));
            Rect tape = new(w * .5f - 247, h - (run.CanTakeItem ? 180 : 133), 494, 73);
            Fill(tape, Ink);
            Fill(new Rect(tape.x, tape.y + 8, 4, 57), Rust);
            GUI.Label(new Rect(tape.x + 19, tape.y + 4, 461, 38), notice, heading);
            GUI.Label(new Rect(tape.x + 21, tape.y + 38, 457, 22), detail, small);
            GUI.color = Color.white;
        }

        private void Overlay(float w, float h)
        {
            if (run.Dead)
            {
                Fill(new Rect(0, 0, w, h), new Color(.036f, .030f, .029f, run.DeathFade * .98f));
                if (!run.ShowDeath)
                    return;
                if (photograph != null)
                {
                    Rect photo = new((w - 340) * .5f, h * .14f, 340, 204);
                    Fill(new Rect(photo.x - 8, photo.y - 8, 356, 224), new Color(.67f, .60f, .47f, .9f));
                    GUI.color = new Color(.77f, .67f, .55f, .66f);
                    GUI.DrawTexture(photo, photograph, ScaleMode.ScaleAndCrop);
                    GUI.color = Color.white;
                }
                Center("ГОЛОС СТИХ", new Rect(0, h * .49f, w, 44), heading);
                if (GUI.Button(new Rect((w - 242) * .5f, h * .59f, 242, 42), "Начать заново  [Enter]", button))
                    run.Restart();
                if (GUI.Button(new Rect((w - 242) * .5f, h * .66f, 242, 42), "В главное меню", button))
                    run.ReturnToMenu();
                return;
            }

            Fill(new Rect(0, 0, w, h), new Color(.039f, .035f, .033f, .87f));
            Center("ПАУЗА", new Rect(0, h * .30f, w, 44), heading);
            if (GUI.Button(new Rect((w - 242) * .5f, h * .40f, 242, 42), "Продолжить  [Esc]", button))
                run.SetPaused(false);
            if (GUI.Button(new Rect((w - 242) * .5f, h * .47f, 242, 42), "Начать заново", button))
                run.Restart();
            if (GUI.Button(new Rect((w - 242) * .5f, h * .54f, 242, 42), "В главное меню", button))
                run.ReturnToMenu();
        }

        private static void Fill(Rect area, Color color)
        {
            Color prior = GUI.color;
            GUI.color *= color;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = prior;
        }

        private static void Center(string caption, Rect area, GUIStyle style)
        {
            TextAnchor old = style.alignment;
            style.alignment = TextAnchor.MiddleCenter;
            GUI.Label(area, caption, style);
            style.alignment = old;
        }
    }
}
