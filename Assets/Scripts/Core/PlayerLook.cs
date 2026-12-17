using System;

namespace RiseToGlory.Core
{
    /// <summary>How your player looks: picked when creating the player, changeable later. Indices into the lists below.</summary>
    [Serializable]
    public class PlayerLook
    {
        public int skin;
        public int hairStyle;
        public int hairColour;
        public int facialHair;

        public static readonly string[] SkinTones = { "#F6D5BD", "#E9B994", "#CF9468", "#A86C44", "#7C4D2E", "#4F301D" };
        public static readonly string[] SkinNames = { "Fair", "Light", "Medium", "Tan", "Brown", "Dark" };
        public static readonly string[] HairColours = { "#1F1A17", "#3E2819", "#6E4527", "#D6B36C", "#B4562C", "#A3A3A3" };
        public static readonly string[] HairColourNames = { "Black", "Dark brown", "Brown", "Blonde", "Ginger", "Grey" };
        public static readonly string[] HairStyles = { "Buzz", "Short", "Side part", "Curly", "Afro", "Long", "Mohawk", "Bald" };
        public static readonly string[] FacialHair = { "None", "Stubble", "Moustache", "Beard" };

        public string Key => $"{skin}-{hairStyle}-{hairColour}-{facialHair}";

        public PlayerLook Copy() => new PlayerLook { skin = skin, hairStyle = hairStyle, hairColour = hairColour, facialHair = facialHair };

        /// <summary>Every index inside its list (saves can be hand-edited).</summary>
        public PlayerLook Clamped() => new PlayerLook
        {
            skin = Clamp(skin, SkinTones.Length),
            hairStyle = Clamp(hairStyle, HairStyles.Length),
            hairColour = Clamp(hairColour, HairColours.Length),
            facialHair = Clamp(facialHair, FacialHair.Length),
        };

        static int Clamp(int v, int count) => v < 0 ? 0 : v >= count ? count - 1 : v;

        public static PlayerLook Random(uint seed)
        {
            uint h = seed * 2654435761u + 0x9E3779B9u;
            int Next(int n) { h ^= h << 13; h ^= h >> 17; h ^= h << 5; return (int)(h % (uint)n); }
            // Most young players are clean-shaven.
            int facial = Next(10);
            return new PlayerLook
            {
                skin = Next(SkinTones.Length),
                hairStyle = Next(HairStyles.Length),
                hairColour = Next(HairColours.Length - 1),   // no grey for a 16-year-old
                facialHair = facial < 7 ? 0 : facial < 9 ? 1 : 2,
            };
        }

        /// <summary>The player's look, or (for saves from before looks existed) one made from their name.</summary>
        public static PlayerLook Of(PlayerState p)
        {
            if (p?.look != null) return p.look.Clamped();
            uint h = 2166136261u;
            foreach (char c in p?.name ?? "") { h ^= c; h *= 16777619u; }
            return Random(h);
        }
    }
}
