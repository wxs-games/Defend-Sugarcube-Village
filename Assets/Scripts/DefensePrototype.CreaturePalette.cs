using System.Collections.Generic;
using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        [System.Serializable]
        private sealed class CreatureSwatches
        {
            public string ink, bone, eye;
            public Family[] families;
            [System.Serializable]
            public sealed class Family
            {
                public string name, shade, body, lit, crest;
                public string[] members;
            }
        }

        // Keep sRGB values in vectors. Only the shader converts to the active render space.
        private static Vector4 CreatureColor(string hex)
        {
            if (!ColorUtility.TryParseHtmlString(hex, out var color))
                throw new System.FormatException("Invalid creature swatch " + hex);
            return color;
        }

        private static CreatureSwatches creatureSwatches;
        private static readonly Dictionary<string, CreatureSwatches.Family> CreatureFamilies = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCreatureSwatches()
        {
            creatureSwatches = null;
            CreatureFamilies.Clear();
        }

        private static void ApplyCreaturePalette(Material material, EnemyType type, string variant = null)
        {
            if (creatureSwatches == null)
            {
                var asset = Resources.Load<TextAsset>("OrganicCombat/CreaturePalette");
                if (!asset) { Debug.LogError("Missing CreaturePalette.json"); return; }
                creatureSwatches = JsonUtility.FromJson<CreatureSwatches>(asset.text);
                foreach (var entry in creatureSwatches.families)
                    foreach (var member in entry.members)
                        CreatureFamilies.Add(member, entry);
            }
            if (!CreatureFamilies.TryGetValue(variant ?? type.ToString(), out var family)
                && !CreatureFamilies.TryGetValue(type.ToString(), out family))
                return;

            material.SetVector("_CreatureInk", CreatureColor(creatureSwatches.ink));
            material.SetVector("_CreatureBone", CreatureColor(creatureSwatches.bone));
            material.SetVector("_CreatureEye", CreatureColor(creatureSwatches.eye));
            material.SetVector("_PaletteDark", CreatureColor(family.shade));
            material.SetVector("_PaletteMiddle", CreatureColor(family.body));
            material.SetVector("_PaletteLight", CreatureColor(family.lit));
            material.SetVector("_CreatureCrest", CreatureColor(family.crest));
            // Ivory is the main shell on the crawler. Only its red eye paint gets amber.
            material.SetVector("_CreatureMask", new Vector4(
                type == EnemyType.Critter ? 1f : 0f, type == EnemyType.Grunt ? 1f : 0f, 0f, 0f));
        }
    }
}
