using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AntiBacteria.Clay.EditorTools
{
    /// <summary>Builds Assets/_Project/Clay/ClayTest.unity: the clay test room with its own 3D renderer, lights and post.</summary>
    public static class ClayTestSceneBuilder
    {
        private const string Root = "Assets/_Project/Clay/";
        public const string ScenePath = Root + "ClayTest.unity";

        [MenuItem("AntiBacteria/Clay/Build Test Room")]
        public static void Build()
        {
            int renderer = EnsureRenderer();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var shader = Shader.Find("AntiBacteria/Clay");
            var clay = Mat("Clay", shader, 0f, 0.3f, 9f);
            var floor = Mat("ClayFloor", shader, 1f, 0.5f, 1.6f);
            var glow = Mat("ClayGlow", shader, 0f, 0f, 9f); glow.SetFloat("_Glow", 3f);

            var camGo = new GameObject("Clay Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.006f, 0.009f, 0.02f); cam.allowHDR = true; cam.orthographic = true;
            camGo.AddComponent<AudioListener>();
            var data = cam.GetUniversalAdditionalCameraData();
            data.SetRenderer(renderer); data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; data.renderShadows = true;

            var key = new GameObject("Key light").AddComponent<Light>();
            key.type = LightType.Directional; key.color = new Color(1f, 0.93f, 0.84f); key.intensity = 0.85f; key.shadows = LightShadows.Soft; key.shadowStrength = 0.85f;
            key.transform.rotation = Quaternion.LookRotation(new Vector3(0.72f, -0.64f, 0.27f));
            var lamp = new GameObject("Lamp").AddComponent<Light>();
            lamp.type = LightType.Spot; lamp.color = new Color(0.55f, 0.72f, 1f); lamp.intensity = 330f; lamp.range = 45f; lamp.spotAngle = 92f; lamp.innerSpotAngle = 28f; lamp.shadows = LightShadows.None;
            lamp.transform.SetPositionAndRotation(new Vector3(0f, 17f, 1.5f), Quaternion.LookRotation(Vector3.down, Vector3.forward));

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.085f, 0.13f, 0.3f);
            RenderSettings.ambientEquatorColor = new Color(0.045f, 0.07f, 0.17f);
            RenderSettings.ambientGroundColor = new Color(0.025f, 0.035f, 0.085f);
            RenderSettings.fog = false; RenderSettings.skybox = null;

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.DeleteAsset(Root + "ClayPost.asset");
            AssetDatabase.CreateAsset(profile, Root + "ClayPost.asset");
            var tone = Add<Tonemapping>(profile); tone.mode.value = TonemappingMode.Neutral;
            var bloom = Add<Bloom>(profile); bloom.threshold.value = 0.95f; bloom.intensity.value = 1.5f; bloom.scatter.value = 0.75f;
            var vig = Add<Vignette>(profile); vig.intensity.value = 0.3f; vig.smoothness.value = 0.5f;
            var grain = Add<FilmGrain>(profile); grain.intensity.value = 0.18f; grain.response.value = 0.6f;
            var grade = Add<ColorAdjustments>(profile); grade.postExposure.value = 0f; grade.contrast.value = 10f; grade.saturation.value = 12f;
            var ca = Add<ChromaticAberration>(profile); ca.intensity.value = 0f;
            EditorUtility.SetDirty(profile);
            var vol = new GameObject("Post").AddComponent<Volume>(); vol.isGlobal = true; vol.sharedProfile = profile;

            var rewired = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/RewiredInputManager.prefab");
            if (rewired != null) PrefabUtility.InstantiatePrefab(rewired);

            var game = new GameObject("Clay Test Game").AddComponent<ClayTestGame>();
            game.clay = clay; game.floorMat = floor; game.glowMat = glow; game.cam = cam; game.lamp = lamp;
            game.heroIdle = Frames("hero_idle", 2); game.heroRun = Frames("hero_run", 4); game.heroShoot = Frames("hero_shoot", 2); game.heroRunGun = Frames("hero_rungun", 4);
            game.corosia = Frames("corosia", 4); game.rednoise = Frames("rednoise", 4); game.loctopus = Frames("loctopus", 4);

            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("[Clay] Test room built: " + ScenePath + " (renderer index " + renderer + ")");
        }

        private static T Add<T>(VolumeProfile profile) where T : VolumeComponent
        {
            var c = profile.Add<T>(true);
            c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(c, profile);
            return c;
        }

        private static Mesh[] Frames(string name, int count)
        {
            var frames = new Mesh[count];
            for (int i = 0; i < count; i++)
            {
                frames[i] = AssetDatabase.LoadAssetAtPath<Mesh>(Root + "Meshes/" + name + "_" + i + ".claymesh");
                if (frames[i] == null) Debug.LogError("[Clay] Missing mesh " + name + "_" + i);
            }
            return frames;
        }

        private static Material Mat(string name, Shader shader, float grid, float bump, float bumpScale)
        {
            string path = Root + "Materials/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            m.shader = shader;
            m.SetColor("_Tint", Color.white); m.SetFloat("_FloorGrid", grid); m.SetFloat("_Bump", bump); m.SetFloat("_BumpScale", bumpScale); m.SetFloat("_Faceted", 0f);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>The pixel game uses URP's 2D renderer. Clay needs the 3D one: add it to the pipeline's renderer list (once) and return its index.</summary>
        private static int EnsureRenderer()
        {
            var urp = GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
            if (urp == null) urp = QualitySettings.renderPipeline as UniversalRenderPipelineAsset;
            const string path = Root + "ClayRenderer.asset";
            var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(path);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<UniversalRendererData>();
                data.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(AssetDatabase.GUIDToAssetPath("41439944d30ece34e96484bdb6645b55"));
                AssetDatabase.CreateAsset(data, path);
            }
            var so = new SerializedObject(urp);
            var list = so.FindProperty("m_RendererDataList");
            int index = -1;
            for (int i = 0; i < list.arraySize; i++) if (list.GetArrayElementAtIndex(i).objectReferenceValue == data) index = i;
            if (index < 0) { index = list.arraySize; list.arraySize++; list.GetArrayElementAtIndex(index).objectReferenceValue = data; }
            Set(so, "m_SoftShadowsSupported", true); Set(so, "m_MainLightShadowsSupported", true);
            SetInt(so, "m_AdditionalLightsPerObjectLimit", 8); SetInt(so, "m_MainLightShadowmapResolution", 4096); SetInt(so, "m_ShadowCascadeCount", 1);
            var sd = so.FindProperty("m_ShadowDistance"); if (sd != null) sd.floatValue = 90f;
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(urp);
            AssetDatabase.SaveAssets();
            return index;
        }

        private static void Set(SerializedObject so, string name, bool v) { var p = so.FindProperty(name); if (p != null) p.boolValue = v; }
        private static void SetInt(SerializedObject so, string name, int v) { var p = so.FindProperty(name); if (p != null) p.intValue = v; }
    }
}
