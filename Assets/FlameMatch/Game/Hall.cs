using System.Collections.Generic;
using FlameMatch.Rules;
using UnityEngine;

namespace FlameMatch
{
    /// <summary>Where a round takes place: a fire and a rack with all six extinguishers, in a generated hall or in a town.</summary>
    public sealed class Hall
    {
        private const float SafeDistance = 1.5f;
        private const float RackDistance = 0.7f;
        private const float RackHalfWidth = 1.3f;
        private const float RackHalfDepth = 0.5f;
        private const float BodyRadius = 0.25f;
        private const float Leash = 5.5f;

        private readonly Town town;
        private readonly Transform rack;
        private Plane rackFront;

        public Vector3 Start { get; private set; } = new Vector3(0f, 0f, -2.2f);
        public readonly Fire Fire;
        public readonly List<Extinguisher> Rack = new List<Extinguisher>();

        public Hall(Transform parent, Town town)
        {
            if (town != null && !town.Complete)
            {
                Debug.LogWarning("The town needs a place for every kind of fire. Using the generated hall instead.");
                town = null;
            }
            this.town = town;
            var root = new GameObject("Hall").transform;
            root.SetParent(parent, false);
            if (town == null) BuildRoom(root);

            rack = new GameObject("Rack").transform;
            rack.SetParent(root, false);
            float step = town == null ? 0.48f : 0.34f, stand = town == null ? 0.7f : 0.45f;
            Shapes.Box(rack, new Vector3(0f, stand * 0.5f, 0f), new Vector3(step * 6f + 0.02f, stand, 0.4f), Ui.Hex("#C9BFAE"));
            for (int i = 0; i < ExtinguisherRules.AllTypes.Length; i++)
            {
                ExtinguisherType type = ExtinguisherRules.AllTypes[i];
                float x = (i - 2.5f) * step;
                Rack.Add(Extinguisher.Create(type, rack, new Vector3(x, stand + 0.41f, 0f), town != null && i < town.extinguishers.Length ? town.extinguishers[i] : null));
                Shapes.Sign(rack, (i + 1).ToString(), new Vector3(x, stand - 0.15f, -0.21f), Vector3.forward, 0.16f, Ui.Ink);
            }
            rack.localPosition = new Vector3(-2.75f, 0f, 2.6f);
            rack.localRotation = Quaternion.Euler(0f, -50f, 0f);
            rackFront = new Plane(-rack.forward, rack.position);

            Fire = Fire.Create(root, new Vector3(0f, 0f, 2.2f), town != null);
            Prepare(FireClass.A);
        }

        /// <summary>Moves the fire, the rack and the start to the place for this fire. The hall has one place for all.</summary>
        public void Prepare(FireClass kind)
        {
            Town.Spot spot = town != null ? town.Find(kind) : null;
            if (spot == null) return;
            Start = spot.start;
            Fire.MoveTo(spot.fire, spot.start.y, spot.size);
            rack.SetPositionAndRotation(spot.rack, Quaternion.Euler(0f, spot.rackYaw, 0f));
            rackFront = new Plane(-rack.forward, rack.position);
        }

        /// <summary>The name of the place, or null in the hall.</summary>
        public string PlaceName(FireClass kind) => town != null ? town.Find(kind)?.place : null;

        /// <summary>Where a step from one floor position to another really ends: not through walls, the rack or furniture, nor closer to the fire than is safe.</summary>
        public Vector3 Limit(Vector3 from, Vector3 to)
        {
            to = KeepInside(from, to);
            Vector3 away = to - Fire.Base;
            away.y = 0f;
            if (away.magnitude >= SafeDistance) return to;
            to += away.normalized * (SafeDistance - away.magnitude);
            return town == null ? to : KeepInside(from, to);
        }

        private Vector3 KeepInside(Vector3 from, Vector3 to)
        {
            if (town == null)
            {
                to = new Vector3(Mathf.Clamp(to.x, -3f, 3f), to.y, Mathf.Clamp(to.z, -3.5f, 3.5f));
                float behind = RackDistance - rackFront.GetDistanceToPoint(to);
                return behind > 0f ? to + rackFront.normal * behind : to;
            }

            Vector3 centre = (Start + Fire.Base) * 0.5f;
            centre.y = to.y;
            to = centre + Vector3.ClampMagnitude(to - centre, Leash);
            Vector3 local = rack.InverseTransformPoint(to), before = rack.InverseTransformPoint(from);
            if (Mathf.Abs(local.x) < RackHalfWidth && Mathf.Abs(local.z) < RackHalfDepth) // slide along the side of the rack the player came from
            {
                if (Mathf.Abs(before.x) < RackHalfWidth) local.z = RackHalfDepth * Mathf.Sign(before.z);
                else local.x = RackHalfWidth * Mathf.Sign(before.x);
                to = rack.TransformPoint(local);
            }
            for (int i = 0; i < 2; i++) // the second time along the wall that was hit
            {
                Vector3 step = to - from;
                Vector3 foot = from + Vector3.up * (0.4f + BodyRadius), head = from + Vector3.up * 1.6f;
                if (step.sqrMagnitude < 1e-8f || !Physics.CapsuleCast(foot, head, BodyRadius, step.normalized, out RaycastHit hit, step.magnitude + 0.03f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return to;
                Vector3 wall = new Vector3(hit.normal.x, 0f, hit.normal.z).normalized;
                to = from + Vector3.ProjectOnPlane(step, wall);
            }
            return from;
        }

        /// <summary>True when nothing solid is between the eyes and a point.</summary>
        public bool Sees(Vector3 eyes, Vector3 point)
        {
            return town == null ? Mathf.Abs(point.x) < 3.85f && Mathf.Abs(point.z) < 4.35f : !Physics.Linecast(eyes, point, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        /// <summary>True when an agent sprayed from here can get to the fire, so not through a wall or a car.</summary>
        public bool ReachesFire(Vector3 from)
        {
            Vector3 back = from - Fire.Base;
            back.y = 0f;
            return town == null || Sees(from, Fire.Base + back.normalized * 0.45f + Vector3.up * 0.1f);
        }

        public Color ColorOf(ExtinguisherType type)
        {
            int i = System.Array.IndexOf(ExtinguisherRules.AllTypes, type);
            return town != null && i < town.colours.Length ? town.colours[i] : Extinguisher.ColorOf(type);
        }

        private static void BuildRoom(Transform root)
        {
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

            var sun = new GameObject("Light").AddComponent<Light>();
            sun.transform.SetParent(root, false);
            sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            sun.type = LightType.Directional;
            sun.intensity = 0.75f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = Ui.Hex("#8C9096");
            RenderSettings.skybox = null;
        }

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
