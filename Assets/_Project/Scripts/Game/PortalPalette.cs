using UnityEngine;

namespace MazeOut.Game
{
    /// <summary>One colour family per exit, shared by its entrances and the faint lines between them.</summary>
    public static class PortalPalette
    {
        static readonly Color32[] Main =
        {
            new(0x7B, 0x4D, 0xF2, 0xFF), // violet
            new(0xF2, 0x8A, 0x1F, 0xFF), // orange
            new(0xE6, 0x49, 0x7F, 0xFF), // pink
            new(0x14, 0xA3, 0x9A, 0xFF), // teal
            new(0xC9, 0xA2, 0x00, 0xFF), // mustard
            new(0x3D, 0x8B, 0xFF, 0xFF), // sky
        };

        public static Color MainOf(int group) => Main[(group % Main.Length + Main.Length) % Main.Length];

        /// <summary>For the frame, the closed sides.</summary>
        public static Color DarkOf(int group) => Color.Lerp(MainOf(group), new Color(0.08f, 0.05f, 0.2f), 0.6f);

        /// <summary>For the tile under the portal.</summary>
        public static Color LightOf(int group) => Color.Lerp(MainOf(group), Color.white, 0.85f);
    }
}
