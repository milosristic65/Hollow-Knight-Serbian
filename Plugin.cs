using Modding;
using On;
using TeamCherry.Localization;
using TMProOld;
using UnityEngine;
using UnityEngine.UI;

namespace HollowKnightSerbian
{
    public class Plugin : Mod
    {
        public Plugin() : base("Hollow Knight Serbian")
        {
        }

        public override string GetVersion()
        {
            return "0.9.1";
        }

        public override void Initialize()
        {
            Log("Hollow Knight Serbian initialized.");

            SerbianContent.LoadLanguages();

            ModHooks.LanguageGetHook += OnLanguageGet;
            On.TMProOld.TMP_FontAsset.ReadFontDefinition += OnReadFontDefinition;
            On.MenuStyleTitle.SetTitle += OnMenuStyleTitleSetTitle;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;

            SerbianContent.PatchLoadedFontAssets();

            GameObject obj = new GameObject("SerbianTranslationCredits");
            UnityEngine.Object.DontDestroyOnLoad(obj);
            obj.AddComponent<SerbianRuntime>();
            obj.AddComponent<TranslationCredit>();
        }

        private static string OnLanguageGet(string key, string sheetTitle, string orig)
        {
            if (Language.CurrentLanguage() == LanguageCode.FR)
            {
                string value;

                if (SerbianContent.TryGet(sheetTitle, key, out value))
                {
                    return value;
                }
            }

            return orig;
        }

        private static void OnReadFontDefinition(
            On.TMProOld.TMP_FontAsset.orig_ReadFontDefinition orig,
            TMP_FontAsset self)
        {
            SerbianContent.PatchFontAsset(self);
            orig(self);
        }

        private static void OnMenuStyleTitleSetTitle(
            On.MenuStyleTitle.orig_SetTitle orig,
            MenuStyleTitle self,
            int index)
        {
            orig(self, index);

            if (self != null && self.Title != null)
            {
                SerbianContent.TryPatchSprite(self.Title.sprite);
            }
        }

        private static void OnSceneLoaded(
            UnityEngine.SceneManagement.Scene scene,
            UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            SerbianContent.PatchLoadedTitleTextures();
            SerbianContent.PatchLegacyFonts();
        }
    }

    public class TranslationCredit : MonoBehaviour
    {
        private bool created;

        private void Update()
        {
            if (created)
                return;

            UIManager ui = UnityEngine.Object.FindObjectOfType<UIManager>();

            if (ui == null || ui.mainMenuScreen == null)
                return;

            Transform parent = ui.mainMenuScreen.transform;

            if (parent.Find("TranslationCredit") != null)
            {
                created = true;
                return;
            }

            Text source = parent.GetComponentInChildren<Text>(true);

            if (source == null)
                return;

            CreateCredits(parent, source);
            created = true;
        }

        private void CreateCredits(Transform parent, Text source)
        {
            GameObject obj = new GameObject(
                "TranslationCredit",
                typeof(RectTransform)
            );

            obj.layer = source.gameObject.layer;
            obj.transform.SetParent(parent, false);

            Text text = obj.AddComponent<Text>();

            text.text = "Prevod: Nikola Dulić\nObrada: Miloš Ristić";
            text.font = SerbianContent.ReplaceLegacyFont(source.font);
            text.fontSize = 30;
            text.color = Color.white;
            text.alignment = TextAnchor.LowerLeft;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;

            obj.AddComponent<LayoutElement>().ignoreLayout = true;

            RectTransform rect = obj.GetComponent<RectTransform>();

            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.zero;
            rect.pivot = Vector2.zero;
            rect.anchoredPosition = new Vector2(60f, 140f);
            rect.sizeDelta = new Vector2(400f, 80f);
        }
    }
}
