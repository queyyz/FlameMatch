using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;
using UnityEngine.XR.OpenXR.Features.Interactions;
using UnityEngine.XR.OpenXR.Features.MetaQuestSupport;

namespace FlameMatch.EditorTools
{
    /// <summary>
    /// Makes every generated asset of the project again: render pipeline, the two base materials, the scene and
    /// the player settings. They are in the repository already; run this only to repair or change them.
    /// </summary>
    public static class ProjectSetup
    {
        private const string Folder = "Assets/FlameMatch/Settings";
        private const string ScenePath = "Assets/FlameMatch/FlameMatch.unity";

        [MenuItem("FlameMatch/Rebuild project assets")]
        public static void Rebuild()
        {
            Directory.CreateDirectory(Folder);
            Directory.CreateDirectory("Assets/Resources");
            AssetDatabase.Refresh();

            var renderer = Asset<UniversalRendererData>(Folder + "/Renderer.asset", () => ScriptableObject.CreateInstance<UniversalRendererData>());
            var pipeline = Asset<UniversalRenderPipelineAsset>(Folder + "/Pipeline.asset", () => UniversalRenderPipelineAsset.Create(renderer));
            pipeline.msaaSampleCount = 4;
            pipeline.supportsHDR = false;
            pipeline.shadowDistance = 12f;
            EditorUtility.SetDirty(pipeline);
            GraphicsSettings.defaultRenderPipeline = pipeline;
            QualitySettings.renderPipeline = null; // every quality level uses the default above

            var solid = Asset<Material>("Assets/Resources/Solid.mat", () => new Material(Shader.Find("Universal Render Pipeline/Lit")));
            solid.SetFloat("_Smoothness", 0.15f);
            Asset<Material>("Assets/Resources/Particle.mat", () => new Material(Shader.Find("Sprites/Default")));

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("FlameMatch").AddComponent<FlameMatchGame>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            PlayerSettings.productName = "FlameMatch";
            PlayerSettings.companyName = "queyyz";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "io.github.queyyz.flamematch");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });
            var player = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            player.FindProperty("activeInputHandler").intValue = 1; // Input System only
            player.ApplyModifiedPropertiesWithoutUndo();

            UseOpenXR(BuildTargetGroup.Standalone);
            UseOpenXR(BuildTargetGroup.Android);
            AssetDatabase.SaveAssets();
            Debug.Log("FlameMatch: project assets rebuilt.");
        }

        private static T Asset<T>(string path, System.Func<T> make) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = make();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static void UseOpenXR(BuildTargetGroup group)
        {
            if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out XRGeneralSettingsPerBuildTarget all))
            {
                Directory.CreateDirectory("Assets/XR");
                all = Asset<XRGeneralSettingsPerBuildTarget>("Assets/XR/XRGeneralSettingsPerBuildTarget.asset", () => ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>());
                EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, all, true);
            }
            if (!all.HasManagerSettingsForBuildTarget(group)) all.CreateDefaultManagerSettingsForBuildTarget(group);
            XRManagerSettings manager = all.ManagerSettingsForBuildTarget(group);
            if (!XRPackageMetadataStore.AssignLoader(manager, typeof(OpenXRLoader).FullName, group)) Debug.LogError("OpenXR loader was not assigned for " + group);

            UnityEditor.XR.OpenXR.Features.FeatureHelpers.RefreshFeatures(group);
            OpenXRSettings settings = OpenXRSettings.GetSettingsForBuildTargetGroup(group);
            foreach (OpenXRFeature feature in settings.GetFeatures<OpenXRFeature>())
                if (feature is OculusTouchControllerProfile || (feature is MetaQuestFeature && group == BuildTargetGroup.Android))
                {
                    feature.enabled = true;
                    EditorUtility.SetDirty(feature);
                }
            EditorUtility.SetDirty(settings);
        }
    }
}
