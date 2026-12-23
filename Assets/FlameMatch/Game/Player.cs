using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR;

namespace FlameMatch
{
    /// <summary>The player: mouse and keyboard on a computer, head and hands in a headset.</summary>
    public sealed class Player : MonoBehaviour
    {
        private const float EyeHeight = 1.65f;
        private const float WalkSpeed = 2.4f;
        private const float MouseDegrees = 0.09f;
        private const float SafeDistance = 1.5f;
        private const float RackDistance = 0.7f;

        private Controls controls;
        private Transform rightHand;
        private LineRenderer ray;
        private float pitch;
        private bool turned;
        private bool floorSet;

        public Camera Head { get; private set; }
        /// <summary>Where the extinguisher is held.</summary>
        public Transform Grip { get; private set; }

        public static Player Create(Transform parent, Controls controls)
        {
            var go = new GameObject("Player");
            go.transform.SetParent(parent, false);
            var p = go.AddComponent<Player>();
            p.controls = controls;
            var head = new GameObject("Head") { tag = "MainCamera" };
            head.transform.SetParent(go.transform, false);
            head.transform.localPosition = Vector3.up * EyeHeight;
            p.Head = head.AddComponent<Camera>();
            p.Head.nearClipPlane = 0.05f;
            p.Head.fieldOfView = 65f;
            head.AddComponent<AudioListener>();
            p.rightHand = new GameObject("RightHand").transform;
            p.rightHand.SetParent(go.transform, false);

            if (Controls.Headset)
            {
                Track(head, "<XRHMD>/centerEyePosition", "<XRHMD>/centerEyeRotation");
                Track(p.rightHand.gameObject, "<XRController>{RightHand}/pointerPosition", "<XRController>{RightHand}/pointerRotation");
                p.Grip = p.rightHand;
                p.ray = p.rightHand.gameObject.AddComponent<LineRenderer>();
                p.ray.sharedMaterial = Shapes.Solid(Ui.Ember);
                p.ray.startWidth = p.ray.endWidth = 0.006f;
            }
            else
            {
                p.Grip = new GameObject("Grip").transform;
                p.Grip.SetParent(head.transform, false);
                p.Grip.localPosition = new Vector3(0.42f, -0.27f, 0.9f);
            }
            return p;
        }

        private static void Track(GameObject go, string position, string rotation)
        {
            var driver = go.AddComponent<TrackedPoseDriver>();
            driver.positionInput = new InputActionProperty(new InputAction("Position", InputActionType.Value, position, expectedControlType: "Vector3"));
            driver.rotationInput = new InputActionProperty(new InputAction("Rotation", InputActionType.Value, rotation, expectedControlType: "Quaternion"));
        }

        public Ray Aim => Controls.Headset
            ? new Ray(rightHand.position, rightHand.forward)
            : new Ray(Head.transform.position, Head.transform.forward);

        public void PlaceAt(Vector3 position)
        {
            transform.SetPositionAndRotation(position, Quaternion.identity);
            pitch = 8f;
            if (!Controls.Headset) Head.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        public void ShowRay(float length)
        {
            if (ray == null) return;
            ray.enabled = length > 0f;
            ray.SetPosition(0, Aim.origin);
            ray.SetPosition(1, Aim.GetPoint(length));
        }

        private void Update()
        {
            if (Controls.Headset && !floorSet) SetFloor();
        }

        private void SetFloor()
        {
            var systems = new List<XRInputSubsystem>();
            SubsystemManager.GetSubsystems(systems);
            foreach (XRInputSubsystem s in systems) floorSet |= s.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor);
        }

        /// <summary>Walks and looks around. The room is a box with a rack in it, and nobody gets closer to the fire than is safe.</summary>
        public void Walk(float dt, Bounds room, Plane rackFront, Vector3 fire)
        {
            if (Controls.Headset)
            {
                float turn = controls.Turn.ReadValue<Vector2>().x;
                if (Mathf.Abs(turn) < 0.4f) turned = false;
                else if (!turned)
                {
                    turned = true;
                    transform.RotateAround(Head.transform.position, Vector3.up, turn > 0f ? 45f : -45f);
                }
            }
            else
            {
                Vector2 look = controls.Look.ReadValue<Vector2>() * MouseDegrees;
                transform.Rotate(0f, look.x, 0f);
                pitch = Mathf.Clamp(pitch - look.y, -70f, 70f);
                Head.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            }

            Vector2 input = Vector2.ClampMagnitude(controls.Move.ReadValue<Vector2>(), 1f);
            Vector3 forward = Vector3.ProjectOnPlane(Head.transform.forward, Vector3.up).normalized;
            Vector3 step = (forward * input.y + Vector3.Cross(Vector3.up, forward) * input.x) * (WalkSpeed * dt);
            if (step == Vector3.zero) return;

            Vector3 from = Flat(Head.transform.position);
            Vector3 to = from + step;
            to = new Vector3(Mathf.Clamp(to.x, room.min.x, room.max.x), 0f, Mathf.Clamp(to.z, room.min.z, room.max.z));
            float behind = RackDistance - rackFront.GetDistanceToPoint(to);
            if (behind > 0f) to += rackFront.normal * behind;
            Vector3 away = to - Flat(fire);
            if (away.magnitude < SafeDistance) to = Flat(fire) + away.normalized * SafeDistance;
            transform.position += to - from;
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
