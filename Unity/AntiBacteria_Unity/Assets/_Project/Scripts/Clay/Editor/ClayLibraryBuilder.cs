using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AntiBacteria.Clay.EditorTools
{
    /// <summary>Collects the baked clay models into Resources/ClayLibrary: "name_3.claymesh" is frame 3 of animation "name".</summary>
    public static class ClayLibraryBuilder
    {
        private const string Root = "Assets/_Project/Clay/";
        private const string MeshDir = "Assets/_Project/Clay/Meshes";
        private const string Out = "Assets/_Project/Resources/ClayLibrary.asset";

        [MenuItem("AntiBacteria/Clay/Rebuild Library")]
        public static string Build()
        {
            var lib = AssetDatabase.LoadAssetAtPath<ClayLibrary>(Out);
            if (lib == null)
            {
                lib = ScriptableObject.CreateInstance<ClayLibrary>();
                AssetDatabase.CreateAsset(lib, Out);
            }
            lib.clay = AssetDatabase.LoadAssetAtPath<Material>(Root + "Materials/Clay.mat");
            lib.floor = AssetDatabase.LoadAssetAtPath<Material>(Root + "Materials/ClayFloor.mat");
            lib.glow = AssetDatabase.LoadAssetAtPath<Material>(Root + "Materials/ClayGlow.mat");
            lib.post = AssetDatabase.LoadAssetAtPath<VolumeProfile>(Root + "ClayPost.asset");
            lib.logo = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "UI/ClayLogo.png");

            var urp = GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
            if (urp == null) urp = QualitySettings.renderPipeline as UniversalRenderPipelineAsset;
            var data = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(Root + "ClayRenderer.asset");
            if (urp != null && data != null)
            {
                SerializedProperty list = new SerializedObject(urp).FindProperty("m_RendererDataList");
                for (int i = 0; i < list.arraySize; i++)
                    if (list.GetArrayElementAtIndex(i).objectReferenceValue == data) lib.rendererIndex = i;
            }

            var groups = new SortedDictionary<string, SortedDictionary<int, Mesh>>();
            foreach (string guid in AssetDatabase.FindAssets("t:Mesh", new[] { MeshDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".claymesh")) continue;
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (mesh == null) continue;
                string n = Path.GetFileNameWithoutExtension(path);
                string clip = n; int frame = 0;
                int us = n.LastIndexOf('_');
                if (us > 0 && int.TryParse(n.Substring(us + 1), out int f)) { clip = n.Substring(0, us); frame = f; }
                if (!groups.TryGetValue(clip, out SortedDictionary<int, Mesh> g)) groups[clip] = g = new SortedDictionary<int, Mesh>();
                g[frame] = mesh;
            }
            lib.clips = new List<ClayLibrary.Clip>();
            int tris = 0;
            foreach (KeyValuePair<string, SortedDictionary<int, Mesh>> kv in groups)
            {
                var frames = new List<Mesh>(kv.Value.Values);
                lib.clips.Add(new ClayLibrary.Clip { name = kv.Key, frames = frames.ToArray() });
                tris += frames[0].triangles.Length / 3;
            }
            string fonts = BuildFonts(lib);
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssets();
            return fonts + " | " + lib.clips.Count + " clips, renderer " + lib.rendererIndex + ", first-frame triangles in all clips " + tris;
        }

        // ------------------------------------------------------------------ fonts

        private static readonly string[,] FontSet =
        {
            { "Assets/Fonts/m6x11cyrillic.ttf", "Assets/_Project/Fonts/m6x11_Pixel.asset" },
            { "Assets/Fonts/Fallback/m6x11_extras.ttf", "Assets/_Project/Fonts/m6x11_Extras.asset" },
            { "Assets/Fonts/Fallback/AB_Pixel_JA.ttf", "Assets/_Project/Fonts/AB_Pixel_JA.asset" },
            { "Assets/Fonts/Fallback/AB_Pixel_KO.ttf", "Assets/_Project/Fonts/AB_Pixel_KO.asset" },
            { "Assets/Fonts/Fallback/AB_Pixel_SC.ttf", "Assets/_Project/Fonts/AB_Pixel_SC.asset" },
            { "Assets/Fonts/Fallback/AB_Pixel_TC.ttf", "Assets/_Project/Fonts/AB_Pixel_TC.asset" },
            { "Assets/Fonts/Fallback/AB_Pixel_KA.ttf", "Assets/_Project/Fonts/AB_Pixel_KA.asset" },
        };

        /// <summary>
        /// The moulded twin of every pixel font: the same font file and the same characters, stored as distance
        /// fields so the corners come out round, with a bevel and a soft shadow (letters pressed from clay).
        /// </summary>
        private static string BuildFonts(ClayLibrary lib)
        {
            const string dir = Root + "Fonts";
            if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/_Project/Clay", "Fonts");
            var made = new List<TMPro.TMP_FontAsset>();
            TMPro.TMP_FontAsset pixel = null;
            var log = new System.Text.StringBuilder();
            for (int i = 0; i < FontSet.GetLength(0); i++)
            {
                var font = AssetDatabase.LoadAssetAtPath<Font>(FontSet[i, 0]);
                var src = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>(FontSet[i, 1]);
                if (font == null || src == null) { log.Append("missing " + FontSet[i, 1] + " "); continue; }
                if (i == 0) pixel = src;
                string name = Path.GetFileNameWithoutExtension(FontSet[i, 1]) + "_Clay";
                string path = dir + "/" + name + ".asset";
                var fa = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>(path);
                if (fa == null)
                {
                    fa = TMPro.TMP_FontAsset.CreateFontAsset(font, 64, 8, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 2048, 2048,
                        TMPro.AtlasPopulationMode.Dynamic, true);
                    fa.name = name;
                    AssetDatabase.CreateAsset(fa, path);
                    fa.atlasTexture.name = name + " Atlas";
                    AssetDatabase.AddObjectToAsset(fa.atlasTexture, fa);
                    fa.material.name = name + " Material";
                    AssetDatabase.AddObjectToAsset(fa.material, fa);
                }
                else
                {
                    fa.atlasPopulationMode = TMPro.AtlasPopulationMode.Dynamic;
                    fa.ClearFontAssetData(true);
                }
                var codes = new List<uint>();
                foreach (TMPro.TMP_Character c in src.characterTable) codes.Add(c.unicode);
                fa.TryAddCharacters(codes.ToArray(), out uint[] missing);
                if (i == 0)
                {
                    // the pixel font draws a few characters with another character's glyph: same aliases here
                    System.Reflection.MethodInfo alias = System.Type.GetType("AntiBacteria.EditorTools.FontSetup, Assembly-CSharp-Editor")?.GetMethod("AddAliases", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
                    if (alias != null) alias.Invoke(null, new object[] { fa, new System.Text.StringBuilder() });
                }
                fa.atlasPopulationMode = TMPro.AtlasPopulationMode.Static;
                Style(fa.material);
                EditorUtility.SetDirty(fa.material);
                foreach (Texture2D tex in fa.atlasTextures) if (tex != null) EditorUtility.SetDirty(tex);
                EditorUtility.SetDirty(fa);
                made.Add(fa);
                log.Append(name + ":" + fa.characterTable.Count + (missing != null && missing.Length > 0 ? "(-" + missing.Length + ")" : "") + " ");
            }
            if (made.Count == 0 || pixel == null) return "fonts: none " + log;
            made[0].fallbackFontAssetTable = made.GetRange(1, made.Count - 1);
            EditorUtility.SetDirty(made[0]);
            lib.uiFont = made[0];
            lib.uiFontSource = pixel;
            return "fonts " + log;
        }

        /// <summary>Soft, puffy letters: thickened so the pixel corners round off, lit from the top left, with a shadow under them.</summary>
        private static void Style(Material m)
        {
            Shader full = Shader.Find("TextMeshPro/Distance Field");
            if (full != null) m.shader = full;
            m.SetFloat("_FaceDilate", 0.18f);
            m.SetFloat("_OutlineSoftness", 0.04f);
            m.SetFloat("_OutlineWidth", 0f);
            m.EnableKeyword("UNDERLAY_ON");
            m.SetColor("_UnderlayColor", new Color(0.01f, 0.012f, 0.04f, 0.78f));
            m.SetFloat("_UnderlayOffsetX", 0.55f);
            m.SetFloat("_UnderlayOffsetY", -0.75f);
            m.SetFloat("_UnderlayDilate", 0.25f);
            m.SetFloat("_UnderlaySoftness", 0.3f);
            m.EnableKeyword("BEVEL_ON");
            m.SetFloat("_ShaderFlags", 0f);
            m.SetFloat("_Bevel", 0.42f);
            m.SetFloat("_BevelOffset", 0f);
            m.SetFloat("_BevelWidth", 0.32f);
            m.SetFloat("_BevelClamp", 0.2f);
            m.SetFloat("_BevelRoundness", 0.85f);
            m.SetFloat("_LightAngle", 2.6f);
            m.SetColor("_SpecularColor", new Color(1f, 0.97f, 0.9f, 1f));
            m.SetFloat("_SpecularPower", 1.4f);
            m.SetFloat("_Reflectivity", 9f);
            m.SetFloat("_Diffuse", 0.45f);
            m.SetFloat("_Ambient", 0.62f);
        }

        private const string ToggleMenu = "AntiBacteria/Clay/Use Clay Look";

        [MenuItem(ToggleMenu)]
        private static void Toggle() { ClayMode.Enabled = !ClayMode.Enabled; }

        [MenuItem(ToggleMenu, true)]
        private static bool ToggleValidate() { Menu.SetChecked(ToggleMenu, ClayMode.Enabled); return !Application.isPlaying; }
    }
}
