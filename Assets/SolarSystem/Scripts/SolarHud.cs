using System.Collections.Generic;
using UnityEngine;

namespace SolarSystem
{
    /// <summary>Labels, body list, info panel and time controls.</summary>
    public class SolarHud : MonoBehaviour
    {
        public SolarSystemSim Sim;
        public OrbitCamera Rig;
        public bool Visible = true, ShowLabels = true;

        static readonly Color Ink = new Color(0.95f, 0.95f, 0.93f), Muted = new Color(0.70f, 0.71f, 0.74f), Accent = new Color(1f, 0.77f, 0.42f);
        const double LightMinutesPerAu = 8.316746;

        readonly List<Rect> _ui = new List<Rect>(), _uiNext = new List<Rect>();
        readonly List<Rect> _labels = new List<Rect>();
        GUIStyle _title, _date, _h2, _body, _muted, _value, _button, _buttonOn, _row, _rowOn, _label, _panel;
        Texture2D _round;
        float _scale = 1;

        /// <param name="screen">Input System position, origin bottom-left.</param>
        public bool IsOverUi(Vector2 screen)
        {
            var p = new Vector2(screen.x, Screen.height - screen.y) / _scale;
            foreach (var r in _ui) if (r.Contains(p)) return true;
            return false;
        }

        /// <summary>Moons are shown and clickable only when their planet is large enough on screen.</summary>
        public bool MoonVisible(Body moon)
        {
            float d = Vector3.Distance(Rig.transform.position, moon.Parent.Position);
            return moon.Parent.Radius / d > 0.03f;
        }

        void OnGUI()
        {
            if (_title == null) BuildStyles();
            _scale = Mathf.Max(Mathf.Min(Screen.height / 860f, Screen.width / 1280f), 0.62f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(_scale, _scale, 1));
            float w = Screen.width / _scale, h = Screen.height / _scale;

            if (Visible)
            {
                if (ShowLabels) Labels(w, h);
                Header();
                BodyList(h);
                if (Rig.Target != null) Info(Rig.Target, w);
                TimeBar(w, h);
            }
            if (Event.current.type == EventType.Repaint)
            {
                _ui.Clear(); _ui.AddRange(_uiNext); _uiNext.Clear();
            }
        }

        void Panel(Rect r)
        {
            if (Event.current.type != EventType.Repaint) return;
            _uiNext.Add(r);
            GUI.color = new Color(0.045f, 0.05f, 0.065f, 0.86f);
            _panel.Draw(r, false, false, false, false);
            GUI.color = Color.white;
        }

        void Header()
        {
            GUI.Label(new Rect(28, 20, 400, 46), "태양계", _title);
            // Shown in the viewer's own time zone.
            GUI.Label(new Rect(28, 66, 400, 28), Sim.Date.ToLocalTime().ToString("yyyy년 M월 d일  HH:mm"), _date);
        }

        void BodyList(float h)
        {
            var sel = Rig.Target;
            var open = sel?.Parent ?? sel; // planet whose moons are listed
            int rows = 1;
            foreach (var b in Sim.Bodies) if (b.Parent == null || b.Parent == open) rows++;

            const float rowH = 32;
            var r = new Rect(20, 112, 168, rows * rowH + 16);
            Panel(r);
            var row = new Rect(r.x + 8, r.y + 8, r.width - 16, rowH);
            if (GUI.Button(row, "전체 보기", sel == null ? _rowOn : _row)) Rig.Select(null);
            foreach (var b in Sim.Bodies)
            {
                if (b.Parent != null && b.Parent != open) continue;
                row.y += rowH;
                float indent = b.Parent != null ? 16 : 0;
                if (GUI.Button(new Rect(row.x + indent, row.y, row.width - indent, rowH), "     " + b.Name, b == sel ? _rowOn : _row)) Rig.Select(b);
                float dot = b.Parent != null ? 6 : 10;
                Dot(new Rect(row.x + indent + 14 - dot / 2, row.center.y - dot / 2, dot, dot), b.Color);
            }
        }

