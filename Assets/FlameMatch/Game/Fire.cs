using FlameMatch.Rules;
using UnityEngine;

namespace FlameMatch
{
    /// <summary>What burns and how it looks at a level of 0-100. It also tells where a nozzle points on the fire.</summary>
    public sealed class Fire : MonoBehaviour
    {
        private const float Reach = 5.5f;

        private Transform prop;
        private Transform flameRoot;
        private ParticleSystem flames;
        private ParticleSystem smoke;
        private Light glow;
        private AudioSource sound;
        private Vector2 footprint;
        private Vector2 surface;
        private bool real;
        private float floor;
        private float level;

        /// <param name="inTown">True when real things burn, so nothing has to be built to burn.</param>
        public static Fire Create(Transform parent, Vector3 position, bool inTown)
        {
            var go = new GameObject("Fire");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            var f = go.AddComponent<Fire>();
            f.real = inTown;
            f.flameRoot = new GameObject("Flames").transform;
            f.flameRoot.SetParent(go.transform, false);
            f.flames = Shapes.Particles(f.flameRoot, "Flame", Ui.Hex("#FFC23D"), Ui.Hex("#FF4B12"), 0.9f, 1.4f, 0.5f, Vector3.one);
            f.flames.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            ParticleSystem.SizeOverLifetimeModule shrink = f.flames.sizeOverLifetime;
            shrink.enabled = true;
            shrink.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.15f));
            f.smoke = Shapes.Particles(f.flameRoot, "Smoke", Ui.Hex("#3A3A3A", 0.35f), Ui.Hex("#6A6A6A", 0.25f), 3.2f, 0.9f, 1.1f, Vector3.one);
            f.smoke.transform.localPosition = Vector3.up * 0.8f;
            f.smoke.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            f.glow = f.flameRoot.gameObject.AddComponent<Light>();
            f.glow.type = LightType.Point;
            f.glow.color = Ui.Hex("#FF9A45");
            f.sound = Shapes.Noise(f.flameRoot, 0.35f);
            f.SetLevel(0f);
            return f;
        }

        public Vector3 Base => flameRoot.position;

        private float Height => Mathf.Lerp(0.5f, 2.2f, level / 100f);
        private float HalfWidth => footprint.x * 0.5f * Mathf.Lerp(0.8f, 1.6f, level / 100f) + 0.12f;

        /// <summary>Puts the fire on a real thing: where it burns, the floor below it and the size of what burns.</summary>
        public void MoveTo(Vector3 position, float floorHeight, Vector2 size)
        {
            transform.position = position;
            floor = floorHeight;
            surface = size;
        }

        public void Show(FireClass kind)
        {
            Clear();
            if (real)
            {
                footprint = surface;
                flameRoot.localPosition = Vector3.zero;
                ShowSource(kind);
                return;
            }
            prop = new GameObject("Burning " + kind).transform;
            prop.SetParent(transform, false);
            Color wood = Ui.Hex("#9A6A3C"), steel = Ui.Hex("#8E979E"), dark = Ui.Hex("#2E3236"), white = Ui.Hex("#E9ECEE");
            float top = 0f;
            switch (kind)
            {
                case FireClass.A: // a pallet with boxes and paper
                    footprint = new Vector2(1f, 0.7f);
                    for (int i = 0; i < 4; i++) Shapes.Box(prop, new Vector3(-0.45f + i * 0.3f, 0.06f, 0f), new Vector3(0.2f, 0.12f, 0.9f), wood);
                    Shapes.Box(prop, new Vector3(-0.22f, 0.32f, 0.05f), new Vector3(0.5f, 0.4f, 0.5f), Ui.Hex("#C79A63"));
                    Shapes.Box(prop, new Vector3(0.32f, 0.26f, -0.05f), new Vector3(0.4f, 0.28f, 0.4f), Ui.Hex("#B98850"));
                    Shapes.Box(prop, new Vector3(0.3f, 0.43f, -0.05f), new Vector3(0.3f, 0.06f, 0.22f), white);
                    top = 0.2f;
                    break;
                case FireClass.B: // a spill tray with a fuel can
                    footprint = new Vector2(1.1f, 0.8f);
                    Shapes.Box(prop, new Vector3(0f, 0.05f, 0f), new Vector3(1.4f, 0.1f, 1f), dark);
                    Shapes.Box(prop, new Vector3(0f, 0.105f, 0f), new Vector3(1.25f, 0.01f, 0.86f), Ui.Hex("#6B4A1C"));
                    Shapes.Box(prop, new Vector3(1f, 0.22f, 0.25f), new Vector3(0.34f, 0.44f, 0.2f), Ui.Hex("#D43D2A"));
                    Shapes.Cylinder(prop, new Vector3(1.09f, 0.48f, 0.25f), 0.07f, 0.1f, dark);
                    Shapes.Box(prop, new Vector3(0.96f, 0.48f, 0.25f), new Vector3(0.16f, 0.04f, 0.04f), dark);
                    top = 0.1f;
                    break;
                case FireClass.C: // a live switch cabinet and an extension lead
                    footprint = new Vector2(0.8f, 0.5f);
                    Shapes.Box(prop, new Vector3(0f, 0.75f, 0.45f), new Vector3(1f, 1.5f, 0.35f), steel);
                    Shapes.Box(prop, new Vector3(0f, 0.95f, 0.265f), new Vector3(0.8f, 0.8f, 0.02f), Ui.Hex("#B7C0C6"));
                    for (int i = 0; i < 6; i++) Shapes.Box(prop, new Vector3(-0.3f + i % 3 * 0.3f, 1.12f - i / 3 * 0.3f, 0.245f), new Vector3(0.13f, 0.17f, 0.03f), dark);
                    GameObject bolt = Shapes.Box(prop, new Vector3(0f, 1.42f, 0.265f), new Vector3(0.13f, 0.13f, 0.02f), Ui.Hex("#F5C518"));
                    bolt.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                    Shapes.Box(prop, new Vector3(0f, 0.04f, -0.05f), new Vector3(0.7f, 0.07f, 0.12f), white);
                    for (int i = 0; i < 4; i++) Shapes.Box(prop, new Vector3(-0.24f + i * 0.16f, 0.09f, -0.05f), new Vector3(0.08f, 0.05f, 0.08f), dark);
                    top = 0.08f;
                    break;
                case FireClass.K: // a pan of hot oil on a stove
                    footprint = new Vector2(0.55f, 0.55f);
                    Shapes.Box(prop, new Vector3(0f, 0.4f, 0.1f), new Vector3(1.3f, 0.8f, 0.8f), steel);
                    Shapes.Box(prop, new Vector3(0f, 0.38f, -0.31f), new Vector3(0.8f, 0.45f, 0.02f), dark);
                    for (int i = 0; i < 4; i++) Shapes.Ball(prop, new Vector3(-0.36f + i * 0.24f, 0.7f, -0.32f), Vector3.one * 0.07f, dark);
                    Shapes.Cylinder(prop, new Vector3(0f, 0.86f, 0.05f), 0.6f, 0.12f, dark);
                    Shapes.Cylinder(prop, new Vector3(0f, 0.925f, 0.05f), 0.52f, 0.01f, Ui.Hex("#D9A126"));
                    Shapes.Box(prop, new Vector3(0.5f, 0.9f, 0.05f), new Vector3(0.45f, 0.035f, 0.06f), dark);
                    top = 0.92f;
                    break;
            }
            flameRoot.localPosition = new Vector3(0f, top, kind == FireClass.K ? 0.05f : 0f);
        }

        /// <summary>The little that the town does not have: spilled fuel, a broken cable and a pan of oil.</summary>
        private void ShowSource(FireClass kind)
        {
            prop = new GameObject("Source " + kind).transform;
            prop.SetParent(transform, false);
            Color dark = Ui.Hex("#2E3236");
            if (kind == FireClass.B)
            {
                Shapes.Cylinder(prop, Vector3.up * 0.005f, 1.5f, 0.01f, Ui.Hex("#3A2A12"));
                Shapes.Cylinder(prop, new Vector3(0.35f, 0.004f, 0.4f), 0.8f, 0.01f, Ui.Hex("#3A2A12"));
            }
            else if (kind == FireClass.K)
            {
                Shapes.Cylinder(prop, Vector3.up * -0.03f, 0.42f, 0.08f, dark);
                Shapes.Cylinder(prop, Vector3.up * 0.012f, 0.37f, 0.01f, Ui.Hex("#D9A126"));
                Shapes.Box(prop, new Vector3(-0.1f, 0f, -0.34f), new Vector3(0.05f, 0.025f, 0.34f), dark);
            }
        }

        public void Clear()
        {
            if (prop != null)
            {
                prop.gameObject.SetActive(false);
                Destroy(prop.gameObject);
            }
            prop = null;
            SetLevel(0f);
            flames.Clear();
            smoke.Clear();
        }

        public void SetLevel(float value)
        {
            level = value;
            float t = level / 100f;
            bool on = level > 0f;
            float spread = Mathf.Lerp(0.6f, 1.5f, t);
            ParticleSystem.ShapeModule area = flames.shape;
            area.scale = new Vector3(footprint.x * spread, footprint.y * spread, 0.03f);
            ParticleSystem.ShapeModule smokeArea = smoke.shape;
            smokeArea.scale = area.scale;
            ParticleSystem.MainModule main = flames.main;
            main.startSpeed = new ParticleSystem.MinMaxCurve(Mathf.Lerp(0.5f, 1.4f, t), Mathf.Lerp(0.9f, 3f, t));
            main.startSize = new ParticleSystem.MinMaxCurve(Mathf.Lerp(0.28f, 0.6f, t), Mathf.Lerp(0.55f, 1.25f, t));
            ParticleSystem.EmissionModule fire = flames.emission;
            fire.rateOverTime = on ? Mathf.Lerp(60f, 260f, t) : 0f;
            ParticleSystem.EmissionModule gray = smoke.emission;
            gray.rateOverTime = on ? Mathf.Lerp(3f, 16f, t) : 0f;
            glow.enabled = on;
            glow.range = Mathf.Lerp(3f, 9f, t);
            sound.volume = on ? Mathf.Lerp(0.15f, 0.6f, t) : 0f;
        }

        private void Update()
        {
            if (glow.enabled) glow.intensity = Mathf.Lerp(2f, 6f, level / 100f) * (0.8f + 0.4f * Mathf.PerlinNoise(Time.time * 7f, 0.3f));
        }

        /// <summary>
        /// Where a nozzle at <paramref name="nozzle"/> aiming along <paramref name="aim"/> points on the fire: the
        /// aim is followed to an upright plane through the fire that faces the player.
        /// </summary>
        public Vector3 Read(Vector3 nozzle, Ray aim, ref NozzleInput input, out bool tooFar)
        {
            Vector3 toFire = Base - nozzle;
            toFire.y = 0f;
            tooFar = toFire.magnitude > Reach;
            Vector3 far = aim.GetPoint(4f);
            if (toFire.sqrMagnitude < 0.01f || !new Plane(-toFire.normalized, Base).Raycast(aim, out float distance)) return far;

            Vector3 point = aim.GetPoint(distance);
            Vector3 side = Vector3.Cross(Vector3.up, toFire.normalized);
            float lateral = Vector3.Dot(point - Base, side);
            float height = point.y - Base.y;
            input.Lateral = lateral;
            input.AtFire = level > 0f && !tooFar && Mathf.Abs(lateral) <= HalfWidth && height > -0.12f && height < Height;
            input.AtBase = input.AtFire && height < Mathf.Max(0.3f, Height * 0.3f);
            if (point.y < floor && aim.origin.y > floor) return aim.GetPoint((aim.origin.y - floor) / -aim.direction.y); // it hits the floor first
            return distance < 12f ? point : far;
        }
    }
}
