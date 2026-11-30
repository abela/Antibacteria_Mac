using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AntiBacteria.Redesign.EditorTools
{
    /// <summary>
    /// Redesign art import: everything under Assets/_Project/Redesign/Art is pixel art at 16 PPU, point
    /// filtered, uncompressed, with the pivots from redesign_meta.json (creature feet line up across frames).
    /// </summary>
    public class RedesignArtImporter : AssetPostprocessor
    {
        public const string ArtRoot = "Assets/_Project/Redesign/Art/";
        private static Dictionary<string, Vector2> pivots;

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ArtRoot)) return;
            var importer = (TextureImporter)assetImporter;
            string rel = assetPath.Substring(ArtRoot.Length);
            rel = rel.Substring(0, rel.Length - Path.GetExtension(rel).Length);
            bool tiled = rel.StartsWith("Fx/scanline") || rel.StartsWith("Fx/specks");

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 16f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = tiled ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteExtrude = 0;
            if (Pivots().TryGetValue(rel, out Vector2 pivot))
            {
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = pivot;
            }
            else settings.spriteAlignment = (int)SpriteAlignment.Center;
            importer.SetTextureSettings(settings);
        }

        private static Dictionary<string, Vector2> Pivots()
        {
            if (pivots != null) return pivots;
            pivots = new Dictionary<string, Vector2>();
            string path = ArtRoot + "redesign_meta.json";
            if (!File.Exists(path)) return pivots;
            string json = File.ReadAllText(path);
            foreach (Match m in Regex.Matches(json, "\"([^\"]+)\"\\s*:\\s*\\[\\s*([-0-9.eE]+)\\s*,\\s*([-0-9.eE]+)\\s*\\]"))
                pivots[m.Groups[1].Value] = new Vector2(
                    float.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture),
                    float.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture));
            return pivots;
        }

        public static void ForgetPivots() => pivots = null;
    }

    public static class RedesignEditor
    {
        public const string AssetPath = "Assets/_Project/Resources/RedesignArt.asset"; // loaded at startup by RedesignSkin
        
        [MenuItem("AntiBacteria/Redesign/Rebuild Art Asset")]
        public static RedesignArt RebuildArt()
        {
            RedesignArtImporter.ForgetPivots();
            AssetDatabase.ImportAsset(RedesignArtImporter.ArtRoot.TrimEnd('/'), ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);

            var art = AssetDatabase.LoadAssetAtPath<RedesignArt>(AssetPath);
            if (art == null)
            {
                art = ScriptableObject.CreateInstance<RedesignArt>();
                AssetDatabase.CreateAsset(art, AssetPath);
            }

            string root = RedesignArtImporter.ArtRoot;
            art.shaded.Clear();
            art.shadedGlow.Clear();
            foreach (string guid in AssetDatabase.FindAssets("t:Sprite", new[] { root + "Sprites" }))
            {
                var s = AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(guid));
                if (s == null) continue;
                if (s.name.EndsWith("_glow")) art.shadedGlow.Add(s); else art.shaded.Add(s);
            }

            // creatures: "creatures": { "player_cell": "hero", ... } in redesign_meta.json
            art.creatures.Clear();
            string json = File.ReadAllText(root + "redesign_meta.json");
            Match block = Regex.Match(json, "\"creatures\"\\s*:\\s*\\{([^}]*)\\}");
            foreach (Match m in Regex.Matches(block.Groups[1].Value, "\"([^\"]+)\"\\s*:\\s*\"([^\"]+)\""))
            {
                var c = new RedesignArt.Creature { source = m.Groups[1].Value, key = m.Groups[2].Value };
                var frames = new List<Sprite>();
                var glow = new List<Sprite>();
                for (int i = 0; i < 8; i++)
                {
                    var f = AssetDatabase.LoadAssetAtPath<Sprite>($"{root}Creatures/{c.key}_{i}.png");
                    if (f == null) break;
                    frames.Add(f);
                    glow.Add(AssetDatabase.LoadAssetAtPath<Sprite>($"{root}Creatures/{c.key}_{i}_glow.png"));
                }
                c.frames = frames.ToArray();
                c.glow = glow.ToArray();
                art.creatures.Add(c);
            }

            art.shadow = AssetDatabase.LoadAssetAtPath<Sprite>(root + "Fx/shadow.png");
            art.scanline = AssetDatabase.LoadAssetAtPath<Texture2D>(root + "Fx/scanline.png");
            art.specks = AssetDatabase.LoadAssetAtPath<Texture2D>(root + "Fx/specks.png");
            art.lit = FindMaterial("Sprite-Lit-Default");
            art.unlit = FindMaterial("Sprite-Unlit-Default");

            Match gi = Regex.Match(json, "\"glowIntensity\"\\s*:\\s*([0-9.]+)");
            if (gi.Success) art.glowIntensity = float.Parse(gi.Groups[1].Value, CultureInfo.InvariantCulture);

            EditorUtility.SetDirty(art);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Redesign] Art asset: {art.shaded.Count} sprites, {art.shadedGlow.Count} glows, {art.creatures.Count} creatures, lit={art.lit != null}, unlit={art.unlit != null}");
            return art;
        }

        private static Material FindMaterial(string name)
        {
            foreach (string guid in AssetDatabase.FindAssets(name + " t:Material"))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(p) == name) return AssetDatabase.LoadAssetAtPath<Material>(p);
            }
            return null;
        }
    }
}
