using AntiBacteria.Gameplay.Player;
using UnityEngine;

namespace AntiBacteria.Redesign
{
    /// <summary>Shared bits for the redesign's stand-in renderers.</summary>
    internal static class RedesignUtil
    {
        private static readonly int FlashId = Shader.PropertyToID("_Flash");
        private static MaterialPropertyBlock block;

        /// <summary>True while SpriteFlash has the original renderer drawn in its hit-flash colour.</summary>
        public static bool IsFlashing(SpriteRenderer r)
        {
            if (r == null || !r.HasPropertyBlock()) return false;
            if (block == null) block = new MaterialPropertyBlock();
            r.GetPropertyBlock(block);
            return block.GetFloat(FlashId) > 0.5f;
        }

        public static SpriteRenderer NewRenderer(string name, Transform parent, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sharedMaterial = mat;
            RedesignSkin.MarkOwned(sr);
            return sr;
        }
    }

    /// <summary>
    /// Draws the shaded redesign sprite in place of a palette sprite (shots, bullets, chains, bosses, pickups...).
    /// The original renderer keeps doing everything (sprite swaps, alpha, enable) and is just not drawn.
    /// </summary>
    public class SpriteMirror : MonoBehaviour
    {
        private SpriteRenderer src, main, glow;
        private RedesignArt art;
        private Sprite lastSource, shaded, glowSprite;
        private bool initialised;

        public static SpriteMirror Attach(SpriteRenderer source, RedesignArt art, bool lit)
        {
            var go = new GameObject("Redesign Mirror");
            go.transform.SetParent(source.transform, false);
            var m = go.AddComponent<SpriteMirror>();
            m.src = source;
            m.art = art;
            m.main = RedesignUtil.NewRenderer("Body", go.transform, lit ? art.lit : art.unlit);
            m.glow = RedesignUtil.NewRenderer("Glow", go.transform, art.unlit);
            m.glow.transform.localPosition = new Vector3(0f, 0f, -0.01f); // same sorting order: nearer draws on top
            m.initialised = true;
            m.Sync();
            return m;
        }

        private void LateUpdate() => Sync();

        private void Sync()
        {
            if (!initialised) return;
            if (src == null) { Destroy(gameObject); return; }

            Sprite s = src.sprite;
            if (s != lastSource)
            {
                lastSource = s;
                string n = s != null ? s.name : null;
                shaded = art.Shaded(n);
                glowSprite = art.Glow(n);
                main.sprite = shaded;
                glow.sprite = glowSprite;
            }

            bool have = shaded != null;
            src.forceRenderingOff = have;
            bool show = have && src.enabled;
            main.enabled = show;
            glow.enabled = show && glowSprite != null;
            if (!show) return;

            main.flipX = glow.flipX = src.flipX;
            main.flipY = glow.flipY = src.flipY;
            main.sortingLayerID = glow.sortingLayerID = src.sortingLayerID;
            main.sortingOrder = glow.sortingOrder = src.sortingOrder;

            float a = src.color.a;
            float f = RedesignUtil.IsFlashing(src) ? 3f : 1f;
            main.color = new Color(f, f, f, a);
            float g = art.glowIntensity;
            glow.color = new Color(g, g, g, a);
        }
    }

    /// <summary>
    /// The little walking creature that replaces the player cell or an enemy body: walk frames driven by
    /// movement, faces its target, never spins, a contact shadow, and a squash on every hit.
    /// </summary>
    public class CreatureVisual : MonoBehaviour
    {
        private SpriteRenderer src, body, glow, shadow;
        private RedesignArt.Creature creature;
        private RedesignArt art;
        private Sprite lastSource;
        private Transform root;
        private bool isPlayer, initialised, facingLeft, wasFlashing;
        private Vector3 lastPos;
        private float animT, squash, phase;

