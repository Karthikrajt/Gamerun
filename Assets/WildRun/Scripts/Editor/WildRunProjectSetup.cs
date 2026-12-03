using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
#if WILDRUN_URP
using UnityEngine.Rendering.Universal;
#endif

namespace WildRun.EditorTools
{
    /// <summary>
    /// One-click project configuration: URP pipeline asset, shader template materials (so runtime-created materials
    /// survive build stripping), Android landscape player settings and build scenes. Runs automatically once per
    /// editor session if URP is not yet assigned; also available from the "Wild Run" menu.
    /// </summary>
    [InitializeOnLoad]
    public static class WildRunProjectSetup
    {
        public const string Root = "Assets/WildRun";
        public const string SettingsFolder = Root + "/Settings";
        public const string ResourcesFolder = Root + "/Resources/WildRun";
        public const string ScenePath = Root + "/Scenes/JungleRunner.unity";
        public const string ConfigPath = Root + "/ScriptableObjects/Config/RunnerConfig.asset";
        public const string PipelinePath = SettingsFolder + "/WildRun_URP.asset";
        public const string RendererPath = SettingsFolder + "/WildRun_URP_Renderer.asset";

        private const string SessionKey = "WildRun.SetupChecked";

        static WildRunProjectSetup()
        {
            EditorApplication.delayCall += AutoConfigure;
        }

        private static void AutoConfigure()
        {
            if (SessionState.GetBool(SessionKey, false)) return;
            SessionState.SetBool(SessionKey, true);
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            bool needsPipeline = CurrentPipeline() == null;
            bool needsTemplates = !File.Exists(ResourcesFolder + "/WildRunLit.mat");
            if (needsPipeline || needsTemplates)
            {
                Debug.Log("[WildRun] First-time setup: configuring URP, materials and Android settings...");
                Configure();
            }
        }

        [MenuItem("Wild Run/Configure Project (URP + Android)", priority = 0)]
        public static void Configure()
        {
            var report = new List<string>();
            EnsureFolder(SettingsFolder);
            EnsureFolder(ResourcesFolder);

            ConfigurePipeline(report);
            CreateTemplateMaterials(report);
            EnsureConfigAsset(report);
            ConfigurePlayer(report);
            ConfigureBuildScenes(report);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[WildRun] Project configured:\n - " + string.Join("\n - ", report));
        }

        [MenuItem("Wild Run/Open Jungle Runner Scene", priority = 20)]
        public static void OpenScene()
        {
            if (!File.Exists(ScenePath)) RebuildScene();
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                EditorSceneManager.OpenScene(ScenePath);
            }
        }

        [MenuItem("Wild Run/Rebuild Jungle Runner Scene", priority = 21)]
        public static void RebuildScene()
        {
            EnsureFolder(Root + "/Scenes");
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = EnvironmentSetup.FogColor;
            RenderSettings.fogStartDistance = 45f;
            RenderSettings.fogEndDistance = 145f;
            RenderSettings.ambientMode = AmbientMode.Trilight;

            var go = new GameObject("WildRun Bootstrap");
            var bootstrap = go.AddComponent<GameBootstrap>();
            var config = AssetDatabase.LoadAssetAtPath<RunnerConfig>(ConfigPath);
            if (config != null)
            {
                var so = new SerializedObject(bootstrap);
                so.FindProperty("config").objectReferenceValue = config;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("[WildRun] Scene saved to " + ScenePath);
        }

        private static RenderPipelineAsset CurrentPipeline()
        {
#if UNITY_6000_0_OR_NEWER
            return GraphicsSettings.defaultRenderPipeline;
#else
            return GraphicsSettings.renderPipelineAsset;
#endif
        }

        private static void SetPipeline(RenderPipelineAsset asset)
        {
#if UNITY_6000_0_OR_NEWER
            GraphicsSettings.defaultRenderPipeline = asset;
#else
            GraphicsSettings.renderPipelineAsset = asset;
#endif
            // Quality levels without their own override use the default pipeline.
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                if (QualitySettings.renderPipeline != null && QualitySettings.renderPipeline != asset)
                {
                    QualitySettings.renderPipeline = asset;
                }
            }

            QualitySettings.SetQualityLevel(current, false);
        }

