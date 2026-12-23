using System.Collections.Generic;
using FlameMatch.Rules;
using UnityEngine;

namespace FlameMatch
{
    /// <summary>The practice hall: one room, one fire place and a rack with all six extinguishers.</summary>
    public sealed class Hall
    {
        public static readonly Vector3 Start = new Vector3(0f, 0f, -2.2f);
        public readonly Bounds Walkable = new Bounds(new Vector3(0f, 0f, 0f), new Vector3(6f, 1f, 7f));
        /// <summary>Upright plane through the rack, facing the room.</summary>
        public readonly Plane RackFront;
        public readonly Fire Fire;
        public readonly List<Extinguisher> Rack = new List<Extinguisher>();

        public Hall(Transform parent)
        {
            var root = new GameObject("Hall").transform;
            root.SetParent(parent, false);
            Color wall = Ui.Hex("#E8E2D6"), floor = Ui.Hex("#8C8F8B"), trim = Ui.Hex("#3C5A66");
            Shapes.Box(root, new Vector3(0f, -0.05f, 0f), new Vector3(8f, 0.1f, 9f), floor);
            Shapes.Box(root, new Vector3(0f, 3.25f, 0f), new Vector3(8f, 0.1f, 9f), Ui.Hex("#F3F0E8"));
            Shapes.Box(root, new Vector3(0f, 1.6f, 4.5f), new Vector3(8f, 3.2f, 0.1f), wall);
            Shapes.Box(root, new Vector3(0f, 1.6f, -4.5f), new Vector3(8f, 3.2f, 0.1f), wall);
            Shapes.Box(root, new Vector3(-4f, 1.6f, 0f), new Vector3(0.1f, 3.2f, 9f), wall);
            Shapes.Box(root, new Vector3(4f, 1.6f, 0f), new Vector3(0.1f, 3.2f, 9f), wall);
            Shapes.Box(root, new Vector3(0f, 0.5f, 4.44f), new Vector3(8f, 1f, 0.02f), trim);
            Shapes.Box(root, new Vector3(3.94f, 0.5f, 0f), new Vector3(0.02f, 1f, 9f), trim);
            Shapes.Box(root, new Vector3(-3.94f, 0.5f, 0f), new Vector3(0.02f, 1f, 9f), trim);
            // Floor marking around the fire place
            foreach (float s in new[] { -1f, 1f })
            {
                Shapes.Box(root, new Vector3(1.4f * s, 0.003f, 2.2f), new Vector3(0.08f, 0.006f, 2.9f), Ui.Hex("#F2C230"));
                Shapes.Box(root, new Vector3(0f, 0.003f, 2.2f + 1.41f * s), new Vector3(2.88f, 0.006f, 0.08f), Ui.Hex("#F2C230"));
            }
            Shapes.Sign(root, "FLAMEMATCH", new Vector3(0f, 2.72f, 4.43f), Vector3.forward, 0.26f, trim);
            Shapes.Sign(root, "ดูไฟให้ออก  เลือกถังให้ตรง", new Vector3(0f, 2.36f, 4.43f), Vector3.forward, 0.15f, Ui.Ember);
            Shapes.Sign(root, "PASS\nดึงสลัก\nเล็งที่ฐานไฟ\nบีบคัน\nส่ายซ้าย-ขวา", new Vector3(3.93f, 1.95f, 0.8f), Vector3.right, 0.17f, trim);

            var rack = new GameObject("Rack").transform;
            rack.SetParent(root, false);
            rack.localPosition = new Vector3(-2.75f, 0f, 2.6f);
            rack.localRotation = Quaternion.Euler(0f, -50f, 0f);
            Shapes.Box(rack, new Vector3(0f, 0.35f, 0f), new Vector3(2.9f, 0.7f, 0.4f), Ui.Hex("#C9BFAE"));
            RackFront = new Plane(-rack.forward, rack.position);
            for (int i = 0; i < ExtinguisherRules.AllTypes.Length; i++)
            {
                ExtinguisherType type = ExtinguisherRules.AllTypes[i];
                float x = -1.2f + i * 0.48f;
                Rack.Add(Extinguisher.Create(type, rack, new Vector3(x, 1.11f, 0f)));
                Shapes.Sign(rack, (i + 1).ToString(), new Vector3(x, 0.55f, -0.21f), Vector3.forward, 0.16f, Ui.Ink);
            }

            Fire = Fire.Create(root, new Vector3(0f, 0f, 2.2f));

            var sun = new GameObject("Light").AddComponent<Light>();
            sun.transform.SetParent(root, false);
            sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            sun.type = LightType.Directional;
            sun.intensity = 0.75f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = Ui.Hex("#8C9096");
            RenderSettings.skybox = null;
        }

        /// <summary>True for a point between the four walls.</summary>
        public static bool Inside(Vector3 p) => Mathf.Abs(p.x) < 3.85f && Mathf.Abs(p.z) < 4.35f;

        /// <summary>The extinguisher on the rack that the ray points at from close by, or null. The one in the hand does not count.</summary>
        public Extinguisher Find(Ray ray, float maxDistance, Extinguisher held)
        {
            Extinguisher best = null;
            float bestMiss = 0.15f;
            foreach (Extinguisher e in Rack)
            {
                if (e == held) continue;
                for (float y = -0.4f; y < 0.16f; y += 0.09f) // from the foot to the handle
                {
                    Vector3 to = e.transform.position + Vector3.up * y - ray.origin;
                    float along = Vector3.Dot(to, ray.direction);
                    if (along < 0f || along > maxDistance) continue;
                    float miss = (to - ray.direction * along).magnitude;
                    if (miss >= bestMiss) continue;
                    bestMiss = miss;
                    best = e;
                }
            }
            return best;
        }
    }
}
