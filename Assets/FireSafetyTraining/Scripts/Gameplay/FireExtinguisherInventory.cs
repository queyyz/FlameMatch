using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace FireSafetyTraining
{
    /// <summary>A six-slot hotbar that equips one extinguisher at the camera/nozzle pose.</summary>
    [DefaultExecutionOrder(-50)] // read input before SprayController (0) and ProposalTrainingSession (100)
    public sealed class FireExtinguisherInventory : MonoBehaviour
    {
        public static Camera ActiveHudCamera { get; private set; }

        /// <summary>Set by ProposalTrainingSession while a question or the result is on screen.</summary>
        public static bool InputLocked { get; set; }

        private GameObject hotbarCanvas;

        private static readonly ExtinguisherType[] SlotOrder =
        {
            ExtinguisherType.DryChemicalABC, ExtinguisherType.CarbonDioxide, ExtinguisherType.Foam,
            ExtinguisherType.CleanAgent, ExtinguisherType.Water, ExtinguisherType.WetChemical
        };
        private static readonly string[] Labels = { "RED\nABC", "GREEN\nCO2", "YELLOW\nFOAM", "WHITE\nCLEAN", "BLACK\nWATER", "BLUE\nWET" };
        private static readonly Color[] Colors = { Color.red, Color.green, Color.yellow, Color.white, Color.black, Color.blue };
        private static readonly string[] IconResources =
        {
            "Dry_Chemical_extinguisher_01 (1)_Icon", "CO2_extinguisher_01 (1)_Icon",
            "FOAM_extinguisher_01 (2)_Icon", "Clean_Agent_extinguisher_01_Icon",
            "WATER_extinguisher_01 (3)_Icon", "Wet Chemical_extinguisher_01 (2)_Icon"
        };

        private SprayController[] extinguishers = new SprayController[6];
        private Button[] slotButtons;
        private Image[] slotImages;
        private Image[] slotIcons;
        private Text[] slotTexts;
        private bool[] populatedSlots = new bool[6];
        private Camera playerCamera;
        private Transform rightHandAnchor;
        private int selectedIndex = -1;
        private bool previousVrNext;
        private bool previousVrPrevious;
        private InputAction rightPrimaryAction;
        private InputAction rightSecondaryAction;
        private InputAction leftSecondaryAction;
        private InputAction rightTriggerAction;
        private InputAction rightGripAction;
        private InputAction leftGripAction;

        private void Awake()
        {
            rightPrimaryAction = CreateButtonAction("Inventory Right A", "<XRController>{RightHand}/{PrimaryButton}");
            rightSecondaryAction = CreateButtonAction("Inventory Right B", "<XRController>{RightHand}/{SecondaryButton}");
            leftSecondaryAction = CreateButtonAction("Inventory Left Y", "<XRController>{LeftHand}/{SecondaryButton}");
            rightTriggerAction = CreateButtonAction("Extinguisher Spray Trigger", "<XRController>{RightHand}/{TriggerButton}");
            rightGripAction = CreateButtonAction("Extinguisher Refill Right Grip", "<XRController>{RightHand}/{GripButton}");
            leftGripAction = CreateButtonAction("Extinguisher Refill Left Grip", "<XRController>{LeftHand}/{GripButton}");
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        /// <summary>
        /// This component lives on the dashboard object that survives scene loads, so the hotbar must
        /// find the new scene's extinguishers and camera again (scene change or "train again").
        /// </summary>
        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single || !hasStarted)
                return;
            Rebind();
        }

        private bool hasStarted;

        private void OnEnable()
        {
            rightPrimaryAction?.Enable();
            rightSecondaryAction?.Enable();
            leftSecondaryAction?.Enable();
            rightTriggerAction?.Enable();
            rightGripAction?.Enable();
            leftGripAction?.Enable();
        }

        private void OnDisable()
        {
            rightPrimaryAction?.Disable();
            rightSecondaryAction?.Disable();
            leftSecondaryAction?.Disable();
            rightTriggerAction?.Disable();
            rightGripAction?.Disable();
            leftGripAction?.Disable();
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (ActiveHudCamera == playerCamera)
                ActiveHudCamera = null;
            rightPrimaryAction?.Dispose();
            rightSecondaryAction?.Dispose();
            leftSecondaryAction?.Dispose();
            rightTriggerAction?.Dispose();
            rightGripAction?.Dispose();
            leftGripAction?.Dispose();
        }

        private static InputAction CreateButtonAction(string name, string binding)
        {
            var action = new InputAction(name, InputActionType.Button, expectedControlType: "Button");
            action.AddBinding(binding);
            return action;
        }

        private void Start()
        {
            hasStarted = true;
            Rebind();
        }

        private void Rebind()
        {
            if (hotbarCanvas != null)
                Destroy(hotbarCanvas);
            extinguishers = new SprayController[SlotOrder.Length];
            populatedSlots = new bool[SlotOrder.Length];
            selectedIndex = -1;

            playerCamera = Camera.main;
            if (playerCamera == null)
                playerCamera = FindObjectOfType<Camera>();
            ActiveHudCamera = playerCamera;
            rightHandAnchor = FindRightHandAnchor();

            var found = FindObjectsOfType<SprayController>();
            for (int i = 0; i < SlotOrder.Length; i++)
            {
                foreach (SprayController spray in found)
                {
                    ExtinguisherTypeTag tag = spray.GetComponent<ExtinguisherTypeTag>();
                    if (tag != null && tag.Type == SlotOrder[i])
                    {
                        extinguishers[i] = spray;
                        break;
                    }
                }
            }

            BuildInventoryUi();
            if (FindNextAvailableSlot(-1) < 0)
                SetStatus("ฉากนี้ไม่มีถังดับเพลิง  ·  Tab / ปุ่ม X ซ้าย = วิธีเล่น");
            else
                SetStatus("กด 1-6 (VR: A/B) เลือกถัง  ·  Tab / ปุ่ม X ซ้าย = วิธีเล่น");
        }

        private void Update()
        {
            if (InputLocked)
            {
                if (IsSlotAvailable(selectedIndex))
                    extinguishers[selectedIndex].SetSpraying(false);
                previousVrNext = IsPressed(rightPrimaryAction);
                previousVrPrevious = IsPressed(rightSecondaryAction) || IsPressed(leftSecondaryAction);
                return;
            }

            Keyboard keyboard = Keyboard.current;
            for (int i = 0; i < SlotOrder.Length; i++)
            {
                if (keyboard != null && IsSlotKeyPressed(keyboard, i))
                    SelectSlot(i);
            }

            // Right A / B change extinguisher. Left X now opens "how to play" (TrainingInstructionSign).
            bool nextPressed = IsPressed(rightPrimaryAction);
            bool previousPressed = IsPressed(rightSecondaryAction) || IsPressed(leftSecondaryAction);
            if (nextPressed && !previousVrNext)
                SelectSlot(FindNextAvailableSlot(selectedIndex));
            if (previousPressed && !previousVrPrevious)
                SelectSlot(FindPreviousAvailableSlot(selectedIndex));

            previousVrNext = nextPressed;
            previousVrPrevious = previousPressed;

            bool triggerHeld = IsPressed(rightTriggerAction);
            bool sprayHeld = (keyboard != null && keyboard.spaceKey.isPressed) || triggerHeld;
            if (IsSlotAvailable(selectedIndex))
                extinguishers[selectedIndex].SetSpraying(sprayHeld);

            // In the proposal's training stage R and the left grip pull the pin (ProposalTrainingSession)
            // and refilling is not allowed, so the hotbar leaves those buttons alone.
            if (ProposalTrainingSession.IsRunning)
                return;

            if (keyboard != null && keyboard.rKey.wasPressedThisFrame && IsSlotAvailable(selectedIndex))
                extinguishers[selectedIndex].Refill();

            bool refillPressed = (rightGripAction != null && rightGripAction.WasPressedThisFrame()) ||
                                 (leftGripAction != null && leftGripAction.WasPressedThisFrame());
            if (refillPressed && IsSlotAvailable(selectedIndex))
            {
                extinguishers[selectedIndex].Refill();
                SetStatus($"{Labels[selectedIndex].Replace("\n", " ")} refilled");
            }
        }

        private static bool IsPressed(InputAction action)
        {
            return action != null && action.enabled && action.IsPressed();
        }

        private static bool IsSlotKeyPressed(Keyboard keyboard, int index)
        {
            switch (index)
            {
                case 0: return keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame;
                case 1: return keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame;
                case 2: return keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame;
                case 3: return keyboard.digit4Key.wasPressedThisFrame || keyboard.numpad4Key.wasPressedThisFrame;
                case 4: return keyboard.digit5Key.wasPressedThisFrame || keyboard.numpad5Key.wasPressedThisFrame;
                case 5: return keyboard.digit6Key.wasPressedThisFrame || keyboard.numpad6Key.wasPressedThisFrame;
                default: return false;
            }
        }

        private bool IsSlotAvailable(int index)
        {
            return extinguishers != null && index >= 0 && index < extinguishers.Length && extinguishers[index] != null;
        }

        private int FindNextAvailableSlot(int currentIndex)
        {
            if (extinguishers == null || extinguishers.Length == 0) return -1;
            for (int offset = 1; offset <= extinguishers.Length; offset++)
            {
                int index = (currentIndex + offset + extinguishers.Length) % extinguishers.Length;
                if (extinguishers[index] != null) return index;
            }
            return -1;
        }

        private int FindPreviousAvailableSlot(int currentIndex)
        {
            if (extinguishers == null || extinguishers.Length == 0) return -1;
            int startIndex = currentIndex < 0 ? 0 : currentIndex;
            for (int offset = 1; offset <= extinguishers.Length; offset++)
            {
                int index = (startIndex - offset + extinguishers.Length * 2) % extinguishers.Length;
                if (extinguishers[index] != null) return index;
            }
            return -1;
        }

        private void SelectSlot(int index)
        {
            // Also guards the clickable hotbar buttons while a question or result is on screen.
            if (InputLocked || index < 0 || index >= SlotOrder.Length)
                return;

            // Pressing a hotbar key puts that extinguisher's icon in the slot,
            // even when this scene does not contain a usable extinguisher object.
            populatedSlots[index] = true;
            RefreshSlotHighlights();
            if (!IsSlotAvailable(index))
            {
                SetStatus($"{Labels[index].Replace("\n", " ")} extinguisher added to hotbar, but none is available in this scene.");
                return;
            }

            if (IsSlotAvailable(selectedIndex))
            {
                extinguishers[selectedIndex].SetSpraying(false);
                extinguishers[selectedIndex].SetHeld(false);
                extinguishers[selectedIndex].gameObject.SetActive(false);
            }

            selectedIndex = index;
            SprayController selected = extinguishers[selectedIndex];
            selected.gameObject.SetActive(true);
            // A valid XR input device can also be reported by the editor simulator while
            // the XR display is not rendering. In that case attaching to the controller
            // can put the model outside the Game camera (leaving only its ground shadow).
            // Use the controller anchor only when this camera is truly rendering stereo XR.
            // Editor/desktop XR simulation can report an active device without a headset,
            // which can place the extinguisher at the simulated controller's position (often near the head).
            bool trackedRightHand = rightHandAnchor != null && XRSettings.isDeviceActive &&
                                    playerCamera != null && playerCamera.stereoEnabled;
            Transform equipAnchor = trackedRightHand ? rightHandAnchor : playerCamera != null ? playerCamera.transform : null;
            if (equipAnchor != null)
            {
                selected.transform.SetParent(equipAnchor, false);
                selected.transform.localPosition = trackedRightHand
                ? new Vector3(0.5f, -1f, .35f)
                    : new Vector3(.32f, -2f, 1.05f);
                selected.transform.localRotation = trackedRightHand
                    ? Quaternion.identity
                    : Quaternion.Euler(0f, 0f, -8f);
            }
            else
            {
                Debug.LogWarning("FireExtinguisherInventory: no XR hand or player camera found; the selected extinguisher cannot be positioned for display.", selected);
            }

            // Some extinguisher models have their renderer on a child object. Make sure
            // a disabled child renderer does not leave only the object's shadow visible.
            Renderer[] visibleParts = selected.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < visibleParts.Length; i++)
            {
                visibleParts[i].enabled = true;
                visibleParts[i].forceRenderingOff = false;
                // The equipped view model should not leave a detached-looking shadow on the ground.
                visibleParts[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            if (visibleParts.Length == 0)
                Debug.LogWarning($"FireExtinguisherInventory: {selected.name} has no Renderer in its hierarchy.", selected);
            Rigidbody body = selected.GetComponent<Rigidbody>();
            if (body != null)
            {
                body.isKinematic = true;
                body.detectCollisions = false;
            }
            // The extinguisher is now a hand-held view model. Its solid capsule
            // collider otherwise follows the controller and can overlap the XR
            // Origin's CharacterController, causing collision/grounding problems.
            Collider[] equippedColliders = selected.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < equippedColliders.Length; i++)
                equippedColliders[i].enabled = false;

            XRGrabInteractable grab = selected.GetComponent<XRGrabInteractable>();
            if (grab != null) grab.enabled = false;
            // In the proposal's training stage pulling the pin is PASS step 1, done by the trainee (R / left grip).
            bool proposal = ProposalTrainingSession.IsRunning;
            if (!proposal)
                selected.PullPin();
            selected.SetHeld(true);
            RefreshSlotHighlights();
            SetStatus(proposal
                ? $"เลือก {Labels[index].Replace("\n", " ")} | R / grip ซ้าย ดึงสลัก | Space / trigger ฉีด"
                : $"Selected {Labels[index].Replace("\n", " ")} | Trigger ขวาฉีด · Grip เติมสาร · A ถัดไป, B ก่อนหน้า · X ซ้าย วิธีเล่น");
        }

        private Transform FindRightHandAnchor()
        {
            XROrigin xrOrigin = FindObjectOfType<XROrigin>();
            if (xrOrigin == null) return null;

            Transform fallback = null;
            foreach (Transform candidate in xrOrigin.GetComponentsInChildren<Transform>(true))
            {
                string normalizedName = candidate.name.Replace(" ", string.Empty).Replace("_", string.Empty);
                if (string.Equals(normalizedName, "RightController", System.StringComparison.OrdinalIgnoreCase))
                    return candidate;
                if (fallback == null &&
                    (string.Equals(normalizedName, "RightHand", System.StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(normalizedName, "RightHandController", System.StringComparison.OrdinalIgnoreCase)))
                    fallback = candidate;
            }

            if (fallback == null)
                Debug.LogWarning("FireExtinguisherInventory: XR Origin has no Right Controller transform; using the camera grip pose.", this);
            return fallback;
        }

        private void BuildInventoryUi()
        {
            if (FindObjectOfType<EventSystem>() == null)
            {
                var eventSystem = new GameObject("InventoryEventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                DontDestroyOnLoad(eventSystem);
            }

            var canvasObject = new GameObject("ExtinguisherHotbar", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            hotbarCanvas = canvasObject;
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 100;
            Transform hudCamera = playerCamera != null ? playerCamera.transform : transform;
            canvasObject.transform.SetParent(hudCamera, false);
            canvasObject.transform.localPosition = new Vector3(0f, 0f, 1.35f);
            canvasObject.transform.localRotation = Quaternion.identity;
            canvasObject.transform.localScale = Vector3.one * .001f;
            RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
            canvasRect.sizeDelta = new Vector2(1920f, 1080f);
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            var panel = new GameObject("HotbarBackground", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(canvasObject.transform, false);
            RectTransform panelRect = panel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(.5f, 0f);
            panelRect.anchorMax = new Vector2(.5f, 0f);
            panelRect.pivot = new Vector2(.5f, 0f);
            panelRect.anchoredPosition = new Vector2(0f, 24f);
            panelRect.sizeDelta = new Vector2(690f, 158f);
            panel.GetComponent<Image>().color = new Color(.04f, .05f, .07f, .85f);
            HorizontalLayoutGroup slotLayout = panel.AddComponent<HorizontalLayoutGroup>();
            slotLayout.childAlignment = TextAnchor.MiddleCenter;
            slotLayout.spacing = 8f;
            slotLayout.padding = new RectOffset(12, 12, 8, 8);
            slotLayout.childControlWidth = false;
            slotLayout.childControlHeight = false;
            slotLayout.childForceExpandWidth = false;
            slotLayout.childForceExpandHeight = false;

            slotButtons = new Button[SlotOrder.Length];
            slotImages = new Image[SlotOrder.Length];
            slotIcons = new Image[SlotOrder.Length];
            slotTexts = new Text[SlotOrder.Length];
            for (int i = 0; i < SlotOrder.Length; i++)
            {
                int slot = i;
                var slotObject = new GameObject("Slot_" + (i + 1), typeof(RectTransform), typeof(Image), typeof(Button));
                slotObject.transform.SetParent(panel.transform, false);
                RectTransform rect = slotObject.GetComponent<RectTransform>();
                rect.sizeDelta = new Vector2(98f, 122f);
                slotImages[i] = slotObject.GetComponent<Image>();
                slotImages[i].color = new Color(.27f, .31f, .38f, 1f);
                slotButtons[i] = slotObject.GetComponent<Button>();
                // Pointer only: Space is also UI "Submit", so a selected slot would re-equip when spraying.
                slotButtons[i].navigation = new Navigation { mode = Navigation.Mode.None };
                slotButtons[i].onClick.AddListener(() =>
                {
                    SelectSlot(slot);
                    if (EventSystem.current != null)
                        EventSystem.current.SetSelectedGameObject(null);
                });

                var iconObject = new GameObject("ExtinguisherIcon", typeof(RectTransform), typeof(Image));
                iconObject.transform.SetParent(slotObject.transform, false);
                RectTransform iconRect = iconObject.GetComponent<RectTransform>();
                iconRect.anchorMin = new Vector2(.5f, 1f);
                iconRect.anchorMax = new Vector2(.5f, 1f);
                iconRect.pivot = new Vector2(.5f, 1f);
                iconRect.anchoredPosition = new Vector2(0f, -5f);
                iconRect.sizeDelta = new Vector2(72f, 78f);
                slotIcons[i] = iconObject.GetComponent<Image>();
                slotIcons[i].sprite = LoadHotbarIcon(i);
                slotIcons[i].preserveAspect = true;
                slotIcons[i].raycastTarget = false;
                slotIcons[i].gameObject.SetActive(false);
                if (slotIcons[i].sprite == null)
                    Debug.LogError($"Missing hotbar icon at Resources/HotbarIcons/{IconResources[i]}.png", this);

                var label = new GameObject("Label", typeof(RectTransform), typeof(Text));
                label.transform.SetParent(slotObject.transform, false);
                RectTransform labelRect = label.GetComponent<RectTransform>();
                labelRect.anchorMin = new Vector2(0f, 0f);
                labelRect.anchorMax = new Vector2(1f, 0f);
                labelRect.pivot = new Vector2(.5f, 0f);
                labelRect.anchoredPosition = new Vector2(0f, 3f);
                labelRect.sizeDelta = new Vector2(0f, 35f);
                slotTexts[i] = label.GetComponent<Text>();
                slotTexts[i].font = TrainingUiKit.ThaiFont();
                slotTexts[i].fontSize = 13;
                slotTexts[i].fontStyle = FontStyle.Bold;
                slotTexts[i].alignment = TextAnchor.MiddleCenter;
                slotTexts[i].text = $"[{i + 1}]";
                slotTexts[i].color = Color.white;
                slotTexts[i].raycastTarget = false;
            }
            RefreshSlotHighlights();
        }

        private Sprite LoadHotbarIcon(int index)
        {
            string resourcePath = "HotbarIcons/" + IconResources[index];
            Sprite sprite = Resources.Load<Sprite>(resourcePath);
            if (sprite != null) return sprite;

            // Some Unity import states expose the PNG as a texture instead of a sprite.
            // Create a sprite at runtime so the UI still shows the icon immediately.
            Texture2D texture = Resources.Load<Texture2D>(resourcePath);
            if (texture == null) return null;

            return Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(.5f, .5f), 100f);
        }

        private void RefreshSlotHighlights()
        {
            if (slotButtons == null) return;
            for (int i = 0; i < slotButtons.Length; i++)
            {
                if (slotButtons[i] != null) slotButtons[i].interactable = true;
                if (slotImages[i] != null) slotImages[i].color = i == selectedIndex
                    ? new Color(.12f, .42f, .72f, 1f)
                    : new Color(.27f, .31f, .38f, 1f);
                bool showItem = populatedSlots[i];
                if (slotIcons[i] != null)
                {
                    slotIcons[i].gameObject.SetActive(showItem);
                    slotIcons[i].color = Color.white;
                }
                if (slotTexts[i] != null)
                {
                    slotTexts[i].gameObject.SetActive(true);
                    slotTexts[i].text = showItem ? $"[{i + 1}]\n{Labels[i]}" : $"[{i + 1}]";
                }
                if (slotImages[i] != null) slotImages[i].rectTransform.sizeDelta = new Vector2(98f, i == selectedIndex ? 130f : 122f);
            }
        }

        private void SetStatus(string message)
        {
            TrainingScoreboard.SetStatus(message);
        }
    }
}
