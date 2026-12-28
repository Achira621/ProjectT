using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GridLegacy.Editor
{
    /// <summary>
    /// One-click Unity Editor wizard to generate the LightCycle prefab,
    /// build the multi-level GridArena scene, configure URP Bloom, and wire GameManager.
    /// </summary>
    public static class GridSceneSetupWizard
    {
        [MenuItem("GRID // LEGACY/Create Playable Grid Scene")]
        public static void CreatePlayableScene()
        {
            EnsureFolder("Assets/Prefabs");
            EnsureFolder("Assets/Scenes");

            // 1. Create or load LightCycle Prefab
            GameObject cycleTemp = new GameObject("LightCycle");
            cycleTemp.AddComponent<LightCycleVisuals>();
            cycleTemp.AddComponent<LightRibbonGenerator>();
            cycleTemp.AddComponent<DerezVFXController>();
            cycleTemp.AddComponent<LightCycleAI>();
            cycleTemp.AddComponent<AudioSource>();
            cycleTemp.AddComponent<LightCycleAudio>();
            var cycleController = cycleTemp.AddComponent<LightCycleController>();

            string prefabPath = "Assets/Prefabs/LightCycle.prefab";
            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(cycleTemp, prefabPath);
            Object.DestroyImmediate(cycleTemp);

            // 2. Create fresh Scene
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Ambient & Fog for TRON: Legacy obsidian atmosphere
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.05f, 0.08f, 0.12f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.02f, 0.03f, 0.06f);
            RenderSettings.fogDensity = 0.0045f;

            // 3. Directional Light
            GameObject lightGo = new GameObject("Grid_KeyLight");
            Light dirLight = lightGo.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.intensity = 0.9f;
            dirLight.color = new Color(0.75f, 0.9f, 1f);
            lightGo.transform.rotation = Quaternion.Euler(50f, -35f, 0f);

            // 4. Main Camera + URP Post Processing
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.02f, 0.03f, 0.05f);
            cam.farClipPlane = 600f;
            camGo.AddComponent<AudioListener>();
            var camController = camGo.AddComponent<ArenaCameraController>();

            var urpCamData = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCamData.renderPostProcessing = true;

            // 5. Global Volume with HDR Bloom
            GameObject volGo = new GameObject("GlobalPostProcessVolume");
            Volume vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, "Assets/Scenes/GridVolumeProfile.asset");

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.9f);
            bloom.intensity.Override(1.35f);
            bloom.scatter.Override(0.68f);

            var tonemapping = profile.Add<Tonemapping>(true);
            tonemapping.mode.Override(TonemappingMode.ACES);
            vol.sharedProfile = profile;

            // 6. Arena
            GameObject arenaGo = new GameObject("GridArena");
            var arenaBuilder = arenaGo.AddComponent<GridArenaBuilder>();
            arenaBuilder.BuildArena();

            // 7. GameManager, CollisionManager, HUD
            GameObject gmGo = new GameObject("GameManager");
            gmGo.AddComponent<RibbonCollisionManager>();
            gmGo.AddComponent<GridHUDController>();
            var gm = gmGo.AddComponent<GameManager>();

            SerializedObject so = new SerializedObject(gm);
            so.FindProperty("cyclePrefab").objectReferenceValue = savedPrefab.GetComponent<LightCycleController>();
            so.FindProperty("cameraController").objectReferenceValue = camController;
            so.ApplyModifiedPropertiesWithoutUndo();

            string scenePath = "Assets/Scenes/GridArena.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            AssetDatabase.SaveAssets();

            Debug.Log("[GRID // LEGACY] Playable GridArena scene & LightCycle prefab created! Press Play to ride.");
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string[] parts = path.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }
    }
}
