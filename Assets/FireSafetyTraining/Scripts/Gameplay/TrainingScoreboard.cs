using UnityEngine;
using UnityEngine.UI;

namespace FireSafetyTraining
{
    [DisallowMultipleComponent]
    public sealed class TrainingScoreboard : MonoBehaviour
    {
        private static TrainingScoreboard instance;
        public static int TotalScore { get; private set; }
        private string lastResult = "ดับไฟด้วยการฉีดสารดับเพลิงให้โดนเป้าหมาย";
        private Text dashboardText;
        private Transform dashboardCanvasTransform;
        private Camera playerCamera;

        private void Awake()
        {
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this;
            DontDestroyOnLoad(gameObject);
            CreateDashboard();
        }

        /// <summary>Records a FireTarget result, creating the dashboard if a scene has none.</summary>
        public static void RecordTargetScore(FireTarget target, int points, ExtinguisherType extinguisher, FireType fire)
        {
            RecordFireScore(target != null ? target.name : "Fire", points, extinguisher, fire);
        }

        /// <summary>Records a extinguished legacy fire that has no FireTarget component.</summary>
        public static void RecordFireScore(string targetName, int points, ExtinguisherType extinguisher, FireType fire)
        {
            if (instance == null)
            {
                var dashboard = new GameObject("FireTrainingDashboard");
                instance = dashboard.AddComponent<TrainingScoreboard>();
            }

            instance.OnTargetScored(targetName, points, extinguisher, fire);
        }

        public static void ResetScore()
        {
            TotalScore = 0;
            if (instance != null)
            {
                instance.lastResult = "Ready — spray a fire target with an extinguisher";
                instance.RefreshDashboard();
            }
        }

        public static void SetStatus(string message)
        {
            if (instance == null) return;
            instance.lastResult = message;
            instance.RefreshDashboard();
        }

        private void OnTargetScored(string targetName, int points, ExtinguisherType extinguisher, FireType fire)
        {
            TotalScore += points;
            lastResult = $"{targetName}: {GetColorName(extinguisher)} {extinguisher} / {fire}  +{points}";
            RefreshDashboard();
        }

        private void CreateDashboard()
        {
            var canvasObject = new GameObject("DashboardCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasObject.transform.SetParent(transform, false);
            dashboardCanvasTransform = canvasObject.transform;
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 100;
            canvasObject.transform.localScale = Vector3.one * .001f;
            RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
            canvasRect.sizeDelta = new Vector2(1920f, 1080f);
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            var panel = new GameObject("ScorePanel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(canvasObject.transform, false);
            RectTransform panelRect = panel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(.5f, 1f);
            panelRect.anchorMax = new Vector2(.5f, 1f);
            panelRect.pivot = new Vector2(.5f, 1f);
            panelRect.anchoredPosition = new Vector2(0f, -24f);
            panelRect.sizeDelta = new Vector2(610f, 110f);
            panel.GetComponent<Image>().color = new Color(0.04f, 0.06f, 0.08f, 0.82f);

            var textObject = new GameObject("DashboardText", typeof(RectTransform), typeof(Text));
            textObject.transform.SetParent(panel.transform, false);
            RectTransform textRect = textObject.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(18f, 10f);
            textRect.offsetMax = new Vector2(-18f, -10f);
            dashboardText = textObject.GetComponent<Text>();
            // Status lines are Thai: use the shipped Thai font so they also read on Quest.
            dashboardText.font = TrainingUiKit.ThaiFont();
            dashboardText.fontSize = 28;
            dashboardText.color = Color.white;
            dashboardText.alignment = TextAnchor.MiddleLeft;
            dashboardText.horizontalOverflow = HorizontalWrapMode.Wrap;
            RefreshDashboard();
        }

        private void LateUpdate()
        {
            if (playerCamera == null || !playerCamera.isActiveAndEnabled)
            {
                playerCamera = FireExtinguisherInventory.ActiveHudCamera;
                if (playerCamera == null || !playerCamera.isActiveAndEnabled)
                    playerCamera = Camera.main;
                if (playerCamera == null)
                    playerCamera = FindObjectOfType<Camera>();
            }

            if (playerCamera == null)
                return;

            if (dashboardCanvasTransform == null)
                CreateDashboard();

            Transform cameraTransform = playerCamera.transform;
            // Parent the score canvas to the exact camera used by the hotbar.
            // Matching its local pose keeps both HUD elements together while looking.
            if (dashboardCanvasTransform.parent != cameraTransform)
                dashboardCanvasTransform.SetParent(cameraTransform, false);
            dashboardCanvasTransform.localPosition = new Vector3(0f, 0f, 1.35f);
            dashboardCanvasTransform.localRotation = Quaternion.identity;
            dashboardCanvasTransform.localScale = Vector3.one * .001f;
        }

        private void RefreshDashboard()
        {
            if (dashboardText == null)
                return;
            // The proposal's training stage scores with RULE-07 at the end, so the old running
            // points would only confuse the trainee there.
            dashboardText.text = ProposalTrainingSession.IsRunning
                ? $"FIRE TRAINING (RULE-07)\n{lastResult}"
                : $"FIRE TRAINING  |  SCORE: {TotalScore}\n{lastResult}";
        }

        private static string GetColorName(ExtinguisherType type)
        {
            switch (type)
            {
                case ExtinguisherType.DryChemicalABC: return "Red";
                case ExtinguisherType.CarbonDioxide: return "Green";
                case ExtinguisherType.Foam: return "Yellow";
                case ExtinguisherType.CleanAgent: return "White";
                case ExtinguisherType.Water: return "Black";
                case ExtinguisherType.WetChemical: return "Blue";
                default: return "Unknown";
            }
        }
    }
}
