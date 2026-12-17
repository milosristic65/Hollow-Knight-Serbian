using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using System.Xml;
using TMProOld;
using UnityEngine;
using UnityEngine.UI;

namespace HollowKnightSerbian
{
    /**
     * Holds the Serbian replacement assets (language sheets, TTF font, TMP font atlas
     * and title logo) and applies them to the already-loaded vanilla objects at runtime.
     */
    public static class SerbianContent
    {
        private const string TAG = "[HollowKnightSerbian] ";
        private const string TITLE_TEXTURE_NAME = "sactx-0-2048x2048-DXT5|BC3-Title-d97c26d8";
        private const string ATLAS_PAYLOAD = "perpetua_atlas.alpha.gz";
        private const string TITLE_PAYLOAD = "title.dxt5.gz";
        private const string FONT_PAYLOAD = "Perpetua.bundle.gz";

        // Glyph ids replaced in the vanilla Perpetua SDF fonts.
        private static readonly Dictionary<int, int> GlyphRemap = new Dictionary<int, int>
        {
            { 0x00C2, 0x010C }, // Â -> Č
            { 0x00C9, 0x0106 }, // É -> Ć
            { 0x00D0, 0x0110 }, // Ð -> Đ
            { 0x00E2, 0x010D }, // â -> č
            { 0x00E9, 0x0107 }, // é -> ć
            { 0x00F0, 0x0111 }, // ð -> đ
        };

        private static readonly FieldInfo GlyphListField = typeof(TMP_FontAsset).GetField("m_glyphInfoList", BindingFlags.Instance | BindingFlags.NonPublic);

        private static readonly FieldInfo CharacterDictionaryField = typeof(TMP_FontAsset).GetField("m_characterDictionary", BindingFlags.Instance | BindingFlags.NonPublic);

        private static readonly Dictionary<string, Dictionary<string, string>> Sheets = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);

        private static bool _sheetsLoaded;

        private static Texture2D _fontAtlasSource;
        private static readonly HashSet<int> PatchedFontAtlases = new HashSet<int>();

        private static Texture2D _titleSource;
        private static readonly HashSet<int> PatchedTitleTextures = new HashSet<int>();

        private static Font _replacementFont;
        private static AssetBundle _replacementFontBundle;
        private static bool _replacementFontFailed;

        public static Font ReplacementFont
        {
            get
            {
                if (_replacementFont == null && !_replacementFontFailed)
                {
                    CreateReplacementFont();
                }

                return _replacementFont;
            }
        }

        #region Language

