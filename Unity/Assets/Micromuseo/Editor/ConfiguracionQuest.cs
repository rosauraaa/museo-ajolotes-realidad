using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Management;

namespace Micromuseo.EditorMuseo
{
    /// <summary>
    /// Deja el proyecto listo para Meta Quest 2 como aplicación Android autónoma:
    /// Android + IL2CPP + ARM64, OpenXR con Meta Quest Support y Oculus Touch Controller Profile.
    /// </summary>
    public static class ConfiguracionQuest
    {
        const string IdMetaQuest = "com.unity.openxr.feature.metaquest";
        const string IdTouch = "com.unity.openxr.feature.input.oculustouch";
        const string RutaApk = "Builds/MicromuseoAjolote.apk";

        [MenuItem("Micromuseo/1. Configurar proyecto para Quest")]
        public static void ConfigurarProyecto()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

            var android = NamedBuildTarget.Android;
            PlayerSettings.companyName = "AntonioGC";
            PlayerSettings.productName = "Micromuseo del Ajolote";
            PlayerSettings.bundleVersion = "1.0";
            PlayerSettings.SetApplicationIdentifier(android, "com.antoniogc.micromuseoajolote");
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel32;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLES3 });
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;

            // El XR Interaction Toolkit lee los controles con el Input System nuevo (1 = solo Input System)
            var ajustesJugador = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            var manejo = ajustesJugador.FindProperty("activeInputHandler");
            if (manejo != null && manejo.intValue != 1)
            {
                manejo.intValue = 1;
                ajustesJugador.ApplyModifiedPropertiesWithoutUndo();
                Debug.LogWarning("[Micromuseo] Se activó el Input System; reinicia Unity antes de compilar.");
            }

            ActivarOpenXR(BuildTargetGroup.Android);
            ActivarOpenXR(BuildTargetGroup.Standalone); // para probar en el editor con Quest Link o el simulador

            AssetDatabase.SaveAssets();
            Debug.Log("[Micromuseo] Proyecto configurado para Meta Quest 2 (Android + OpenXR).");
        }

        static void ActivarOpenXR(BuildTargetGroup grupo)
        {
            EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out XRGeneralSettingsPerBuildTarget porPlataforma);
            if (porPlataforma == null)
            {
                Directory.CreateDirectory("Assets/XR");
                porPlataforma = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                AssetDatabase.CreateAsset(porPlataforma, "Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
                EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, porPlataforma, true);
            }
            if (!porPlataforma.HasSettingsForBuildTarget(grupo))
                porPlataforma.CreateDefaultSettingsForBuildTarget(grupo);
            if (!porPlataforma.HasManagerSettingsForBuildTarget(grupo))
                porPlataforma.CreateDefaultManagerSettingsForBuildTarget(grupo);

            var ajustes = porPlataforma.SettingsForBuildTarget(grupo);
            ajustes.InitManagerOnStart = true;
            XRPackageMetadataStore.AssignLoader(ajustes.AssignedSettings, "UnityEngine.XR.OpenXR.OpenXRLoader", grupo);

            FeatureHelpers.RefreshFeatures(grupo);
            foreach (var id in new[] { IdTouch, grupo == BuildTargetGroup.Android ? IdMetaQuest : null }.Where(i => i != null))
            {
                var f = FeatureHelpers.GetFeatureWithIdForBuildTarget(grupo, id);
                if (f == null) { Debug.LogWarning($"[Micromuseo] No encontré la función OpenXR {id} para {grupo}"); continue; }
                f.enabled = true;
                EditorUtility.SetDirty(f);
            }
            EditorUtility.SetDirty(porPlataforma);
        }

        [MenuItem("Micromuseo/3. Generar APK")]
        public static void GenerarApk()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(RutaApk));
            var opciones = new BuildPlayerOptions
            {
                scenes = new[] { ConstructorMicromuseo.RutaEscena },
                locationPathName = RutaApk,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None
            };
            var reporte = BuildPipeline.BuildPlayer(opciones);
            var r = reporte.summary;
            Debug.Log($"[Micromuseo] APK: {r.result}, {r.totalSize / 1048576f:F1} MB, {r.totalErrors} errores → {RutaApk}");
            if (Application.isBatchMode && r.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        /// <summary>Todo de una vez desde la línea de comandos (-executeMethod).</summary>
        public static void TodoDesdeConsola()
        {
            ConfigurarProyecto();
            ConstructorMicromuseo.ConstruirEscena();
            GenerarApk();
        }
    }
}
