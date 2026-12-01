using UnityEngine;

namespace AntiBacteria.Clay
{
    /// <summary>True in the clay scenes, so the pixel look (RedesignSkin, PixelCursor) stays out of them.</summary>
    public static class ClayMode
    {
        public static bool IsClayScene => UnityEngine.SceneManagement.SceneManager.GetActiveScene().name.StartsWith("Clay");

        private const string PrefKey = "AB_ClayLook";
        /// <summary>The switch for the clay look of the whole game (AntiBacteria > Clay > Use Clay Look). Off = the pixel look.</summary>
        public static bool Enabled
        {
            get => PlayerPrefs.GetInt(PrefKey, 1) != 0;
            set { PlayerPrefs.SetInt(PrefKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }
        /// <summary>The whole game is drawn in clay this session (ClaySkin), so the pixel RedesignSkin stays off.</summary>
        public static bool WholeGame => Enabled && ClayLibrary.Load() != null;
        /// <summary>The tilted clay camera is showing the game right now (there is an arena).</summary>
        public static bool ViewActive => ClaySkin.Instance != null && ClaySkin.Instance.ViewActive;
    }

    /// <summary>
    /// A stop-motion puppet. An animation is a list of whole meshes swapped at 12 frames a second,
    /// the way clay films swap one sculpt for the next. Hits squash it and flash it white.
    /// </summary>
    public class ClayPuppet : MonoBehaviour
    {
        public const float StopMotionFps = 12f;
        public float Scale = 1f;
        /// <summary>Stretch per axis on top of Scale (bosses are pressed flatter).</summary>
        public Vector3 Shape = Vector3.one;

        private MeshFilter filter;
        private MeshRenderer rend;
        private MaterialPropertyBlock block;
        private Mesh[] clip;
        private float fps = StopMotionFps, clock, flash, squash, squashVel, grow = 1f;
        private int lastFrame = -1;
        private Color tint = Color.white;
        private bool dirty = true;
        private static readonly int FlashId = Shader.PropertyToID("_Flash");
        private static readonly int TintId = Shader.PropertyToID("_Tint");

        public static ClayPuppet Create(string name, Material material, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var p = go.AddComponent<ClayPuppet>();
            p.filter = go.AddComponent<MeshFilter>();
            p.rend = go.AddComponent<MeshRenderer>();
            p.rend.sharedMaterial = material;
            p.block = new MaterialPropertyBlock();
            return p;
        }

        /// <summary>Loop these frames. Calling it again with the same frames keeps the animation running.</summary>
        public void Play(Mesh[] frames, float framesPerSecond = StopMotionFps)
        {
            fps = framesPerSecond;
            if (clip == frames) return;
            clip = frames; clock = 0f; lastFrame = -1;
        }

        public void Hit(float strength = 1f) { flash = 1f; squashVel -= 7f * strength; }
        public void Pop(float strength = 1f) { squashVel += 7f * strength; }
        /// <summary>Springs up out of the floor.</summary>
        public void Appear() { grow = 0f; }
        public void SetTint(Color c) { tint = c; dirty = true; }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (clip != null && clip.Length > 0)
            {
                clock += dt;
                int f = (int)(clock * fps) % clip.Length;
                if (f != lastFrame) { filter.sharedMesh = clip[f]; lastFrame = f; }
            }
            squashVel += (-squash * 200f - squashVel * 15f) * dt;
            squash = Mathf.Clamp(squash + squashVel * dt, -0.6f, 0.6f);
            grow = Mathf.Min(1f, grow + dt * 4.5f);
            float g = grow >= 1f ? 1f : Mathf.Max(0.02f, 1f + 2.70158f * Mathf.Pow(grow - 1f, 3f) + 1.70158f * Mathf.Pow(grow - 1f, 2f));
            transform.localScale = Vector3.Scale(new Vector3(1f - squash * 0.5f, 1f + squash, 1f - squash * 0.5f), Shape) * (Scale * g);
            if (flash > 0f || dirty)
            {
                flash = Mathf.Max(0f, flash - dt * 9f);
                block.SetFloat(FlashId, flash * flash);
                block.SetColor(TintId, tint);
                rend.SetPropertyBlock(block);
                dirty = false;
            }
        }
    }
}
