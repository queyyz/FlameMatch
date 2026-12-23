using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

namespace FlameMatch
{
    /// <summary>Every key, mouse button and controller button of the game in one place.</summary>
    public sealed class Controls : System.IDisposable
    {
        private readonly InputActionMap map = new InputActionMap("FlameMatch");

        public readonly InputAction Move, Turn, Look, Point, Click, Spray, Pin, Help, Pause, Leave, Again, Next, Previous, Grab;
        public readonly InputAction[] Slots = new InputAction[6];

        public Controls()
        {
            Headset = XRSettings.isDeviceActive;
            Move = map.AddAction("Move", InputActionType.Value, "<XRController>{LeftHand}/{Primary2DAxis}");
            Move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s").With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            Turn = map.AddAction("Turn", InputActionType.Value, "<XRController>{RightHand}/{Primary2DAxis}");
            Look = map.AddAction("Look", InputActionType.PassThrough, "<Mouse>/delta");
            Look.expectedControlType = "Vector2";
            Point = map.AddAction("Point", InputActionType.PassThrough, "<Mouse>/position");
            Point.expectedControlType = "Vector2";
            Click = Button("Click", "<Mouse>/leftButton", "<XRController>{RightHand}/{TriggerButton}");
            Spray = Button("Spray", "<Mouse>/leftButton", "<Keyboard>/space", "<XRController>{RightHand}/{TriggerButton}");
            Grab = Button("Grab", "<Keyboard>/e", "<XRController>{RightHand}/{GripButton}");
            Pin = Button("Pin", "<Keyboard>/r", "<XRController>{LeftHand}/{GripButton}");
            Next = Button("Next", "<Mouse>/scroll/down", "<XRController>{RightHand}/{PrimaryButton}");
            Previous = Button("Previous", "<Mouse>/scroll/up", "<XRController>{RightHand}/{SecondaryButton}");
            Help = Button("Help", "<Keyboard>/tab", "<XRController>{LeftHand}/{PrimaryButton}");
            Leave = Button("Leave", "<Keyboard>/x", "<XRController>{LeftHand}/{SecondaryButton}");
            Pause = Button("Pause", "<Keyboard>/escape", "<Keyboard>/p", "<XRController>{LeftHand}/{MenuButton}");
            Again = Button("Again", "<Keyboard>/enter", "<XRController>{RightHand}/{PrimaryButton}");
            for (int i = 0; i < Slots.Length; i++) Slots[i] = Button("Slot" + (i + 1), "<Keyboard>/" + (i + 1));
            map.Enable();
        }

        /// <summary>True when the game was started in a headset. Decided once, so player, pages and input always agree.</summary>
        public static bool Headset { get; private set; }

        /// <summary>The name of a control on the device in use.</summary>
        public static string Name(string desktop, string headset) => Headset ? headset : desktop;

        private InputAction Button(string name, params string[] bindings)
        {
            InputAction action = map.AddAction(name, InputActionType.Button);
            foreach (string b in bindings) action.AddBinding(b);
            return action;
        }

        public void Dispose()
        {
            map.Disable();
            map.Dispose();
        }
    }
}