        private static void ConfigurePipeline(List<string> report)
        {
#if WILDRUN_URP
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (pipeline == null)
            {
                var rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(rendererData, RendererPath);
                pipeline = UniversalRenderPipelineAsset.Create(rendererData);
                // Mobile-friendly defaults; per-device Low/Medium/High profiles come in Milestone 10.
                pipeline.supportsHDR = false;
                pipeline.msaaSampleCount = 2;
                pipeline.renderScale = 1f;
                pipeline.shadowDistance = 60f;
                pipeline.shadowCascadeCount = 1;
                AssetDatabase.CreateAsset(pipeline, PipelinePath);
                report.Add("Created URP asset " + PipelinePath);
            }

            if (CurrentPipeline() != pipeline)
            {
                SetPipeline(pipeline);
                report.Add("Assigned URP asset in Graphics/Quality settings");
            }
            else
            {
                report.Add("URP already assigned");
            }
#else
            report.Add("URP package not found: using the Built-in pipeline (install com.unity.render-pipelines.universal)");
#endif
        }

        private static void CreateTemplateMaterials(List<string> report)
        {
            bool urp = CurrentPipeline() != null;
            Shader lit = Shader.Find(urp ? "Universal Render Pipeline/Lit" : "Standard");
            Shader particles = Shader.Find(urp ? "Universal Render Pipeline/Particles/Unlit" : "Legacy Shaders/Particles/Additive");
            if (lit == null || particles == null)
            {
                report.Add("WARNING: template shaders not found; materials will be created with Shader.Find at runtime");
                return;
            }

            CreateOrUpdateMaterial(ResourcesFolder + "/WildRunLit.mat", lit, null);
            CreateOrUpdateMaterial(ResourcesFolder + "/WildRunLitEmissive.mat", lit, m =>
            {
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.white);
            });
            CreateOrUpdateMaterial(ResourcesFolder + "/WildRunParticle.mat", particles, MaterialLibrary.ConfigureAdditive);
            report.Add("Template materials in " + ResourcesFolder + " use " + lit.name);
        }

        private static void CreateOrUpdateMaterial(string path, Shader shader, System.Action<Material> configure)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                configure?.Invoke(material);
                AssetDatabase.CreateAsset(material, path);
            }
            else if (material.shader != shader)
            {
                material.shader = shader;
                configure?.Invoke(material);
                EditorUtility.SetDirty(material);
            }
        }

        private static void EnsureConfigAsset(List<string> report)
        {
            if (AssetDatabase.LoadAssetAtPath<RunnerConfig>(ConfigPath) != null) return;
            EnsureFolder(Path.GetDirectoryName(ConfigPath).Replace('\\', '/'));
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<RunnerConfig>(), ConfigPath);
            report.Add("Created " + ConfigPath);
        }

        private static void ConfigurePlayer(List<string> report)
        {
            PlayerSettings.companyName = "WildRun Games";
            PlayerSettings.productName = "Wild Run";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.colorSpace = ColorSpace.Linear;

#if UNITY_2021_2_OR_NEWER
            var android = UnityEditor.Build.NamedBuildTarget.Android;
            if (PlayerSettings.GetApplicationIdentifier(android).StartsWith("com.DefaultCompany") ||
                string.IsNullOrEmpty(PlayerSettings.GetApplicationIdentifier(android)))
            {
                PlayerSettings.SetApplicationIdentifier(android, "com.wildrungames.wildrun");
            }

            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
#else
            if (PlayerSettings.GetApplicationIdentifier(BuildTargetGroup.Android).StartsWith("com.DefaultCompany"))
            {
                PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.wildrungames.wildrun");
            }

            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
#endif
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)26;
            report.Add("Player settings: landscape, Linear colour, Android IL2CPP ARM64, min API 26");
        }

        private static void ConfigureBuildScenes(List<string> report)
        {
            if (!File.Exists(ScenePath))
            {
                RebuildScene();
            }

            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == ScenePath);
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            report.Add("Build scenes: " + ScenePath + " is scene 0");
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
