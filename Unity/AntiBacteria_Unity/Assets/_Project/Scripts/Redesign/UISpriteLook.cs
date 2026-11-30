using UnityEngine;
using UnityEngine.UI;

namespace AntiBacteria.Redesign
{
    /// <summary>
    /// A palette sprite on a UI Image (menu backdrop microbes, the crawling worm...) drawn in the lit style:
    /// the creature (first frame) or shaded version of the same sprite with the default UI material.
    /// Follows sprite swaps made by the menu code; sprites with no lit version keep the palette material.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public class UISpriteLook : MonoBehaviour
    {
        private Image img;
        private Material paletteMaterial;
        private Sprite lastSource, shown;

        public static void Attach(Image img)
        {
            if (img == null || RedesignSkin.Instance == null || RedesignSkin.Instance.Art == null) return;
            if (img.GetComponent<UISpriteLook>() != null) return;
            var l = img.gameObject.AddComponent<UISpriteLook>();
            l.img = img;
            l.paletteMaterial = img.material;
            l.Sync();
        }

        private void LateUpdate() => Sync();

        private void Sync()
        {
            if (img == null) return;
            Sprite s = img.sprite;
            if (s == shown || s == lastSource && shown == null) return; // nothing new
            lastSource = s;
            RedesignArt art = RedesignSkin.Instance != null ? RedesignSkin.Instance.Art : null;
            Sprite lit = null;
            if (art != null && s != null)
            {
                RedesignArt.Creature c = art.CreatureFor(s.name);
                lit = c != null && c.frames.Length > 0 ? c.frames[0] : art.Shaded(s.name);
            }
            if (lit != null)
            {
                img.rectTransform.localScale = Vector3.one;
                shown = lit;
                img.sprite = lit;
                img.material = null;
                img.color = Color.white;
                img.SetNativeSize();
                img.rectTransform.sizeDelta = new Vector2(lit.rect.width, lit.rect.height) * AntiBacteria.UI.Menu.UIFactory.Hair;
            }
            else
            {
                // no lit version (the old outline rings): not drawn, they belong to the flat style
                shown = null;
                img.material = paletteMaterial;
                img.rectTransform.localScale = Vector3.zero;
            }
        }
    }
}
