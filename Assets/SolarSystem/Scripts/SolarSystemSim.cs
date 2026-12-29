using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SolarSystem
{
    /// <summary>One object in the scene: the Sun, a planet or a moon.</summary>
    public class Body
    {
        public string Id, Name, Kind, Summary;
        public string[] Facts;
        public Color Color;
        public Body Parent;                 // null for the Sun and planets
        public BodyInfo Info;               // null for moons
        public MoonInfo Moon;               // null otherwise
        public Transform Root;              // position and size; never rotated
        public Transform Equator;           // tilted to the body's equator
        public Transform Surface;           // spins
        public Vector3 HelioAu;             // real position, planets only
        public float BaseRadius, Spin;
        public double MoonAngle;
        public Material Mat, Line;
        public Mesh OrbitMesh;
        public Renderer LineRenderer;
        public Vector3 Position => Root.position;
        public float Radius => Surface.lossyScale.x;
    }

    /// <summary>Builds the solar system on Play and moves it. Planet positions follow the real calendar date.</summary>
    [DefaultExecutionOrder(-10)]
    public class SolarSystemSim : MonoBehaviour
    {
        // Display distance = CompressedK * au^CompressedPow ("easy to see") or LinearK * au ("real proportions").
        const float CompressedK = 17, CompressedPow = 0.55f, LinearK = 8;
        const float SunRadius = 5, SunRadiusReal = 1.2f, PlanetScaleReal = 0.3f;
        const int OrbitSegments = 512;
        const float MaxEarthSpin = 40, MaxMoonSpeed = 90; // degrees per second, so fast-forward doesn't strobe

        static readonly DateTime J2000 = new DateTime(2000, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        static readonly double MinDays = (new DateTime(1000, 1, 1) - J2000).TotalDays, MaxDays = (new DateTime(3000, 1, 1) - J2000).TotalDays;

        public static readonly (string label, double daysPerSecond)[] Speeds =
        {
            ("실시간", 1 / 86400.0), ("1초 = 1시간", 1 / 24.0), ("1초 = 6시간", 0.25), ("1초 = 1일", 1), ("1초 = 5일", 5),
            ("1초 = 1개월", 30), ("1초 = 3개월", 91), ("1초 = 1년", 365.25), ("1초 = 5년", 1826)
        };

        [Range(0, 8)] public int SpeedIndex = 4;
        public bool Paused, Reverse, ShowOrbits = true, RealDistances;

        public readonly List<Body> Bodies = new List<Body>();
        public Body Sun { get; private set; }
        public double Days { get; private set; }
        public DateTime Date => J2000.AddDays(Days);
        public float RealBlend => Mathf.SmoothStep(0, 1, _blend);

        Mesh _sphere;
        Material _asteroids, _kuiper, _sky;
        float _blend, _builtBlend = -1;
        double _builtDays;

        void Awake()
        {
            _sphere = MeshFactory.Sphere();
            GoToNow();
            _blend = RealDistances ? 1 : 0;
            BuildSky();
            BuildSun();
            foreach (var p in BodyCatalog.Planets) BuildPlanet(p);
            _asteroids = BuildBelt("소행성대", MeshFactory.Belt(5000, 2.06f, 3.3f, 0.12f, 1, 7, true), new Color(0.78f, 0.70f, 0.62f, 0.8f));
            _kuiper = BuildBelt("카이퍼대", MeshFactory.Belt(5000, 36, 50, 0.12f, 3, 11, false), new Color(0.55f, 0.68f, 0.85f, 0.4f));
            Step(0);
        }

        public void GoToNow() => Days = (DateTime.UtcNow - J2000).TotalDays;

        void Update()
        {
            _blend = Mathf.MoveTowards(_blend, RealDistances ? 1 : 0, Time.unscaledDeltaTime / 1.6f);
            double rate = Paused ? 0 : Speeds[SpeedIndex].daysPerSecond * (Reverse ? -1 : 1);
            double before = Days;
            Days = Math.Max(MinDays, Math.Min(MaxDays, Days + rate * Time.deltaTime));
            Step(Days - before);
        }

        public float ToDisplay(float au) =>
            Mathf.Lerp(CompressedK * Mathf.Pow(au, CompressedPow), LinearK * au, RealBlend);

        Vector3 ToDisplay(Vector3 au)
        {
            float r = au.magnitude;
            return au * (ToDisplay(r) / r);
        }

        void Step(double deltaDays)
        {
            float real = RealBlend;
            bool rebuild = !Mathf.Approximately(real, _builtBlend) || Math.Abs(Days - _builtDays) > 1500;
            if (rebuild) { _builtBlend = real; _builtDays = Days; }

            double rate = Math.Abs(Speeds[SpeedIndex].daysPerSecond);
            double spinScale = Math.Min(1, MaxEarthSpin / (361 * rate));
            float dir = Reverse ? -1 : 1;

            foreach (var b in Bodies)
            {
                if (b.Moon != null) StepMoon(b, deltaDays, rate, dir);
                else
                {
                    if (b.Info.Elements != null)
                    {
                        var orbit = Orbit.At(b.Info, Days);
                        double ecc = orbit.EccentricAnomaly();
                        b.HelioAu = orbit.Position(ecc);
                        b.Root.localPosition = ToDisplay(b.HelioAu);
                        b.Root.localScale = Vector3.one * Mathf.Lerp(1, PlanetScaleReal, real);
                        if (rebuild) RebuildOrbit(b, orbit);
                        b.Line.SetFloat("_Head", Mathf.Repeat((float)(ecc / (2 * Math.PI)), 1));
                        b.Line.SetFloat("_Direction", dir);
                    }
                    else b.Root.localScale = Vector3.one * Mathf.Lerp(1, SunRadiusReal / SunRadius, real);

                    // At slow speeds Earth shows its true orientation (sidereal time); otherwise spin is capped.
                    if (b.Id == "earth" && spinScale >= 1)
                        b.Spin = (float)((280.46062 + 360.98564737 * Days - 180) % 360);
                    else
                        b.Spin = (float)((b.Spin + 360 * 24 / b.Info.RotationHours * deltaDays * spinScale) % 360);
                    b.Surface.localRotation = Quaternion.Euler(0, -b.Spin, 0);
                    if (b.Id == "earth") b.Mat.SetFloat("_CloudShift", Time.time * 0.0012f % 1);
                }
                if (b.LineRenderer) b.LineRenderer.enabled = ShowOrbits;
            }

            foreach (var m in new[] { _asteroids, _kuiper })
            {
                m.SetFloat("_Days", (float)Days);
                m.SetFloat("_Blend", real);
            }
        }

        void StepMoon(Body b, double deltaDays, double rate, float dir)
        {
            if (b.Id == "moon") b.MoonAngle = (218.316 + 13.176396 * Days) % 360; // real mean longitude
            else
            {
                double perDay = 360 / b.Moon.PeriodDays;
                b.MoonAngle = (b.MoonAngle + perDay * deltaDays * Math.Min(1, MaxMoonSpeed / Math.Abs(perDay * rate))) % 360;
            }
            float a = (float)b.MoonAngle * Mathf.Deg2Rad;
            b.Root.localPosition = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (b.Moon.Distance * b.Parent.BaseRadius);
            b.Surface.localRotation = Quaternion.Euler(0, -(float)b.MoonAngle, 0); // tidally locked; u = 0.5 faces the planet
            b.Line.SetFloat("_Head", Mathf.Repeat((float)(b.MoonAngle / 360), 1));
            b.Line.SetFloat("_Direction", dir * Math.Sign(b.Moon.PeriodDays));
        }

        void RebuildOrbit(Body b, Orbit orbit)
        {
            var pts = new Vector3[OrbitSegments];
            for (int i = 0; i < OrbitSegments; i++) pts[i] = ToDisplay(orbit.Position(2 * Math.PI * i / OrbitSegments));
            MeshFactory.OrbitRibbon(b.OrbitMesh, pts);
        }

        // ---------- construction ----------

        static Material Mat(string shader) => new Material(Resources.Load<Shader>("Shaders/" + shader));

        static Texture2D Tex(string name)
        {
            var t = Resources.Load<Texture2D>("Textures/" + name);
            if (!t) Debug.LogError($"[SolarSystem] Missing texture: {name}");
            return t;
        }

        static Transform Node(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        static Renderer Draw(string name, Transform parent, Mesh mesh, Material mat)
        {
            var go = Node(name, parent).gameObject;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return r;
        }

        void BuildSky()
        {
            _sky = Mat("MilkyWay");
            _sky.mainTexture = Tex("2k_stars_milky_way");
            RenderSettings.skybox = _sky;
            Draw("별", transform, MeshFactory.Stars(4500, 3), Mat("Stars"));
        }

        Material BuildBelt(string name, Mesh mesh, Color color)
        {
            var m = Mat("Belt");
            m.SetColor("_Color", color);
            m.SetVector("_Map", new Vector4(CompressedK, CompressedPow, LinearK, 0));
            Draw(name, transform, mesh, m);
            return m;
        }

        Body NewBody(BodyInfo info, float radius)
        {
            var b = new Body { Id = info.Id, Name = info.Name, Kind = info.Kind, Summary = info.Summary, Facts = info.Facts, Color = info.Color, Info = info, BaseRadius = radius };
            b.Root = Node(info.Name, transform);
            b.Equator = Node("적도면", b.Root);
            var pole = Orbit.FromEquatorial(info.PoleRaDec.x, info.PoleRaDec.y);
            // X axis on the ascending node of the equator: for Earth this is the vernal equinox.
            var node = info.Id == "earth" ? Vector3.right : Vector3.Cross(Vector3.up, pole).normalized;
            b.Equator.localRotation = Quaternion.LookRotation(Vector3.Cross(node, pole), pole);
            Bodies.Add(b);
            return b;
        }

        void BuildSun()
        {
            var b = Sun = NewBody(BodyCatalog.Sun, SunRadius);
            b.Mat = Mat("Sun");
            b.Mat.mainTexture = Tex(b.Info.Texture);
            b.Surface = Draw("표면", b.Equator, _sphere, b.Mat).transform;
            b.Surface.localScale = Vector3.one * SunRadius;
            Draw("코로나", b.Root, MeshFactory.Quad(), Mat("Corona")).transform.localScale = Vector3.one * SunRadius;
        }

        void BuildPlanet(BodyInfo info)
        {
            // Square root keeps Jupiter bigger than Earth without swallowing the inner planets.
            var b = NewBody(info, Mathf.Sqrt(info.RadiusKm / 6371f));
            b.Mat = Mat("Planet");
            b.Mat.mainTexture = Tex(info.Texture);
            b.Mat.SetColor("_Tint", info.Tint);
            b.Mat.SetColor("_Rim", info.Atmosphere);
            b.Surface = Draw("표면", b.Equator, _sphere, b.Mat).transform;
            b.Surface.localScale = Vector3.one * b.BaseRadius;

            if (info.Id == "earth")
            {
                b.Mat.SetTexture("_NightTex", Tex("2k_earth_nightmap"));
                b.Mat.SetTexture("_CloudTex", Tex("2k_earth_clouds"));
                b.Mat.SetFloat("_Specular", 0.7f);
            }
            if (info.Atmosphere.a > 0)
            {
                const float shell = 1.05f;
                var halo = Mat("Atmosphere");
                halo.SetColor("_Color", info.Atmosphere);
                halo.SetFloat("_Shell", shell);
                Draw("대기", b.Root, _sphere, halo).transform.localScale = Vector3.one * (b.BaseRadius * shell);
            }
            if (info.Ring.y > 0)
            {
                var tex = Tex("2k_saturn_ring_alpha");
                var ring = Mat("Ring");
                ring.mainTexture = tex;
                Draw("고리", b.Equator, MeshFactory.Ring(info.Ring.x, info.Ring.y), ring).transform.localScale = Vector3.one * b.BaseRadius;
                b.Mat.SetTexture("_RingTex", tex);
                b.Mat.SetVector("_RingRange", info.Ring);
            }

            b.OrbitMesh = new Mesh { name = info.Name + " 궤도" };
            AddLine(b, transform, new Color(info.Color.r, info.Color.g, info.Color.b, 0.85f), 1.6f);
            foreach (var m in info.Moons) BuildMoon(b, m);
        }

        void BuildMoon(Body planet, MoonInfo info)
        {
            var b = new Body
            {
                Id = info.Id, Name = info.Name, Kind = planet.Name + "의 위성", Summary = info.Summary, Facts = info.Facts,
                Color = Color.Lerp(info.Tint, Color.white, 0.3f), Moon = info, Parent = planet,
                BaseRadius = Mathf.Sqrt(info.RadiusKm / 6371f) * 0.45f, MoonAngle = info.Id.GetHashCode() % 360
            };
            // Earth's Moon follows the ecliptic; the others circle their planet's equator.
            var plane = info.Id == "moon" ? planet.Root : planet.Equator;
            b.Root = Node(info.Name, plane);
            b.Equator = b.Root;
            b.Mat = Mat("Planet");
            b.Mat.mainTexture = Tex("2k_moon");
            b.Mat.SetColor("_Tint", info.Tint);
            b.Surface = Draw("표면", b.Root, _sphere, b.Mat).transform;
            b.Surface.localScale = Vector3.one * b.BaseRadius;

            var pts = new Vector3[128];
            for (int i = 0; i < pts.Length; i++)
            {
                float a = 2 * Mathf.PI * i / pts.Length;
                pts[i] = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (info.Distance * planet.BaseRadius);
            }
            b.OrbitMesh = new Mesh { name = info.Name + " 궤도" };
            MeshFactory.OrbitRibbon(b.OrbitMesh, pts);
            AddLine(b, plane, new Color(1, 1, 1, 0.4f), 1);
            Bodies.Add(b);
        }

        static void AddLine(Body b, Transform parent, Color color, float width)
        {
            b.Line = Mat("OrbitLine");
            b.Line.SetColor("_Color", color);
            b.Line.SetFloat("_Width", width);
            b.LineRenderer = Draw(b.Name + " 궤도", parent, b.OrbitMesh, b.Line);
        }
    }
}
