using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PizzaHustle.EditorTools
{
    /// <summary>Writes the template materials and the scene, then builds. The kitchen itself is made at run time.</summary>
    public static class Build
    {
        const string Root = "Assets/PizzaHustle";
        const string ScenePath = Root + "/Kitchen.unity";

        public static void Setup()
        {
            Directory.CreateDirectory(Root + "/Materials");
            PlayerSettings.productName = "Pizza Hustle";
            PlayerSettings.companyName = "Pizza Hustle";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.runInBackground = true;
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Icons/appicon.png");
            if (icon) PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);

            var mobile = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/Mobile_RPAsset.asset");
            foreach (var name in new[] { "Mobile_RPAsset", "PC_RPAsset" })
            {
                var rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>($"Assets/Settings/{name}.asset");
                rp.msaaSampleCount = 4;
                rp.renderScale = 1f;
                rp.shadowDistance = 3.5f;
                rp.supportsHDR = true;
                rp.maxAdditionalLightsCount = 6;
                var s = new SerializedObject(rp);
                s.FindProperty("m_AdditionalLightsRenderingMode").intValue = 1;      // per pixel
                s.FindProperty("m_MainLightShadowsSupported").boolValue = true;
                s.FindProperty("m_SoftShadowsSupported").boolValue = true;
                s.ApplyModifiedPropertiesWithoutUndo();
                // the renderer with ambient occlusion, so things sit on their surfaces
                var renderers = new SerializedObject(rp);
                renderers.FindProperty("m_RendererDataList").GetArrayElementAtIndex(0).objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<ScriptableRendererData>("Assets/Settings/PC_Renderer.asset");
                renderers.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(rp);
            }
            GraphicsSettings.defaultRenderPipeline = mobile;
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i);
                QualitySettings.renderPipeline = mobile;
            }

            var white = Texture2D.whiteTexture;
            var lit = Template("Lit", m => { });
            var mapped = Template("LitMapped", m => { m.SetTexture("_BumpMap", Texture2D.normalTexture); m.EnableKeyword("_NORMALMAP"); });
            var gloss = Template("LitGloss", m =>
            {
                m.SetTexture("_BumpMap", Texture2D.normalTexture);
                m.EnableKeyword("_NORMALMAP");
                m.SetFloat("_SmoothnessTextureChannel", 1f);
                m.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
            });
            var photo = Template("LitPhoto", m =>
            {
                m.SetTexture("_BumpMap", Texture2D.normalTexture);
                m.SetTexture("_MetallicGlossMap", Texture2D.grayTexture);
                m.EnableKeyword("_NORMALMAP");
                m.EnableKeyword("_METALLICSPECGLOSSMAP");
            });
            var glass = Template("Glass", m =>
            {
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetFloat("_SrcBlend", (float)BlendMode.One);
                m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
                m.renderQueue = (int)RenderQueue.Transparent;
                m.SetShaderPassEnabled("ShadowCaster", false);
            });
            var glow = Template("LitGlow", m =>
            {
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                m.SetColor("_EmissionColor", Color.white);
            });

            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(Root + "/Materials/Look.asset");
            if (!profile)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, Root + "/Materials/Look.asset");
                var tone = profile.Add<Tonemapping>(true); tone.mode.value = TonemappingMode.Neutral;
                var vig = profile.Add<Vignette>(true); vig.intensity.value = 0.3f; vig.smoothness.value = 0.55f;
                var bloom = profile.Add<Bloom>(true); bloom.intensity.value = 0.45f; bloom.threshold.value = 1.1f; bloom.scatter.value = 0.6f;
                foreach (var c in profile.components) AssetDatabase.AddObjectToAsset(c, profile);
                EditorUtility.SetDirty(profile);
            }
            AssetDatabase.SaveAssets();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var app = new GameObject("Pizza Hustle").AddComponent<App>();
            app.lit = lit; app.photo = photo; app.glass = glass; app.mapped = mapped; app.gloss = gloss; app.glow = glow; app.profile = profile;
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
        }

        static Material Template(string name, System.Action<Material> set)
        {
            var path = $"{Root}/Materials/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            set(m);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>The build to play.</summary>
        public static void Windows() => Make("../Builds/Windows/PizzaHustle.exe", BuildOptions.None);

        /// <summary>Adds the developer test mode and the self-test.</summary>
        public static void WindowsDev() => Make("../Builds/WindowsDev/PizzaHustle.exe", BuildOptions.Development);

        /// <summary>The self-test without the development watermark, only for taking store pictures.</summary>
        public static void WindowsShots() => Make("../Builds/Shots/PizzaHustle.exe", BuildOptions.None, "PH_SHOTS");

        /// <summary>The Xcode project a Mac compiles for TestFlight. No developer mode in it.</summary>
        public static void IOS()
        {
            Setup();
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.iOS, "com.pizzahustle.career");
            PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK;
            PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneOnly;     // no iPad listing or screenshots yet
            PlayerSettings.bundleVersion = "1.0";
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "../Builds/iOS",
                target = BuildTarget.iOS
            });
            Debug.Log($"PHBUILD {report.summary.result} errors={report.summary.totalErrors}");
            EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        static void Make(string path, BuildOptions options, params string[] defines)
        {
            Setup();
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = path,
                options = options,
                extraScriptingDefines = defines,
                target = BuildTarget.StandaloneWindows64
            });
            Debug.Log($"PHBUILD {report.summary.result} errors={report.summary.totalErrors}");
            EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
