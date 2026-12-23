using FlameMatch.Rules;
using UnityEngine;

namespace FlameMatch
{
    /// <summary>One extinguisher: its model, its pin and its spray. Whether it may spray is decided by the rules.</summary>
    public sealed class Extinguisher : MonoBehaviour
    {
        private Transform nozzle;
        private GameObject pin;
        private ParticleSystem spray;
        private AudioSource hiss;
        private Vector3 homePosition;
        private Transform home;

        public ExtinguisherType Type { get; private set; }

        public static Color ColorOf(ExtinguisherType type)
        {
            switch (type)
            {
                case ExtinguisherType.Water: return Ui.Hex("#2F80C9");
                case ExtinguisherType.Foam: return Ui.Hex("#D9A441");
                case ExtinguisherType.DryChemicalABC: return Ui.Hex("#3F6FB5");
                case ExtinguisherType.CO2: return Ui.Hex("#2B2B2B");
                case ExtinguisherType.CleanAgent: return Ui.Hex("#3C9D6B");
                default: return Ui.Hex("#B8912F");
            }
        }

        public static Extinguisher Create(ExtinguisherType type, Transform rack, Vector3 position, GameObject model)
        {
            var go = new GameObject("Extinguisher " + type);
            go.transform.SetParent(rack, false);
            go.transform.localPosition = position;
            var e = go.AddComponent<Extinguisher>();
            e.Type = type;
            e.home = rack;
            e.homePosition = position;
            e.Build(model);
            return e;
        }

        private void Build(GameObject model)
        {
            Color red = Ui.Hex("#C62828"), dark = Ui.Hex("#26282B");
            Transform t = transform;
            bool thin = Type == ExtinguisherType.CO2;
            float width = thin ? 0.14f : 0.18f;
            if (model != null)
            {
                BuildFrom(model);
                BuildSpray(false);
                return;
            }
            Shapes.Cylinder(t, new Vector3(0f, -0.2f, 0f), width, 0.42f, red);
            Shapes.Ball(t, new Vector3(0f, 0.01f, 0f), new Vector3(width, 0.1f, width), red);
            Shapes.Cylinder(t, new Vector3(0f, -0.2f, 0f), width + 0.006f, 0.17f, ColorOf(Type));
            Shapes.Cylinder(t, new Vector3(0f, 0.08f, 0f), 0.05f, 0.07f, dark);
            Shapes.Box(t, new Vector3(0f, 0.13f, -0.05f), new Vector3(0.03f, 0.02f, 0.17f), dark);
            Shapes.Box(t, new Vector3(0f, 0.1f, -0.06f), new Vector3(0.03f, 0.015f, 0.15f), dark);
            pin = Shapes.Cylinder(t, new Vector3(0.035f, 0.115f, 0f), 0.05f, 0.01f, Ui.Hex("#F2C230"));
            pin.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            nozzle = new GameObject("Nozzle").transform;
            nozzle.SetParent(t, false);
            nozzle.localPosition = new Vector3(0f, 0.09f, 0.1f);
            GameObject horn = Shapes.Cylinder(nozzle, Vector3.zero, thin ? 0.07f : 0.035f, 0.17f, dark);
            horn.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Shapes.Sign(t, ExtinguisherRules.ShortLabel(Type).Replace(' ', '\n'), new Vector3(0f, -0.2f, -width * 0.5f - 0.008f), Vector3.forward, 0.05f, Color.white);
            BuildSpray(true);
        }

