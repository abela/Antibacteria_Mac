using System.IO;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering;

namespace AntiBacteria.Clay.EditorTools
{
    /// <summary>
    /// Reads the baked clay models (Steam/KeyArt3D/tools/bake_all.py writes them): one animation frame per file.
    /// Layout: "CLAY", vertex count, index count, positions, normals, colours (rgb = sqrt albedo, a = occlusion), uv (glow, sheen), indices.
    /// </summary>
    [ScriptedImporter(1, "claymesh")]
    public class ClayMeshImporter : ScriptedImporter
    {
        public override void OnImportAsset(AssetImportContext ctx)
        {
            using (var br = new BinaryReader(new MemoryStream(File.ReadAllBytes(ctx.assetPath))))
            {
                if (br.ReadByte() != 'C' || br.ReadByte() != 'L' || br.ReadByte() != 'A' || br.ReadByte() != 'Y')
                {
                    ctx.LogImportError("Not a clay mesh: " + ctx.assetPath);
                    return;
                }
                int vc = br.ReadInt32(), ic = br.ReadInt32();
                var pos = new Vector3[vc]; var nrm = new Vector3[vc]; var col = new Color32[vc]; var uv = new Vector2[vc]; var idx = new int[ic];
                for (int i = 0; i < vc; i++) pos[i] = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
                for (int i = 0; i < vc; i++) nrm[i] = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
                for (int i = 0; i < vc; i++) col[i] = new Color32(br.ReadByte(), br.ReadByte(), br.ReadByte(), br.ReadByte());
                for (int i = 0; i < vc; i++) uv[i] = new Vector2(br.ReadSingle(), br.ReadSingle());
                for (int i = 0; i < ic; i++) idx[i] = (int)br.ReadUInt32();
                var mesh = new Mesh { name = Path.GetFileNameWithoutExtension(ctx.assetPath) };
                mesh.indexFormat = vc > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
                mesh.vertices = pos; mesh.normals = nrm; mesh.colors32 = col; mesh.uv = uv; mesh.triangles = idx;
                mesh.RecalculateBounds();
                ctx.AddObjectToAsset("mesh", mesh);
                ctx.SetMainObject(mesh);
            }
        }
    }
}
