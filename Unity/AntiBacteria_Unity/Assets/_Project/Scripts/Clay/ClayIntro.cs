using System.Collections.Generic;
using AntiBacteria.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AntiBacteria.Clay
{
    /// <summary>
    /// The opening film, in clay (story: ANTB-30, panels: ANTB-17). Seven panels, one per caption of
    /// IntroSettings.clayCaptions:
    ///   1  a glass slide under a lamp somebody left on, and the tiny clay town on it;
    ///   2  the street: shopfronts spring up, germs in hats move in;
    ///   3  the same street cleaned, him seen from behind;
    ///   4  him and the one small germ he spared;
    ///   5 to 7  his own room (ClayHouse.Stage): at home with his friend, the door kicked in, on his feet.
    /// IntroPlayer keeps the music, the captions, the skip and the clock; this only makes the picture, with a camera
    /// of its own that films into a texture. The sets are baked props (Steam/KeyArt3D/tools/house.py: slab, hut, shop,
    /// hat, desklamp) and the game's own cast.
    /// </summary>
    public class ClayIntro : MonoBehaviour
    {
        private static readonly int TintId = Shader.PropertyToID("_Tint");
        private static readonly int FlashId = Shader.PropertyToID("_Flash");
        // the two sets stand well in front of the house, out of every other camera's sight
        private static readonly Vector3 SlideAt = new Vector3(0f, 0f, -140f), StreetAt = new Vector3(0f, 0f, -230f);
        private const float ShopScale = 1.75f;

        private ClayLibrary lib;
        private ClayHouse house;
        private Camera cam;
        private RenderTexture picture;
        private Transform slide, street, crowd, cleaned, kept;
        private readonly List<Transform> shops = new List<Transform>();
        private readonly List<ClayPuppet> germs = new List<ClayPuppet>();
        private int shot = -1, popped;

        public Texture Picture => picture;

        public static ClayIntro Begin(ClayLibrary lib, ClayHouse house, Transform world, int width, int height)
        {
            if (lib == null || house == null || lib.clay == null || lib.Get("slab") == null) return null;
            var go = new GameObject("Clay Intro");
            go.transform.SetParent(world, false);
            go.transform.position = house.transform.position;
            var s = go.AddComponent<ClayIntro>();
            s.lib = lib; s.house = house;
            s.picture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { name = "Clay Intro" };

            var cg = new GameObject("Intro Camera");
            cg.transform.SetParent(go.transform, false);
            s.cam = cg.AddComponent<Camera>();
            s.cam.clearFlags = CameraClearFlags.SolidColor; s.cam.backgroundColor = new Color(0.006f, 0.009f, 0.02f);
            s.cam.allowHDR = true; s.cam.depth = -50f; s.cam.targetTexture = s.picture;
            UniversalAdditionalCameraData data = s.cam.GetUniversalAdditionalCameraData();
            data.SetRenderer(lib.rendererIndex); data.renderPostProcessing = true; data.renderShadows = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

            s.BuildSlide();
            s.BuildStreet();
            s.Tick(0f, 15);
            return s;
        }

        /// <summary>The film is over (or was skipped): the room goes back to the menu and the sets are struck.</summary>
        public void End()
        {
            if (house != null) house.Stage(0);
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (cam != null) cam.targetTexture = null;
            if (picture != null) { picture.Release(); Destroy(picture); picture = null; }
        }

        // ------------------------------------------------------------------ the sets

        private Transform Root(string name, Transform parent, Vector3 at)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = at;
            return t;
        }

        private Transform Piece(Transform parent, string clip, Vector3 at, float yaw, Vector3 scale, Color tint, bool shadows = true)
        {
            var go = new GameObject(clip);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at; go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f); go.transform.localScale = scale;
            Mesh[] m = lib.Get(clip);
            if (m == null) return go.transform;
            go.AddComponent<MeshFilter>().sharedMesh = m[0];
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = lib.clay;
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            var block = new MaterialPropertyBlock();
            block.SetColor(TintId, tint); block.SetFloat(FlashId, 0f);
            r.SetPropertyBlock(block);
            return go.transform;
        }

        private ClayPuppet Actor(Transform parent, string clip, Vector3 at, float yaw, float height, float fps = ClayPuppet.StopMotionFps, bool hat = false)
        {
            Mesh[] m = lib.Get(clip);
            if (m == null) return null;
            ClayPuppet p = ClayPuppet.Create(clip, lib.clay, parent);
            p.Play(m, fps);
            p.Scale = height / Mathf.Max(0.01f, m[0].bounds.size.y);
            p.transform.localPosition = at; p.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            if (hat) Hat(lib, p, m[0], Color.white);
            return p;
        }

        private static Light Lamp(Transform parent, Vector3 at, Vector3 aim, Color colour, float intensity, float range, float angle)
        {
            var l = new GameObject("Light").AddComponent<Light>();
            l.transform.SetParent(parent, false);
            l.transform.localPosition = at;
            l.color = colour; l.intensity = intensity; l.range = range; l.shadows = LightShadows.None;
            if (angle > 0f)
            {
                l.type = LightType.Spot; l.spotAngle = angle; l.innerSpotAngle = angle * 0.5f;
                l.transform.localRotation = Quaternion.LookRotation(aim - at);
            }
            else l.type = LightType.Point;
            return l;
        }

        /// <summary>A mobster's hat on a germ: sized to its head, riding on top of its model.</summary>
        public static void Hat(ClayLibrary lib, ClayPuppet wearer, Mesh body, Color tint)
        {
            Mesh[] m = lib != null ? lib.Get("hat") : null;
            if (m == null || wearer == null || body == null) return;
            Bounds b = body.bounds;
            var go = new GameObject("Hat");
            go.transform.SetParent(wearer.transform, false);
            go.transform.localPosition = new Vector3(b.center.x, b.max.y - 0.07f * b.size.y, b.center.z);
            go.transform.localRotation = Quaternion.Euler(-6f, 0f, 8f);
            go.transform.localScale = Vector3.one * (Mathf.Min(b.size.x, b.size.z) * 0.72f);
            go.AddComponent<MeshFilter>().sharedMesh = m[0];
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = lib.clay;
            var block = new MaterialPropertyBlock();
            block.SetColor(TintId, tint); block.SetFloat(FlashId, 0f);
            r.SetPropertyBlock(block);
        }

        /// <summary>Panel 1: a dark table, one glass slide, a town of sixteen tiny houses on it, and the lamp over it all.</summary>
        private void BuildSlide()
        {
            slide = Root("Slide", transform, SlideAt);
            // the slab is a fifth of a unit thick and stands on its own floor: the table's top is at -0.1, the glass's at 0.1
            Piece(slide, "slab", new Vector3(0f, -0.3f, 0f), 0f, new Vector3(80f, 1f, 60f), new Color(0.05f, 0.06f, 0.1f), false);
            Piece(slide, "slab", new Vector3(0f, -0.1f, 0f), 0f, new Vector3(15f, 1f, 5.2f), new Color(0.55f, 0.78f, 1f));
            Color[] paint = { Color.white, new Color(1f, 0.85f, 0.7f), new Color(0.7f, 0.85f, 1f), new Color(1f, 0.78f, 0.85f), new Color(0.8f, 1f, 0.8f) };
            var rnd = new System.Random(7);
            for (int i = 0; i < 16; i++)
            {
                float x = -4.4f + 8.8f * (i % 8 + 0.15f + 0.7f * (float)rnd.NextDouble()) / 8f;
                float z = (i < 8 ? -0.85f : 0.95f) + ((float)rnd.NextDouble() - 0.5f) * 0.8f;
                float size = 0.44f + 0.24f * (float)rnd.NextDouble();
                Piece(slide, "hut", new Vector3(x, 0.1f, z), -25f + 50f * (float)rnd.NextDouble(), Vector3.one * size, paint[rnd.Next(paint.Length)]);
            }
            // the lamp hangs over the far side, tipped so its lit underside shows in the last, wide picture
            Transform head = Piece(slide, "desklamp", new Vector3(1.6f, 4.7f, 2.6f), 0f, Vector3.one * 2.1f, Color.white, false);
            head.localRotation = Quaternion.Euler(38f, 25f, 0f);
            Lamp(slide, new Vector3(1.4f, 4.5f, 2.2f), new Vector3(0.2f, 0f, 0f), new Color(1f, 0.93f, 0.76f), 110f, 30f, 84f);
            Lamp(slide, new Vector3(-7f, 3.5f, -9f), Vector3.zero, new Color(0.35f, 0.5f, 1f), 8f, 26f, 0f);
        }

        /// <summary>Panels 2 to 4 share one street: four shopfronts, then the germs, then him, then him and his friend.</summary>
        private void BuildStreet()
        {
            street = Root("Street", transform, StreetAt);
            Piece(street, "slab", new Vector3(0f, -0.2f, 0f), 0f, new Vector3(70f, 1f, 36f), new Color(0.3f, 0.36f, 0.52f), false);
            // a night-blue wall behind the shops, so no picture looks into nothing
            Transform back = Piece(street, "slab", new Vector3(0f, 12f, 7.5f), 0f, new Vector3(110f, 1f, 40f), new Color(0.09f, 0.13f, 0.3f), false);
            back.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            float[] sx = { -6.6f, -2.2f, 2.2f, 6.6f };
            Color[] paint = { new Color(1f, 0.9f, 0.8f), new Color(0.8f, 1f, 0.9f), Color.white, new Color(1f, 0.82f, 0.9f) };
            for (int i = 0; i < sx.Length; i++)
                shops.Add(Piece(street, "shop", new Vector3(sx[i], 0f, 3.4f), i % 2 == 0 ? 2f : -3f, Vector3.one * ShopScale, paint[i]));

            crowd = Root("Crowd", street, Vector3.zero);
            string[] who = { "corosia", "shooter", "gnida", "hunter" };
            float[] gx = { -5f, -1.7f, 1.6f, 4.9f }, gz = { 0.5f, 0.9f, 0.4f, 0.8f }, tall = { 1.9f, 2.2f, 1.7f, 2.1f };
            for (int i = 0; i < who.Length; i++)
            {
                ClayPuppet g = Actor(crowd, who[i], new Vector3(gx[i], 0f, gz[i]), 180f + (i % 2 == 0 ? 8f : -10f), tall[i], ClayPuppet.StopMotionFps, true);
                if (g != null) germs.Add(g);
            }

            cleaned = Root("Cleaned", street, Vector3.zero);
            Actor(cleaned, "hero_idle", new Vector3(0f, 0f, -1.2f), 32f, 3.3f, 2f);
            // what is left of the four: a splat of clay each
            Color[] left = { new Color(0.2f, 0.6f, 0.15f), new Color(0.12f, 0.4f, 0.85f), new Color(0.85f, 0.45f, 0.08f), new Color(0.8f, 0.3f, 0.05f) };
            for (int i = 0; i < gx.Length; i++)
            {
                var go = new GameObject("Splat");
                go.transform.SetParent(cleaned, false);
                go.transform.localPosition = new Vector3(gx[i], 0.02f, gz[i] + 0.4f);
                go.transform.localRotation = Quaternion.Euler(0f, 40f * i, 0f);
                go.AddComponent<MeshFilter>().sharedMesh = ClayShapes.Blob("Splat", 0.85f - 0.08f * i, new Vector3(1.3f, 0.09f, 1f), left[i], 0f, 0.5f);
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = lib.clay; r.shadowCastingMode = ShadowCastingMode.Off;
            }

            kept = Root("Kept", street, Vector3.zero);
            if (Actor(kept, "hero_calm", new Vector3(-1.1f, 0f, -1.6f), 168f, 3.3f, 1f) == null)
                Actor(kept, "hero_idle", new Vector3(-1.1f, 0f, -1.6f), 168f, 3.3f, 2f);
            Actor(kept, "buddy", new Vector3(1.5f, 0f, -2f), 215f, 1.15f);

            Lamp(street, new Vector3(0f, 11f, -6f), new Vector3(0f, 0f, 1.5f), new Color(1f, 0.9f, 0.72f), 150f, 34f, 84f);
            Lamp(street, new Vector3(-9f, 4f, -9f), Vector3.zero, new Color(0.35f, 0.5f, 1f), 9f, 30f, 0f);
        }

        // ------------------------------------------------------------------ per frame

        /// <summary>The film's time, in frames (with the fraction) at so many frames a second.</summary>
        public void Tick(float frame, int fps)
        {
            if (cam == null) return;
            List<IntroCaption> caps = IntroSettings.Current.clayCaptions;
            int i = 0;
            for (int n = 0; n < caps.Count && n < 7; n++) if (frame >= caps[n].startFrame) i = n;
            float start = caps.Count > 0 ? caps[i].startFrame : 0f;
            float end = i + 1 < caps.Count ? caps[i + 1].startFrame : (caps.Count > 0 ? caps[i].endFrame + 40f : 1f);
            float t = (frame - start) / Mathf.Max(1, fps), k = Mathf.Clamp01((frame - start) / Mathf.Max(1f, end - start));
            if (i != shot) Cut(i);

            Vector3 a = transform.position + SlideAt, b = transform.position + StreetAt;
            switch (i)
            {
                case 0:   // from one lit window, back and up until the whole slide and the lamp are in the picture
                    Look(a, new Vector3(-1.4f, 0.9f, -3f), new Vector3(-6f, 3.4f, -13.5f), new Vector3(-0.4f, 0.45f, 0f), new Vector3(0.6f, 3f, 0.5f), 28f, 32f, k);
                    break;
                case 1:   // along the street while it fills up
                    Look(b, new Vector3(-3f, 2.3f, -10.5f), new Vector3(1.4f, 2.3f, -10.5f), new Vector3(-1.4f, 1.7f, 1f), new Vector3(0.9f, 1.7f, 1f), 30f, 30f, k);
                    for (int j = 0; j < shops.Count; j++)
                        shops[j].localScale = Vector3.one * (ShopScale * Mathf.Max(0.001f, Spring((t - 0.15f - 0.28f * j) / 0.55f)));
                    while (popped < germs.Count && t >= 1.3f + 0.22f * popped)
                    {
                        germs[popped].gameObject.SetActive(true);
                        germs[popped].Appear();
                        popped++;
                    }
                    break;
                case 2:   // over his shoulder
                    Look(b, new Vector3(2.8f, 3.3f, -12f), new Vector3(2.2f, 3f, -10.6f), new Vector3(0f, 1.5f, 0.8f), new Vector3(0f, 1.5f, 0.8f), 30f, 30f, k);
                    break;
                case 3:   // the two of them
                    Look(b, new Vector3(0.7f, 2f, -11f), new Vector3(0.7f, 1.8f, -9.8f), new Vector3(0.25f, 1.45f, -1.8f), new Vector3(0.25f, 1.45f, -1.8f), 26f, 26f, k);
                    break;
                default:
                    house.StageView(cam, i - 3, k);
                    break;
            }
        }

        private void Cut(int i)
        {
            shot = i;
            slide.gameObject.SetActive(i == 0);
            street.gameObject.SetActive(i >= 1 && i <= 3);
            crowd.gameObject.SetActive(i == 1);
            cleaned.gameObject.SetActive(i == 2);
            kept.gameObject.SetActive(i == 3);
            foreach (Transform s in shops) s.localScale = Vector3.one * ShopScale;
            if (i == 1) { popped = 0; foreach (ClayPuppet g in germs) g.gameObject.SetActive(false); }
            house.Stage(i >= 4 ? i - 3 : 0);
        }

        private void Look(Vector3 origin, Vector3 fromA, Vector3 fromB, Vector3 atA, Vector3 atB, float fovA, float fovB, float k)
        {
            float e = k * k * (3f - 2f * k);
            Vector3 from = origin + Vector3.Lerp(fromA, fromB, e), at = origin + Vector3.Lerp(atA, atB, e);
            cam.orthographic = false; cam.fieldOfView = Mathf.Lerp(fovA, fovB, e); cam.nearClipPlane = 0.3f; cam.farClipPlane = 90f;
            cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from, Vector3.up));
        }

        /// <summary>0 to 1 with a little overshoot: how a shopfront pops out of the ground.</summary>
        private static float Spring(float x)
        {
            x = Mathf.Clamp01(x) - 1f;
            return 1f + 2.70158f * x * x * x + 1.70158f * x * x;
        }
    }
}