        /// <summary>Uses a model of an extinguisher: only its looks, scaled to 0.56 m and standing on the rack.</summary>
        private void BuildFrom(GameObject model)
        {
            var body = new GameObject("Model").transform;
            body.SetParent(transform, false);
            foreach (MeshFilter part in model.GetComponentsInChildren<MeshFilter>(true))
            {
                if (part.GetComponent<MeshRenderer>() == null) continue;
                var copy = new GameObject(part.name, typeof(MeshFilter), typeof(MeshRenderer)).transform;
                copy.SetParent(body, false);
                copy.localPosition = model.transform.InverseTransformPoint(part.transform.position);
                copy.localRotation = Quaternion.Inverse(model.transform.rotation) * part.transform.rotation;
                copy.localScale = part.transform.lossyScale;
                copy.GetComponent<MeshFilter>().sharedMesh = part.sharedMesh;
                copy.GetComponent<MeshRenderer>().sharedMaterials = part.GetComponent<MeshRenderer>().sharedMaterials;
            }
            Bounds size = Measure(body);
            if (size.size.y > 0f) body.localScale = Vector3.one * (0.56f / size.size.y);
            size = Measure(body);
            body.position += transform.position + Vector3.up * -0.41f - new Vector3(size.center.x, size.min.y, size.center.z);

            pin = new GameObject("Pin");
            pin.transform.SetParent(transform, false);
            Shapes.Ball(pin.transform, new Vector3(0.05f, 0.09f, 0f), Vector3.one * 0.035f, Ui.Hex("#F2C230"));
            nozzle = new GameObject("Nozzle").transform;
            nozzle.SetParent(transform, false);
            nozzle.localPosition = new Vector3(0f, 0.09f, 0.08f);
            Shapes.Sign(transform, ExtinguisherRules.ShortLabel(Type).Replace(' ', '\n'), new Vector3(0f, -0.22f, -size.extents.z - 0.01f), Vector3.forward, 0.045f, Color.white);
        }

        private static Bounds Measure(Transform body)
        {
            var all = new Bounds(body.position, Vector3.zero);
            bool first = true;
            foreach (Renderer r in body.GetComponentsInChildren<Renderer>())
            {
                if (first) all = r.bounds; else all.Encapsulate(r.bounds);
                first = false;
            }
            return all;
        }

        private void BuildSpray(bool generated)
        {
            Color agent = Agent(Type);
            bool stream = Type == ExtinguisherType.Water || Type == ExtinguisherType.WetChemical;
            spray = Shapes.Particles(nozzle, "Spray", agent, Color.Lerp(agent, Color.white, 0.4f), 0.55f, 8f, stream ? 0.14f : 0.42f, new Vector3(0.03f, 0.03f, 0.01f));
            spray.transform.localPosition = new Vector3(0f, 0f, generated ? 0.1f : 0.02f);
            ParticleSystem.ShapeModule cone = spray.shape;
            cone.shapeType = ParticleSystemShapeType.Cone;
            cone.angle = stream ? 2f : 6f;
            cone.radius = 0.015f;
            cone.scale = Vector3.one;
            ParticleSystem.SizeOverLifetimeModule grow = spray.sizeOverLifetime;
            grow.enabled = true;
            grow.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.25f, 1f, 1.4f));
            hiss = Shapes.Noise(nozzle, 1.8f);
        }

        private static Color Agent(ExtinguisherType type)
        {
            switch (type)
            {
                case ExtinguisherType.Water: return Ui.Hex("#9CD3F5", 0.75f);
                case ExtinguisherType.Foam: return Ui.Hex("#FFF6DD", 0.9f);
                case ExtinguisherType.DryChemicalABC: return Ui.Hex("#F3E9A8", 0.6f);
                case ExtinguisherType.WetChemical: return Ui.Hex("#D8F0C4", 0.75f);
                default: return Ui.Hex("#EAF4FA", 0.5f);
            }
        }

        public void Hold(Transform grip)
        {
            transform.SetParent(grip, false);
            transform.localPosition = Controls.Headset ? new Vector3(0f, -0.1f, 0f) : Vector3.zero;
            transform.localRotation = Quaternion.identity;
        }

        public void PutBack()
        {
            Spray(false);
            transform.SetParent(home, false);
            transform.localPosition = homePosition;
            transform.localRotation = Quaternion.identity;
            nozzle.localRotation = Quaternion.identity;
        }

        public void ShowPin(bool inPlace) => pin.SetActive(inPlace);

        public void PointAt(Vector3 target) => nozzle.rotation = Quaternion.LookRotation(target - nozzle.position);

        public void Spray(bool on)
        {
            ParticleSystem.EmissionModule emission = spray.emission;
            emission.rateOverTime = on ? 130f : 0f;
            hiss.volume = on ? 0.5f : 0f;
        }
    }
}
