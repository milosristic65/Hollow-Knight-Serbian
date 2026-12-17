# Hollow Knight Serbian

Translation of [Hollow Knight](https://store.steampowered.com/app/367520/Hollow\_Knight/) to Serbian language.
<br/>
Replaces French language with Serbian.

## Dependency

Choose one:

[HK Modding API](https://github.com/hk-modding/api) (original)<br/>
[HK Modding API - HideUI Fork](https://github.com/milosristic65/HK-ModdingAPI-HideUI)

## Required Game Version

Hollow Knight v1.5.12620

## Post Installation

Choose "Srpski" in Game Settings -> Language.

## Contributors

Translation: Nikola Dulić

## Project layout

```
HollowKnightSerbian/
├── HollowKnightSerbian.csproj
├── Plugin.cs                      # Mod entry point: hooks language/TMP/title, starts runtime, adds TranslationCredit
├── SerbianContent.cs              # Runtime injection logic: sheets, TMP glyphs/atlas, title texture, legacy font, payload loading
├── SerbianRuntime.cs              # MonoBehaviour: refreshes localized text, re-scans legacy fonts and menu titles
├── Languages/                     # 36 Serbian language XML sheets
├── Payload/                       # 3 gzip payloads: perforated atlas, title DXT5, modified Perpetua TTF
└── Properties/
       └── AssemblyInfo.cs  

```

## License

Source code: MIT License

Translation: Copyright © 2026 Nikola Dulić.
All rights reserved.
