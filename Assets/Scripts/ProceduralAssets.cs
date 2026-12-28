using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AmazonSurvival
{
    public static class ProceduralAssets
    {
        static Sprite _solidSprite;
        static readonly Dictionary<string, Sprite> _icons = new Dictionary<string, Sprite>();
        static readonly Dictionary<string, Material> _materials = new Dictionary<string, Material>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _solidSprite = null;
            _icons.Clear();
            _materials.Clear();
        }

        public static Sprite SolidSprite
        {
            get
            {
                if (_solidSprite == null)
                {
                    var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                    var pixels = new Color[16];
                    for (int i = 0; i < pixels.Length; i++) pixels[i] = Palette.UITextLight;
                    tex.SetPixels(pixels);
                    tex.Apply();
                    tex.filterMode = FilterMode.Bilinear;
                    _solidSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
                    _solidSprite.name = "PaletteSolidSprite";
                }
                return _solidSprite;
            }
        }

        public static Material GetLitMaterial(string key, Color color, float smoothness = 0.25f, float metallic = 0f, bool emissive = false, float emissionIntensity = 1.6f, Texture2D albedoTex = null)
        {
            if (_materials.TryGetValue(key, out var existing) && existing != null)
                return existing;

            Material baseMat = GraphicsSettings.currentRenderPipeline != null
                ? GraphicsSettings.currentRenderPipeline.defaultMaterial
                : null;

            Material mat;
            if (baseMat != null)
            {
                mat = new Material(baseMat);
            }
            else
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Lit");
                mat = new Material(sh);
            }

            mat.name = "Mat_" + key;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (albedoTex != null && mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", albedoTex);

            if (emissive)
            {
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor"))
                    mat.SetColor("_EmissionColor", color * emissionIntensity);
            }

            _materials[key] = mat;
            return mat;
        }

        public static Material GetTransparentMaterial(string key, Color color)
        {
            if (_materials.TryGetValue(key, out var existing) && existing != null)
                return existing;

            Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            var mat = new Material(sh);
            mat.name = "Mat_" + key;

            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            mat.renderQueue = (int)RenderQueue.Transparent;
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);

            _materials[key] = mat;
            return mat;
        }

        public static Texture2D CreateNoiseTexture(string name, Color baseColor, Color accentColor, int size = 64, int stripeAxis = 0)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            tex.name = name;
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;

            var cols = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    float v = (float)y / size;
                    float n = Mathf.PerlinNoise(u * 6f + 1.3f, v * 6f + 2.7f);
                    if (stripeAxis == 1)
                    {
                        float plank = Mathf.Abs(Mathf.Sin(v * Mathf.PI * 6f));
                        n = Mathf.Lerp(n, plank, 0.55f);
                    }
                    else if (stripeAxis == 2)
                    {
                        float bark = Mathf.PerlinNoise(u * 14f, v * 3f);
                        n = bark;
                    }
                    cols[y * size + x] = Color.Lerp(
                        new Color(0.84f, 0.86f, 0.84f, 1f),
                        new Color(1.0f, 0.99f, 0.96f, 1f),
                        n);
                }
            }
            tex.SetPixels(cols);
            tex.Apply();
            return tex;
        }

        public static Sprite GetIcon(string iconName)
        {
            if (_icons.TryGetValue(iconName, out var cached) && cached != null)
                return cached;

            const int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.name = "Icon_" + iconName;
            var clear = Palette.WithAlpha(Palette.UIPanelDark, 0f);
            var fg = Palette.UITextLight;
            var pixels = new Color[s * s];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = clear;

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float nx = (x - s * 0.5f) / (s * 0.42f);
                    float ny = (y - s * 0.5f) / (s * 0.42f);
                    bool fill = false;

                    switch (iconName)
                    {
                        case "heart":
                            float hx = Mathf.Abs(nx);
                            float hy = ny - 0.1f;
                            float a = hx * hx + (hy - Mathf.Sqrt(hx) * 0.55f) * (hy - Mathf.Sqrt(hx) * 0.55f);
                            fill = a < 0.65f;
                            break;
                        case "food":
                            fill = (nx * nx + (ny + 0.1f) * (ny + 0.1f) < 0.55f) ||
                                   (Mathf.Abs(nx) < 0.15f && ny > 0.35f && ny < 0.85f);
                            break;
                        case "water":
                            float wy = ny + 0.15f;
                            float radius = Mathf.Lerp(0.62f, 0.02f, Mathf.Clamp01((wy + 0.4f) / 1.25f));
                            fill = Mathf.Abs(nx) < radius && wy > -0.65f && wy < 0.85f &&
                                   (wy > -0.15f || (nx * nx + (wy + 0.15f) * (wy + 0.15f) < 0.38f));
                            break;
                        case "stamina":
                            fill = (ny > 0f && nx > -0.15f - ny * 0.45f && nx < 0.35f - ny * 0.45f) ||
                                   (ny <= 0f && nx > -0.35f - ny * 0.45f && nx < 0.15f - ny * 0.45f);
                            break;
                        case "warmth":
                            fill = (nx * nx * 1.4f + (ny + 0.15f) * (ny + 0.15f) < 0.55f) ||
                                   (Mathf.Abs(nx) < (0.85f - ny) * 0.4f && ny > 0f && ny < 0.85f);
                            break;
                        case "shelter":
                            bool roof = ny >= 0.05f && Mathf.Abs(nx) < (0.95f - ny) * 1.05f;
                            bool body = ny < 0.05f && ny > -0.75f && Mathf.Abs(nx) < 0.65f;
                            bool door = ny < -0.15f && ny > -0.75f && Mathf.Abs(nx) < 0.2f;
                            fill = roof || (body && !door);
                            break;
                        case "wood":
                            fill = Mathf.Abs(nx * 0.7f + ny * 0.7f) < 0.35f && Mathf.Abs(nx * 0.7f - ny * 0.7f) < 0.85f;
                            break;
                        case "stone":
                            fill = (nx * nx * 0.9f + ny * ny * 1.25f) < 0.65f;
                            break;
                        case "signal":
                            float r = Mathf.Sqrt(nx * nx + ny * ny);
                            fill = (r < 0.22f) || (r > 0.42f && r < 0.54f && ny > -0.1f) || (r > 0.70f && r < 0.82f && ny > -0.1f);
                            break;
                        default:
                            fill = nx * nx + ny * ny < 0.6f;
                            break;
                    }

                    if (fill) pixels[y * s + x] = fg;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            tex.filterMode = FilterMode.Bilinear;
            var sp = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
            sp.name = "Icon_" + iconName;
            _icons[iconName] = sp;
            return sp;
        }
    }
}