        public static CreatureVisual Attach(SpriteRenderer source, Transform root, RedesignArt art,
            RedesignArt.Creature creature, bool isPlayer)
        {
            var go = new GameObject("Redesign Creature");
            go.transform.SetParent(root, false);
            var c = go.AddComponent<CreatureVisual>();
            c.src = source;
            c.root = root;
            c.creature = creature;
            c.art = art;
            c.lastSource = source.sprite;
            c.isPlayer = isPlayer;
            c.shadow = RedesignUtil.NewRenderer("Shadow", go.transform, art.unlit);
            c.shadow.sprite = art.shadow;
            c.shadow.color = new Color(0f, 0f, 0f, 0.55f);
            c.body = RedesignUtil.NewRenderer("Body", go.transform, art.lit);
            c.glow = RedesignUtil.NewRenderer("Glow", go.transform, art.unlit);
            c.glow.transform.localPosition = new Vector3(0f, 0f, -0.01f);
            c.glowIntensity = art.glowIntensity;
            c.lastPos = source.transform.position;
            c.phase = Random.value * 10f;
            c.initialised = true;
            c.Sync();
            return c;
        }

        private float glowIntensity;

        private void LateUpdate() => Sync();

        private void Sync()
        {
            if (!initialised) return;
            if (src == null) { Destroy(gameObject); return; }

            src.forceRenderingOff = true;
            bool show = src.enabled;
            body.enabled = shadow.enabled = show;

            // the enemy swapped its sprite (Defender opening up): switch creature if that sprite has one
            if (src.sprite != lastSource)
            {
                lastSource = src.sprite;
                RedesignArt.Creature next = src.sprite != null ? art.CreatureFor(src.sprite.name) : null;
                if (next != null && next.frames.Length > 0) creature = next;
            }

            // follow the original body without inheriting its spin
            Vector3 p = src.transform.position;
            transform.position = p;
            transform.rotation = Quaternion.identity;
            float rootScale = Mathf.Max(0.0001f, Mathf.Abs(root.lossyScale.x));
            float srcScale = Mathf.Abs(src.transform.lossyScale.x);

            float dt = Time.deltaTime;
            float speed = dt > 0f ? (p - lastPos).magnitude / dt : 0f;
            lastPos = p;

            int frameCount = creature.frames.Length;
            int frame = 0;
            if (frameCount > 1)
            {
                if (speed > 0.4f) animT += dt * Mathf.Lerp(5f, 12f, Mathf.Clamp01(speed / 10f));
                else animT += dt * 1.6f; // slow idle shuffle
                frame = (int)(animT + phase) % frameCount;
            }

            // face the target: the player looks where it aims, enemies look at the player
            float dx = 0f;
            PlayerController player = PlayerController.Current;
            if (isPlayer && player != null) dx = player.AimDirection.x;
            else if (player != null) dx = player.transform.position.x - p.x;
            if (Mathf.Abs(dx) > 0.05f) facingLeft = dx < 0f;

            // hit squash
            bool flashing = RedesignUtil.IsFlashing(src);
            if (flashing && !wasFlashing) squash = 0.14f;
            wasFlashing = flashing;
            float sx = 1f, sy = 1f;
            if (squash > 0f)
            {
                float k = squash / 0.14f;
                sx = 1f + 0.22f * k;
                sy = 1f - 0.18f * k;
                squash -= Time.unscaledDeltaTime;
            }
            transform.localScale = new Vector3(sx, sy, 1f) * (srcScale / rootScale);

            Sprite s = creature.frames[Mathf.Clamp(frame, 0, frameCount - 1)];
            Sprite g = creature.glow != null && frame < creature.glow.Length ? creature.glow[frame] : null;
            body.sprite = s;
            glow.sprite = g;
            glow.enabled = show && g != null;
            body.flipX = glow.flipX = facingLeft;

            body.sortingLayerID = glow.sortingLayerID = shadow.sortingLayerID = src.sortingLayerID;
            body.sortingOrder = glow.sortingOrder = src.sortingOrder;
            shadow.sortingOrder = src.sortingOrder - 1;
            if (s != null) shadow.transform.localPosition = new Vector3(0f, s.bounds.min.y + 1.5f / 16f, 0.01f);

            float a = src.color.a;
            float f = flashing ? 3f : 1f;
            body.color = new Color(f, f, f, a);
            glow.color = new Color(glowIntensity, glowIntensity, glowIntensity, a);
            shadow.color = new Color(0f, 0f, 0f, 0.55f * a);
        }
    }
}
