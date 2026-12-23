using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FlameMatch
{
    /// <summary>Everything visible is made here from primitives, particles and generated sound: no imported art.</summary>
    public static class Shapes
    {
        private static readonly Dictionary<Color, Material> Solids = new Dictionary<Color, Material>();
        private static Material particle;
        private static AudioClip noise;

        public static Material Solid(Color color)
        {
            if (Solids.TryGetValue(color, out Material m) && m != null) return m;
            m = new Material(Resources.Load<Material>("Solid"));
            m.SetColor("_BaseColor", color);
            Solids[color] = m;
            return m;
        }

        public static GameObject Box(Transform parent, Vector3 center, Vector3 size, Color color)
        {
            return Make(PrimitiveType.Cube, parent, center, size, color);
        }

        public static GameObject Cylinder(Transform parent, Vector3 center, float diameter, float height, Color color)
        {
            return Make(PrimitiveType.Cylinder, parent, center, new Vector3(diameter, height * 0.5f, diameter), color);
        }

        public static GameObject Ball(Transform parent, Vector3 center, Vector3 size, Color color)
        {
            return Make(PrimitiveType.Sphere, parent, center, size, color);
        }

        private static GameObject Make(PrimitiveType type, Transform parent, Vector3 center, Vector3 scale, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = Solid(color);
            return go;
        }

        /// <summary>Text in the world, read by someone looking along <paramref name="view"/>.</summary>
        public static Text Sign(Transform parent, string text, Vector3 position, Vector3 view, float letterHeight, Color color)
        {
            var go = new GameObject("Sign", typeof(Canvas));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.LookRotation(view, Vector3.up);
            go.transform.localScale = Vector3.one * (letterHeight / 60f);
            Text label = Ui.Label(go.transform, text, 0, 0, 1600, 900, 60, color, TextAnchor.MiddleCenter);
            RectTransform rect = label.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            return label;
        }

        /// <summary>A looping particle system that emits along its local +Z.</summary>
        public static ParticleSystem Particles(Transform parent, string name, Color a, Color b, float life, float speed, float size, Vector3 area)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.7f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
            main.startColor = new ParticleSystem.MinMaxGradient(a, b);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 600;
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = area;
            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 0f;
            ParticleSystem.ColorOverLifetimeModule fade = ps.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0.7f, 0.6f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            if (particle == null)
            {
                particle = new Material(Resources.Load<Material>("Particle"));
                particle.mainTexture = SoftDot();
            }
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = particle;
            ps.Play();
            return ps;
        }

        private static Texture2D SoftDot()
        {
            const int size = 64;
            var dot = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    var p = new Vector2((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f);
                    float a = Mathf.Clamp01(1f - p.magnitude);
                    dot.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
            dot.Apply();
            return dot;
        }

        /// <summary>Looping noise: high-pitched it is a hissing nozzle, low-pitched a burning fire.</summary>
        public static AudioSource Noise(Transform parent, float pitch)
        {
            if (noise == null)
            {
                var random = new System.Random(7);
                var samples = new float[44100];
                float smooth = 0f;
                for (int i = 0; i < samples.Length; i++)
                {
                    smooth = Mathf.Lerp(smooth, (float)random.NextDouble() * 2f - 1f, 0.35f);
                    float edge = Mathf.Min(1f, Mathf.Min(i, samples.Length - 1 - i) / 800f);
                    samples[i] = smooth * 0.6f * edge;
                }
                noise = AudioClip.Create("Noise", samples.Length, 1, 22050, false);
                noise.SetData(samples, 0);
            }
            var source = parent.gameObject.AddComponent<AudioSource>();
            source.clip = noise;
            source.loop = true;
            source.pitch = pitch;
            source.spatialBlend = 0.8f;
            source.volume = 0f;
            source.Play();
            return source;
        }
    }
}