        public static void LoadLanguages()
        {
            if (_sheetsLoaded)
            {
                return;
            }

            _sheetsLoaded = true;

            try
            {
                Assembly assembly = typeof(SerbianContent).Assembly;

                foreach (string resource in assembly.GetManifestResourceNames())
                {
                    if (!resource.EndsWith(".xml", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    // Resource names look like "<RootNamespace>.Languages.FR_General.xml",
                    // file names themselves never contain a dot besides the extension.
                    string stem = resource.Substring(0, resource.Length - 4);
                    int separator = Math.Max(stem.LastIndexOf('.'), stem.LastIndexOf('/'));
                    string file = stem.Substring(separator + 1);

                    if (!file.StartsWith("FR_", StringComparison.Ordinal) || file.Length <= 3)
                    {
                        continue;
                    }

                    string sheet = file.Substring(3);

                    using (Stream stream = assembly.GetManifestResourceStream(resource))
                    {
                        if (stream == null)
                        {
                            continue;
                        }

                        using (var reader = new StreamReader(stream, Encoding.UTF8))
                        {
                            Sheets[sheet] = ParseSheet(reader.ReadToEnd());
                        }
                    }
                }

                Debug.Log(TAG + "Loaded " + Sheets.Count + " Serbian language sheets.");
            }
            catch (Exception ex)
            {
                Debug.LogError(TAG + "Failed to load Serbian language sheets: " + ex);
            }
        }

        /**
         * Mirrors TeamCherry.Localization.Language.DoSwitch's XML parsing so the values
         * are byte-for-byte identical to what the replaced assets would have produced.
         */
        private static Dictionary<string, string> ParseSheet(string xml)
        {
            var entries = new Dictionary<string, string>(StringComparer.Ordinal);

            using (var reader = XmlReader.Create(new StringReader(xml)))
            {
                while (reader.ReadToFollowing("entry"))
                {
                    reader.MoveToFirstAttribute();
                    string key = reader.Value;
                    reader.MoveToElement();

                    string value = reader.ReadElementContentAsString().Trim();
                    value = UnescapeXml(value);

                    entries[key] = value;
                }
            }

            return entries;
        }

        private static string UnescapeXml(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return value;
            }

            return value
                .Replace("&apos;", "'")
                .Replace("&quot;", "\"")
                .Replace("&gt;", ">")
                .Replace("&lt;", "<")
                .Replace("&amp;", "&");
        }

        public static bool TryGet(string sheet, string key, out string value)
        {
            value = null;
            if (string.IsNullOrEmpty(sheet) || string.IsNullOrEmpty(key))
            {
                return false;
            }

            Dictionary<string, string> entries;
            if (!Sheets.TryGetValue(sheet, out entries))
            {
                return false;
            }

            return entries.TryGetValue(key, out value);
        }

        #endregion

        #region TMP font atlas

        public static void PatchFontAsset(TMP_FontAsset font)
        {
            if (font == null) return;

            try
            {
                string name = font.name;
                if (string.IsNullOrEmpty(name) ||
                    name.IndexOf("perpetua", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    return;
                }

                if (GlyphListField != null)
                {
                    var glyphs = GlyphListField.GetValue(font) as IList;
                    if (glyphs != null)
                    {
                        for (int i = 0; i < glyphs.Count; i++)
                        {
                            var glyph = glyphs[i] as TMP_Glyph;
                            if (glyph == null) continue;

                            int newId;
                            if (GlyphRemap.TryGetValue(glyph.id, out newId))
                            {
                                glyph.id = newId;
                            }
                        }
                    }
                }

                Texture2D atlas = font.atlas;
                if (atlas == null && font.material != null)
                {
                    atlas = font.material.mainTexture as Texture2D;
                }

                PatchFontAtlas(atlas);
            }
            catch (Exception ex)
            {
                Debug.LogError(TAG + "Failed to patch TMP font asset: " + ex);
            }
        }

        /**
         * Called once after mod initialization: if TMP already built a font's glyph
         * dictionary before our hook was installed, discard it so it is rebuilt from
         * the remapped glyph list.
         */
        public static void PatchLoadedFontAssets()
        {
            try
            {
                TMP_FontAsset[] fonts = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();

                for (int i = 0; i < fonts.Length; i++)
                {
                    TMP_FontAsset font = fonts[i];
                    if (font == null) continue;


                    string name = font.name;
                    if (string.IsNullOrEmpty(name) ||
                        name.IndexOf("perpetua", StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        continue;
                    }

                    PatchFontAsset(font);

                    if (CharacterDictionaryField != null &&
                        CharacterDictionaryField.GetValue(font) != null)
                    {
                        CharacterDictionaryField.SetValue(font, null);
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogError(TAG + "Failed to patch already loaded font assets: " + ex);
            }
        }

        private static void PatchFontAtlas(Texture2D atlas)
        {
            if (atlas == null || atlas.width != 1024 || atlas.height != 1024 ||
                atlas.format != TextureFormat.Alpha8)
            {
                return;
            }

            int id = atlas.GetInstanceID();
            if (!PatchedFontAtlases.Add(id))
            {
                return;
            }

            try
            {
                if (_fontAtlasSource == null)
                {
                    var source = new Texture2D(1024, 1024, TextureFormat.Alpha8, false)
                    {
                        name = "Serbian Perpetua Atlas"
                    };

                    source.LoadRawTextureData(LoadPayload(ATLAS_PAYLOAD));
                    source.Apply(false, false);
                    _fontAtlasSource = source;
                }

                Graphics.CopyTexture(_fontAtlasSource, 0, 0, atlas, 0, 0);
                Debug.Log(TAG + "Patched TMP font atlas '" + atlas.name + "'.");
            }
            catch (Exception ex)
            {
                PatchedFontAtlases.Remove(id);
                Debug.LogError(TAG + "Failed to patch TMP font atlas: " + ex);
            }
        }

        #endregion

        #region Title logo

        public static void PatchLoadedTitleTextures()
        {
            if (!HasMenuTitle()) return;

            Texture2D[] textures = Resources.FindObjectsOfTypeAll<Texture2D>();
            for (int i = 0; i < textures.Length; i++)
            {
                Texture2D texture = textures[i];
                if (texture != null && IsTitleTexture(texture.name))
                {
                    PatchTitleTexture(texture, true);
                }
            }
        }

        private static bool HasMenuTitle()
        {
            MenuStyleTitle[] titles = Resources.FindObjectsOfTypeAll<MenuStyleTitle>();
            for (int i = 0; i < titles.Length; i++)
            {
                if (titles[i] != null)
                {
                    return true;
                }
            }

            return false;
        }

        /**
         * Re-checks the menu title sprites. The sprite atlas that backs the logo may
         * only be bound after the scene loaded, so this is polled cheaply while the
         * main menu is running.
         */
        public static void PatchMenuTitles()
        {
            try
            {
                MenuStyleTitle[] titles = Resources.FindObjectsOfTypeAll<MenuStyleTitle>();

                for (int i = 0; i < titles.Length; i++)
                {
                    MenuStyleTitle title = titles[i];

                    if (title != null && title.Title != null)
                    {
                        TryPatchSprite(title.Title.sprite);
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogError(TAG + "Failed to patch menu titles: " + ex);
            }
        }

        public static void TryPatchSprite(Sprite sprite)
        {
            if (sprite == null) return;

            try
            {
                PatchTitleTexture(sprite.texture, true);
            }
            catch (Exception ex)
            {
                Debug.LogError(TAG + "Failed to inspect title sprite: " + ex);
            }
        }

        private static bool IsTitleTexture(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return false;
            }

            return string.Equals(name, TITLE_TEXTURE_NAME, StringComparison.Ordinal) ||
                   (name.IndexOf("-Title-", StringComparison.Ordinal) >= 0 &&
                    name.IndexOf("2048x2048", StringComparison.Ordinal) >= 0);
        }

        private static void PatchTitleTexture(Texture2D texture, bool requireTitleName)
        {
            if (texture == null) return;

            if (requireTitleName && !IsTitleTexture(texture.name)) return;

            if (texture.width != 2048 || texture.height != 2048 || texture.format != TextureFormat.DXT5)
            {
                return;
            }

            int id = texture.GetInstanceID();
            if (!PatchedTitleTextures.Add(id))
            {
                return;
            }

            try
            {
                if (_titleSource == null)
                {
                    var source = new Texture2D(2048, 2048, TextureFormat.DXT5, false)
                    {
                        name = "Serbian Title Texture"
                    };

                    source.LoadRawTextureData(LoadPayload(TITLE_PAYLOAD));
                    source.Apply(false, false);
                    _titleSource = source;
                }

                Graphics.CopyTexture(_titleSource, 0, 0, texture, 0, 0);
                Debug.Log(TAG + "Patched title texture '" + texture.name + "'.");
            }
            catch (Exception ex)
            {
                PatchedTitleTextures.Remove(id);
                Debug.LogError(TAG + "Failed to patch title texture: " + ex);
            }
        }

        #endregion

        #region Perpetua font

        public static void PatchPerpetuaFont()
        {
            Font replacement = ReplacementFont;
            if (replacement == null) return;

            try
            {
                Text[] texts = Resources.FindObjectsOfTypeAll<Text>();
                for (int i = 0; i < texts.Length; i++)
                {
                    Text text = texts[i];
                    if (text == null) continue;

                    Font font = text.font;
                    if (font != null && font != replacement && IsVanillaPerpetua(font))
                    {
                        text.font = replacement;
                    }
                }

                TextMesh[] textMeshes = Resources.FindObjectsOfTypeAll<TextMesh>();
                for (int i = 0; i < textMeshes.Length; i++)
                {
                    TextMesh textMesh = textMeshes[i];
                    if (textMesh == null) continue;

                    Font font = textMesh.font;
                    if (font != null && font != replacement && IsVanillaPerpetua(font))
                    {
                        textMesh.font = replacement;

                        Renderer textRenderer = textMesh.GetComponent<Renderer>();
                        if (textRenderer != null && replacement.material != null)
                        {
                            textRenderer.sharedMaterial = replacement.material;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogError(TAG + "Failed to patch legacy fonts: " + ex);
            }
        }

        public static Font ReplaceLegacyFont(Font font)
        {
            if (font == null || !IsVanillaPerpetua(font))
            {
                return font;
            }

            return ReplacementFont ?? font;
        }

        private static bool IsVanillaPerpetua(Font font)
        {
            return font != null && string.Equals(font.name, "Perpetua", StringComparison.OrdinalIgnoreCase);
        }

        private static void CreateReplacementFont()
        {
            try
            {
                // UGUI/TextMesh need a real serialized Unity font asset; a Font
                // constructed from a TTF file path at runtime is only a TMP source
                // in this Unity version and renders no glyphs for legacy Text.
                byte[] data = LoadPayload(FONT_PAYLOAD);
                AssetBundle bundle = AssetBundle.LoadFromMemory(data);

                if (bundle == null)
                {
                    _replacementFontFailed = true;
                    Debug.LogError(TAG + "Could not load the embedded Serbian Perpetua font bundle.");
                    return;
                }

                Font font = bundle.LoadAsset<Font>("serbian-perpetua");

                if (font == null)
                {
                    Font[] fonts = bundle.LoadAllAssets<Font>();
                    if (fonts != null && fonts.Length > 0)
                    {
                        font = fonts[0];
                    }
                }

                if (font == null)
                {
                    bundle.Unload(true);
                    _replacementFontFailed = true;
                    Debug.LogError(TAG + "The Serbian Perpetua font bundle contains no Font asset.");
                    return;
                }

                font.name = "Perpetua";
                _replacementFontBundle = bundle;
                _replacementFont = font;
                Debug.Log(TAG + "Loaded Serbian Perpetua font from embedded bundle.");
            }
            catch (Exception ex)
            {
                _replacementFontFailed = true;
                Debug.LogError(TAG + "Failed to create the Serbian Perpetua font: " + ex);
            }
        }

        #endregion

        #region Payloads

        private static byte[] LoadPayload(string fileName)
        {
            Assembly assembly = typeof(SerbianContent).Assembly;
            string resource = null;

            foreach (string name in assembly.GetManifestResourceNames())
            {
                if (name.EndsWith(fileName, StringComparison.OrdinalIgnoreCase) &&
                    name.Length > fileName.Length)
                {
                    char separator = name[name.Length - fileName.Length - 1];

                    if (separator == '.' || separator == '/')
                    {
                        resource = name;
                        break;
                    }
                }
            }

            if (resource == null)
            {
                throw new FileNotFoundException("Embedded payload not found: " + fileName);
            }

            using (Stream stream = assembly.GetManifestResourceStream(resource))
            {
                if (stream == null)
                {
                    throw new FileNotFoundException("Embedded payload could not be opened: " + resource);
                }

                using (var gzip = new GZipStream(stream, CompressionMode.Decompress))
                using (var output = new MemoryStream())
                {
                    gzip.CopyTo(output);
                    return output.ToArray();
                }
            }
        }

        #endregion
    }
}
