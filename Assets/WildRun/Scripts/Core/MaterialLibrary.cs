using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace WildRun
{
    /// <summary>
    /// Creates and caches materials that work under URP (Lit / Particles Unlit) and fall back to the Built-in
    /// pipeline. Template materials in Resources/WildRun (created by Wild Run > Configure Project) make sure the
    /// shaders are included in player builds.
    /// </summary>
    public sealed class MaterialLibrary
    {
        private const string LitTemplatePath = "WildRun/WildRunLit";
        private const string ParticleTemplatePath = "WildRun/WildRunParticle";
        private const string EmissiveTemplatePath = "WildRun/WildRunLitEmissive";

        private readonly Dictionary<string, Material> _cache = new Dictionary<string, Material>();
        private readonly Material _litTemplate;
        private readonly Material _particleTemplate;
        private readonly Material _emissiveTemplate;

        public MaterialLibrary()
        {
            bool urp = GraphicsSettings.currentRenderPipeline != null;
            UsingUniversalPipeline = urp;

            _litTemplate = Resources.Load<Material>(LitTemplatePath);
            if (_litTemplate == null)
            {
                Shader shader = urp ? Shader.Find("Universal Render Pipeline/Lit") : null;
                if (shader == null) shader = Shader.Find("Standard");
                _litTemplate = new Material(shader) { name = "LitTemplate" };
            }

            // Keeps the emission shader variant in player builds; falls back to the plain lit template.
            _emissiveTemplate = Resources.Load<Material>(EmissiveTemplatePath);
            if (_emissiveTemplate == null) _emissiveTemplate = _litTemplate;

            _particleTemplate = Resources.Load<Material>(ParticleTemplatePath);
            if (_particleTemplate == null)
            {
                Shader shader = urp ? Shader.Find("Universal Render Pipeline/Particles/Unlit") : null;
                if (shader == null) shader = Shader.Find("Legacy Shaders/Particles/Additive");
                if (shader == null) shader = Shader.Find("Sprites/Default");
                _particleTemplate = new Material(shader) { name = "ParticleTemplate" };
                ConfigureAdditive(_particleTemplate);
            }
        }

        public bool UsingUniversalPipeline { get; }

        public Material Lit(string key, Color color, float smoothness = 0.15f, float metallic = 0f, Texture texture = null,
            Vector2? tiling = null)
        {
            if (_cache.TryGetValue(key, out Material cached)) return cached;

            var material = new Material(_litTemplate) { name = key };
            SetColor(material, color);
            SetFloat(material, "_Smoothness", smoothness);
            SetFloat(material, "_Glossiness", smoothness);
            SetFloat(material, "_Metallic", metallic);
            if (texture != null)
            {
                material.mainTexture = texture;
                if (tiling.HasValue) material.mainTextureScale = tiling.Value;
            }

            material.enableInstancing = true;
            _cache.Add(key, material);
            return material;
        }

        public Material Emissive(string key, Color color, Color emission, float smoothness = 0.6f, float metallic = 0f)
        {
            if (_cache.TryGetValue(key, out Material cached)) return cached;

            var material = new Material(_emissiveTemplate) { name = key };
            SetColor(material, color);
            SetFloat(material, "_Smoothness", smoothness);
            SetFloat(material, "_Glossiness", smoothness);
            SetFloat(material, "_Metallic", metallic);
            material.EnableKeyword("_EMISSION");
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            if (material.HasProperty("_EmissionColor")) material.SetColor("_EmissionColor", emission);
            _cache.Add(key, material);
            return material;
        }

        public Material Particle(string key, Texture texture, Color tint)
        {
            if (_cache.TryGetValue(key, out Material cached)) return cached;
            var material = new Material(_particleTemplate) { name = key };
            material.mainTexture = texture;
            SetColor(material, tint);
            if (material.HasProperty("_TintColor")) material.SetColor("_TintColor", tint);
            _cache.Add(key, material);
            return material;
        }

        private static void SetColor(Material material, Color color)
        {
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        }

        private static void SetFloat(Material material, string property, float value)
        {
            if (material.HasProperty(property)) material.SetFloat(property, value);
        }

        /// <summary>Additive transparent blending for URP Particles/Unlit (also used by the editor setup).</summary>
        public static void ConfigureAdditive(Material material)
        {
            if (material.HasProperty("_Surface")) material.SetFloat("_Surface", 1f);
            if (material.HasProperty("_Blend")) material.SetFloat("_Blend", 2f);
            if (material.HasProperty("_SrcBlend")) material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (material.HasProperty("_DstBlend")) material.SetFloat("_DstBlend", (float)BlendMode.One);
            if (material.HasProperty("_ZWrite")) material.SetFloat("_ZWrite", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
        }
    }

    /// <summary>Small procedural textures so the prototype needs no imported art.</summary>
    public static class ProceduralTextures
    {
        private static Texture2D _tigerFur;
        private static Texture2D _dirt;
        private static Texture2D _grass;
        private static Texture2D _bark;
        private static Texture2D _rock;
        private static Texture2D _leaves;
        private static Texture2D _softDot;
        private static Texture2D _planks;

        public static Texture2D TigerFur => _tigerFur != null ? _tigerFur : (_tigerFur = CreateTigerFur());
        public static Texture2D Dirt => _dirt != null ? _dirt : (_dirt = CreateNoise("Dirt", new Color(0.45f, 0.33f, 0.21f), new Color(0.62f, 0.48f, 0.32f), 6f, 0.25f));
        public static Texture2D Grass => _grass != null ? _grass : (_grass = CreateNoise("Grass", new Color(0.16f, 0.32f, 0.10f), new Color(0.32f, 0.52f, 0.16f), 10f, 0.35f));
        public static Texture2D Bark => _bark != null ? _bark : (_bark = CreateBark());
        public static Texture2D Rock => _rock != null ? _rock : (_rock = CreateNoise("Rock", new Color(0.32f, 0.32f, 0.30f), new Color(0.58f, 0.57f, 0.52f), 8f, 0.2f));
        public static Texture2D Leaves => _leaves != null ? _leaves : (_leaves = CreateNoise("Leaves", new Color(0.07f, 0.24f, 0.07f), new Color(0.22f, 0.48f, 0.12f), 14f, 0.5f));
        public static Texture2D SoftDot => _softDot != null ? _softDot : (_softDot = CreateSoftDot());
        public static Texture2D Planks => _planks != null ? _planks : (_planks = CreatePlanks());

        private static Texture2D NewTexture(string name, int width, int height)
        {
            return new Texture2D(width, height, TextureFormat.RGBA32, true)
            {
                name = name,
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear,
                anisoLevel = 2
            };
        }

        private static Texture2D CreateNoise(string name, Color dark, Color light, float scale, float speckle)
        {
            const int size = 128;
            Texture2D texture = NewTexture(name, size, size);
            var pixels = new Color32[size * size];
            float offset = name.GetHashCode() % 1000;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float v = y / (float)size;
                    float n = TileablePerlin(u, v, scale, offset) * 0.7f + TileablePerlin(u, v, scale * 4f, offset + 50f) * 0.3f;
                    float s = Hash(x, y, name.Length) < speckle * 0.25f ? 0.15f : 0f;
                    pixels[y * size + x] = Color.Lerp(dark, light, Mathf.Clamp01(n + s));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }

        private static Texture2D CreateTigerFur()
        {
            const int width = 256;
            const int height = 128;
            Texture2D texture = NewTexture("TigerFur", width, height);
            var pixels = new Color32[width * height];
            Color orange = new Color(0.86f, 0.42f, 0.08f);
            Color deepOrange = new Color(0.72f, 0.30f, 0.05f);
            Color cream = new Color(0.95f, 0.90f, 0.80f);
            Color stripe = new Color(0.06f, 0.04f, 0.03f);

            for (int y = 0; y < height; y++)
            {
                float v = y / (float)height;
                for (int x = 0; x < width; x++)
                {
                    float u = x / (float)width;
                    // Primitive UVs wrap U around the shape and run V along its length: stripes vary along V.
                    float wobble = Mathf.Sin(u * Mathf.PI * 6f) * 0.03f + (TileablePerlin(u, v, 5f, 3f) - 0.5f) * 0.08f;
                    float band = Mathf.Sin((v + wobble) * Mathf.PI * 2f * 7f);
                    float stripeMask = Mathf.SmoothStep(0.55f, 0.8f, band);
                    // Stripes taper off on the belly side (u around 0.75).
                    float belly = Mathf.Clamp01(1f - Mathf.Abs(u - 0.75f) * 6f);
                    Color fur = Color.Lerp(deepOrange, orange, TileablePerlin(u, v, 12f, 7f));
                    fur = Color.Lerp(fur, cream, belly * 0.85f);
                    fur = Color.Lerp(fur, stripe, stripeMask * (1f - belly * 0.9f));
                    pixels[y * width + x] = fur;
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }

        private static Texture2D CreateBark()
        {
            const int size = 64;
            Texture2D texture = NewTexture("Bark", size, size);
            var pixels = new Color32[size * size];
            Color dark = new Color(0.20f, 0.13f, 0.08f);
            Color light = new Color(0.42f, 0.30f, 0.19f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float v = y / (float)size;
                    float streak = Mathf.Abs(Mathf.Sin((u + TileablePerlin(u, v, 3f, 9f) * 0.2f) * Mathf.PI * 10f));
                    pixels[y * size + x] = Color.Lerp(dark, light, streak * 0.8f + TileablePerlin(u, v, 8f, 2f) * 0.2f);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }

        private static Texture2D CreatePlanks()
        {
            const int size = 64;
            Texture2D texture = NewTexture("Planks", size, size);
            var pixels = new Color32[size * size];
            Color dark = new Color(0.30f, 0.19f, 0.10f);
            Color light = new Color(0.58f, 0.40f, 0.22f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float v = y / (float)size;
                    bool seam = (y % 16) < 1;
                    float grain = TileablePerlin(u * 0.3f, v, 16f, 4f);
                    pixels[y * size + x] = seam ? dark * 0.7f : Color.Lerp(dark, light, 0.4f + grain * 0.6f);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }

        private static Texture2D CreateSoftDot()
        {
            const int size = 32;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "SoftDot",
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size - 0.5f;
                    float dy = (y + 0.5f) / size - 0.5f;
                    float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy) * 2f);
                    a *= a;
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        /// <summary>Perlin noise that tiles on the unit square.</summary>
        private static float TileablePerlin(float u, float v, float scale, float offset)
        {
            float a = Mathf.PerlinNoise(u * scale + offset, v * scale + offset);
            float b = Mathf.PerlinNoise((u - 1f) * scale + offset, v * scale + offset);
            float c = Mathf.PerlinNoise(u * scale + offset, (v - 1f) * scale + offset);
            float d = Mathf.PerlinNoise((u - 1f) * scale + offset, (v - 1f) * scale + offset);
            return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
        }

        private static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + seed * 2147483647;
                h = (h ^ (h >> 13)) * 1274126177;
                return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
            }
        }
    }
}
