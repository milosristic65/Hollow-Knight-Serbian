using System;
using TeamCherry.Localization;
using UnityEngine;

namespace HollowKnightSerbian
{
    /// <summary>
    /// Periodically re-applies the runtime replacements to objects that get loaded
    /// after the mod initializes. Fonts, language strings and the title logo are
    /// handled by hooks; this only catches legacy uGUI text created later at
    /// runtime and a title sprite atlas that finished binding after scene load.
    /// </summary>
    internal sealed class SerbianRuntime : MonoBehaviour
    {
        private const float ScanInterval = 2f;

        private float _nextScan;

        private bool _hasLanguage;
        private LanguageCode _lastLanguage;

        private void Update()
        {
            RefreshTextIfLanguageChanged();

            float now = Time.unscaledTime;

            if (now < _nextScan)
            {
                return;
            }

            _nextScan = now + ScanInterval;

            // Fonts and the title logo are handled by hooks and scene loads; this
            // only catches legacy uGUI text created later and a title atlas that
            // finished binding after the scene was loaded.
            SerbianContent.PatchLegacyFonts();
            SerbianContent.PatchMenuTitles();
        }

        /// <summary>
        /// The main menu builds its labels before the mod is initialized, so they
        /// still hold the vanilla language. Re-running the game's own localization
        /// refresh makes every subscribed label ask Language.Get again, which now
        /// returns the Serbian entries. Also covers the language being restored
        /// from the save file after the mod loaded.
        /// </summary>
        private void RefreshTextIfLanguageChanged()
        {
            GameManager manager = GameManager.instance;

            if (manager == null)
            {
                return;
            }

            LanguageCode current = Language.CurrentLanguage();

            if (current == LanguageCode.N || (_hasLanguage && current == _lastLanguage))
            {
                return;
            }

            _hasLanguage = true;
            _lastLanguage = current;

            try
            {
                manager.RefreshLocalization();
            }
            catch (Exception ex)
            {
                Debug.LogError("[HollowKnightSerbian] Failed to refresh localized text: " + ex);
            }
        }
    }
}
