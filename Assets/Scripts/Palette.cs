using UnityEngine;

namespace AmazonSurvival
{
    /// <summary>
    /// Single source of truth for the Amazon Survival art bible palette.
    /// Every material, light, fog, skybox, particle, and UI element reads from here.
    /// </summary>
    public static class Palette
    {
        public static readonly Color JungleFloor = Hex("#4B7841");
        public static readonly Color JungleDirt = Hex("#6B553A");
        public static readonly Color RiverWater = Hex("#1D6B6A");
        public static readonly Color RiverFoam = Hex("#79B8B0");
        public static readonly Color FoliageCanopy = Hex("#3B7A36");
        public static readonly Color FoliageDeep = Hex("#245229");
        public static readonly Color FoliageBright = Hex("#5E9A3F");
        public static readonly Color WoodBark = Hex("#6B472E");
        public static readonly Color WoodPlank = Hex("#8D603B");
        public static readonly Color WoodInterior = Hex("#A6794E");
        public static readonly Color ThatchRoof = Hex("#B8924A");
        public static readonly Color StoneRuins = Hex("#5B6860");
        public static readonly Color StoneLight = Hex("#7A877E");

        public static readonly Color CharacterPrimary = Hex("#C9683A");
        public static readonly Color CharacterSecondary = Hex("#E5D2B0");
        public static readonly Color CharacterHat = Hex("#5B4229");
        public static readonly Color CharacterSkin = Hex("#D9A47E");

        public static readonly Color ShadowDeep = Hex("#15241F");
        public static readonly Color SkyZenith = Hex("#2B5B6E");
        public static readonly Color SkyHorizon = Hex("#B5C9A8");
        public static readonly Color SunWarm = Hex("#FFE6B8");
        public static readonly Color FogMist = Hex("#6E9481");
        public static readonly Color FogStorm = Hex("#2D3F40");

        public static readonly Color AccentFire = Hex("#FF9B37");
        public static readonly Color AccentBeacon = Hex("#38E0B4");
        public static readonly Color AccentBerry = Hex("#E04B6A");
        public static readonly Color HazardCrimson = Hex("#D93B3B");
        public static readonly Color MudBog = Hex("#3D3124");
        public static readonly Color PredatorCoat = Hex("#C78A3B");
        public static readonly Color PredatorSpot = Hex("#2B2017");

        public static readonly Color UIPanelDark = Hex("#13201C");
        public static readonly Color UIPanelMid = Hex("#1E332C");
        public static readonly Color UIBorder = Hex("#466959");
        public static readonly Color UITextLight = Hex("#F2ECDC");
        public static readonly Color UITextMuted = Hex("#B2C2B6");

        public static readonly Color GhostValid = Hex("#52E09C");
        public static readonly Color GhostInvalid = Hex("#E04545");

        public static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);

        static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out Color c);
            return c;
        }
    }
}