        void Info(Body b, float w)
        {
            const float width = 320, pad = 20;
            float inner = width - pad * 2, x = w - width - 20 + pad;
            float sumH = _body.CalcHeight(new GUIContent(b.Summary), inner);
            int rows = b.Facts.Length / 2, live = b.Info?.Elements == null ? 0 : b.Id == "earth" ? 2 : 3;
            float height = pad * 2 + 62 + sumH + 14 + rows * 27 + (live > 0 ? 21 + live * 27 : 0);
            var r = new Rect(w - width - 20, 20, width, height);
            Panel(r);

            float y = r.y + pad;
            GUI.Label(new Rect(x, y - 4, inner, 36), b.Name, _h2);
            GUI.Label(new Rect(x, y + 32, inner, 22), b.Kind, _muted);
            if (GUI.Button(new Rect(r.xMax - 70, r.y + 14, 54, 32), "닫기", _button)) { Rig.Select(null); return; }
            y += 62;
            GUI.Label(new Rect(x, y, inner, sumH), b.Summary, _body);
            y += sumH + 14;
            for (int i = 0; i < rows; i++) Fact(x, ref y, inner, b.Facts[i * 2], b.Facts[i * 2 + 1], Ink);
            if (live == 0) return;

            y += 10;
            Fill(new Rect(x, y, inner, 1), new Color(1, 1, 1, 0.14f));
            y += 10;
            float sun = b.HelioAu.magnitude;
            Fact(x, ref y, inner, "현재 태양 거리", $"{sun:0.000} AU", Accent);
            if (b.Id != "earth")
            {
                float earth = Vector3.Distance(b.HelioAu, Sim.Bodies.Find(e => e.Id == "earth").HelioAu);
                Fact(x, ref y, inner, "현재 지구 거리", $"{earth:0.000} AU", Accent);
            }
            Fact(x, ref y, inner, "햇빛 도달 시간", LightTime(sun), Accent);
        }

        static string LightTime(float au)
        {
            int s = Mathf.RoundToInt((float)(au * LightMinutesPerAu * 60));
            return s >= 3600 ? $"{s / 3600}시간 {s / 60 % 60}분" : $"{s / 60}분 {s % 60}초";
        }

        void Fact(float x, ref float y, float width, string label, string value, Color color)
        {
            GUI.Label(new Rect(x, y, width, 24), label, _muted);
            _value.normal.textColor = color;
            GUI.Label(new Rect(x, y, width, 24), value, _value);
            y += 27;
        }

        void TimeBar(float w, float h)
        {
            const float width = 820, bh = 40;
            var r = new Rect((w - width) / 2, h - 84, width, 60);
            Panel(r);
            float x = r.x + 10, y = r.y + 10;
            bool Btn(string text, float bw, bool on = false)
            {
                bool hit = GUI.Button(new Rect(x, y, bw, bh), text, on ? _buttonOn : _button);
                x += bw + 6;
                return hit;
            }

            if (Btn(Sim.Paused ? "재생" : "일시정지", 88, Sim.Paused)) Sim.Paused = !Sim.Paused;
            if (Btn("되감기", 76, Sim.Reverse)) Sim.Reverse = !Sim.Reverse;
            if (Btn("느리게", 70)) Sim.SpeedIndex = Mathf.Max(0, Sim.SpeedIndex - 1);
            _value.normal.textColor = Ink;
            var old = _value.alignment; _value.alignment = TextAnchor.MiddleCenter;
            GUI.Label(new Rect(x, y, 112, bh), SolarSystemSim.Speeds[Sim.SpeedIndex].label, _value);
            _value.alignment = old;
            x += 118;
            if (Btn("빠르게", 70)) Sim.SpeedIndex = Mathf.Min(SolarSystemSim.Speeds.Length - 1, Sim.SpeedIndex + 1);
            if (Btn("현재 시각", 88)) Sim.GoToNow();
            x += 8;
            Fill(new Rect(x - 7, y + 6, 1, bh - 12), new Color(1, 1, 1, 0.16f));
            if (Btn("궤도", 60, Sim.ShowOrbits)) Sim.ShowOrbits = !Sim.ShowOrbits;
            if (Btn("이름", 60, ShowLabels)) ShowLabels = !ShowLabels;
            if (Btn("실제 거리 비율", 126, Sim.RealDistances)) Sim.RealDistances = !Sim.RealDistances;

            GUI.Label(new Rect(0, r.yMax + 1, w, 22),
                Sim.RealDistances ? "궤도 간격은 실제 비율, 천체 크기는 확대해 표시" : "거리와 크기를 보기 쉽게 압축해 표시", _label);
        }

