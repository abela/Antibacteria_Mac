using System;
using System.Collections.Generic;
using UnityEngine;

namespace AntiBacteria.Redesign
{
    /// <summary>
    /// Every sprite of the lit redesign:
    /// shaded versions of the original sprites (same names), glow layers ("_glow"), the walking
    /// creature frames that replace the player and some enemies, and the screen FX textures.
    /// Built by AntiBacteria > Redesign > Rebuild Art Asset from Assets/_Project/Redesign/Art.
    /// Lives in Resources so RedesignSkin can load it before the first scene.
    /// </summary>
    public class RedesignArt : ScriptableObject
    {
        [Serializable]
        public class Creature
        {
            [Tooltip("Original sprite name this creature replaces (e.g. enemy_spiky).")]
            public string source;
            public string key;
            public Sprite[] frames = new Sprite[0];
            [Tooltip("Same length as frames; null entries = no glow for that frame.")]
            public Sprite[] glow = new Sprite[0];
        }

        public List<Sprite> shaded = new List<Sprite>();
        public List<Sprite> shadedGlow = new List<Sprite>();
        public List<Creature> creatures = new List<Creature>();

        [Header("FX")]
        public Sprite shadow;
        public Texture2D scanline;
        public Texture2D specks;

        [Header("Materials (URP 2D defaults)")]
        public Material lit;
        public Material unlit;

        [Header("Look")]
        [Tooltip("HDR multiplier for glow layers; above the bloom threshold so they bloom.")]
        public float glowIntensity = 2.6f;

        private Dictionary<string, Sprite> shadedMap, glowMap;
        private Dictionary<string, Creature> creatureMap;

        private void OnEnable() { shadedMap = null; glowMap = null; creatureMap = null; }

        private void Build()
        {
            shadedMap = new Dictionary<string, Sprite>();
            glowMap = new Dictionary<string, Sprite>();
            creatureMap = new Dictionary<string, Creature>();
            foreach (Sprite s in shaded) if (s != null) shadedMap[s.name] = s;
            foreach (Sprite s in shadedGlow)
                if (s != null && s.name.EndsWith("_glow")) glowMap[s.name.Substring(0, s.name.Length - 5)] = s;
            foreach (Creature c in creatures) if (c != null && !string.IsNullOrEmpty(c.source)) creatureMap[c.source] = c;
        }

        public Sprite Shaded(string originalName)
        {
            if (shadedMap == null) Build();
            return originalName != null && shadedMap.TryGetValue(originalName, out Sprite s) ? s : null;
        }

        public Sprite Glow(string originalName)
        {
            if (glowMap == null) Build();
            return originalName != null && glowMap.TryGetValue(originalName, out Sprite s) ? s : null;
        }

        public Creature CreatureFor(string originalName)
        {
            if (creatureMap == null) Build();
            return originalName != null && creatureMap.TryGetValue(originalName, out Creature c) ? c : null;
        }
    }
}
