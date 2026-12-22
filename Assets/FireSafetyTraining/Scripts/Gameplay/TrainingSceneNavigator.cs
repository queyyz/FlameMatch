using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR;

namespace FireSafetyTraining
{
    /// <summary>Advance Garage → Lab → Farm → House with Enter or a VR primary button.</summary>
    public sealed class TrainingSceneNavigator : MonoBehaviour
    {
        private static readonly string[] SceneOrder = { "Garage", "Lab", "Farm", "House" };
        private bool previousVrAdvance;

        private void Start()
        {
            if (SceneManager.GetActiveScene().name == SceneOrder[0])
                TrainingScoreboard.ResetScore();
        }

        private void Update()
        {
            bool vrAdvance = ReadThumbstickClick(XRNode.LeftHand);
            bool advance = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) ||
                           (vrAdvance && !previousVrAdvance);
            previousVrAdvance = vrAdvance;
            // Never leave the scene by accident while reading "how to play".
            if (advance && !TrainingInstructionSign.IsOpen) Advance();
        }

        private static bool ReadThumbstickClick(XRNode node)
        {
            InputDevice device = InputDevices.GetDeviceAtXRNode(node);
            return device.isValid && device.TryGetFeatureValue(CommonUsages.primary2DAxisClick, out bool pressed) && pressed;
        }

        private static void Advance()
        {
            string current = SceneManager.GetActiveScene().name;
            int index = System.Array.IndexOf(SceneOrder, current);
            if (index < 0) return;
            if (index + 1 < SceneOrder.Length)
                SceneManager.LoadScene(SceneOrder[index + 1]);
            else
            {
                TrainingScoreboard.ResetScore();
                SceneManager.LoadScene(SceneOrder[0]);
            }
        }

        private GUIStyle boxStyle;

        private void OnGUI()
        {
            int index = System.Array.IndexOf(SceneOrder, SceneManager.GetActiveScene().name);
            if (index < 0) return;
            string footer = index == SceneOrder.Length - 1 ? "ฉากสุดท้าย — กด Enter / กดจอยซ้าย เพื่อเริ่มใหม่" :
                "กด Enter / กดจอยซ้าย เพื่อไปฉากถัดไป";
            if (boxStyle == null)
                boxStyle = new GUIStyle(GUI.skin.box) { font = TrainingUiKit.ThaiFont(), fontSize = 16, alignment = TextAnchor.MiddleCenter };
            GUI.Box(new Rect(16, Screen.height - 58, 520, 38), $"ฉาก {index + 1}/4: {SceneOrder[index]}  |  {footer}", boxStyle);
        }
    }
}