        void Labels(float w, float h)
        {
            if (Event.current.type != EventType.Repaint) return;
            _labels.Clear();
            float pxPerUnit = Screen.height / (2 * Mathf.Tan(Rig.Cam.fieldOfView * 0.5f * Mathf.Deg2Rad));
            foreach (var b in Sim.Bodies)
            {
                if (b.Parent != null && !MoonVisible(b)) continue;
                var s = Rig.Cam.WorldToScreenPoint(b.Position);
                if (s.z <= 0 || Hidden(b)) continue;
                float radius = b.Radius * pxPerUnit / s.z / _scale;
                if (radius > h * 0.3f) continue;
                if (radius < 3 && b.Parent == null) // too small to see at this distance
                {
                    Dot(new Rect(s.x / _scale - 4, (Screen.height - s.y) / _scale - 4, 8, 8), Color.Lerp(b.Color, Color.white, 0.3f));
                    radius = 4;
                }
                var size = _label.CalcSize(new GUIContent(b.Name));
                var r = new Rect(s.x / _scale - size.x / 2, (Screen.height - s.y) / _scale + radius + 5, size.x, size.y);
                bool clash = false;
                foreach (var o in _labels) if (o.Overlaps(r)) { clash = true; break; }
                if (clash && b != Rig.Target) continue;
                _labels.Add(r);
                GUI.color = new Color(0, 0, 0, 0.6f);
                GUI.Label(new Rect(r.x + 1, r.y + 1, r.width, r.height), b.Name, _label);
                GUI.color = Color.Lerp(b.Color, Color.white, 0.65f);
                GUI.Label(r, b.Name, _label);
                GUI.color = Color.white;
            }
        }

        /// <summary>True when another body sits between the camera and this one.</summary>
        bool Hidden(Body b)
        {
            var eye = Rig.transform.position;
            var to = b.Position - eye;
            float len = to.magnitude;
            foreach (var o in Sim.Bodies)
            {
                if (o == b) continue;
                float along = Vector3.Dot(o.Position - eye, to / len);
                if (along > 0 && along < len && Vector3.Distance(eye + to / len * along, o.Position) < o.Radius) return true;
            }
            return false;
        }

        // ---------- drawing helpers ----------

        static void Fill(Rect r, Color c)
        {
            GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = Color.white;
        }

        void Dot(Rect r, Color c)
        {
            GUI.color = c; GUI.DrawTexture(r, _round); GUI.color = Color.white;
        }

        static Texture2D Rounded(int radius, Color c)
        {
            int n = radius * 2 + 2;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = Mathf.Max(radius - x - 0.5f, x + 0.5f - (n - radius), 0), dy = Mathf.Max(radius - y - 0.5f, y + 0.5f - (n - radius), 0);
                    t.SetPixel(x, y, new Color(c.r, c.g, c.b, c.a * Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f)));
                }
            t.Apply();
            return t;
        }

        void BuildStyles()
        {
            var font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR", "Noto Sans KR", "NanumGothic" }, 16);
            GUIStyle Text(int size, Color c, TextAnchor a = TextAnchor.MiddleLeft, FontStyle f = FontStyle.Normal)
            {
                var s = new GUIStyle { font = font, fontSize = size, alignment = a, fontStyle = f };
                s.normal.textColor = c;
                return s;
            }
            GUIStyle Button(Color bg, Color hover, Color ink, TextAnchor a)
            {
                var s = Text(15, ink, a);
                s.border = new RectOffset(8, 8, 8, 8);
                s.padding = new RectOffset(10, 10, 0, 0);
                s.normal.background = Rounded(8, bg);
                s.hover.background = s.active.background = Rounded(8, hover);
                s.hover.textColor = s.active.textColor = ink;
                return s;
            }
            _round = Rounded(16, Color.white);
            _title = Text(36, Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            _date = Text(18, Ink);
            _h2 = Text(27, Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            _body = Text(15, Ink, TextAnchor.UpperLeft); _body.wordWrap = true;
            _muted = Text(15, Muted);
            _value = Text(15, Ink, TextAnchor.MiddleRight);
            _label = Text(14, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            _panel = new GUIStyle { border = new RectOffset(12, 12, 12, 12) };
            _panel.normal.background = Rounded(12, Color.white);
            var dark = new Color(0.07f, 0.06f, 0.04f);
            _button = Button(new Color(1, 1, 1, 0.09f), new Color(1, 1, 1, 0.2f), Ink, TextAnchor.MiddleCenter);
            _buttonOn = Button(Accent, Color.Lerp(Accent, Color.white, 0.25f), dark, TextAnchor.MiddleCenter);
            _row = Button(Color.clear, new Color(1, 1, 1, 0.12f), Ink, TextAnchor.MiddleLeft);
            _rowOn = Button(new Color(1, 1, 1, 0.2f), new Color(1, 1, 1, 0.26f), Ink, TextAnchor.MiddleLeft);
        }
    }
}
