# Warframe Relic Helper

A lightweight, safe, and fast WPF overlay for Warframe that scans Void Relic reward screens using OCR and displays live Platinum prices and Ducat values from **Warframe Market**.

## ✨ Features

* **100% Safe & Passive:** Uses screen capture and native Windows OCR (`Windows.Media.Ocr`). Does not read game memory or touch game files (`EE.log` is completely untouched).
* **Platinum & Ducat Values:** Displays both live Platinum market prices and Baro Ki'Teer Ducat values side-by-side, plus automatic detection of untradeable **Forma Blueprints**.
* **Anti-Manipulation Pricing:** Averages the top 3 lowest online in-game sell orders to protect against fake price-fixing listings.
* **Instant Results:** Parallel API requests with built-in rate limiting (`SemaphoreSlim`) and a 10-minute in-memory price cache (`ConcurrentDictionary`) for zero-delay repeat drops.
* **Resolution & DPI Independent:** Dynamically scales capture regions to any screen resolution (1080p, 1440p, 4K, Ultrawide) and Windows DPI scaling.
* **Smart Name Matching:** Uses tag-based API filtering and fuzzy string matching (`FuzzySharp`) to accurately identify Prime parts even if OCR misreads a character.
* **Click-Through Overlay:** Stays on top of the game without blocking mouse clicks.

## ⌨️ Hotkeys

| Shortcut | Action |
| :--- | :--- |
| **F9** | Scan current relic rewards and display prices & ducats |
| **F8** | Show / Hide the overlay panel |
| **Shift + F8** | Close the application |

## 📋 Prerequisites

1. **OS:** Windows 10 or Windows 11.
2. **.NET Runtime:** .NET 8.0 Desktop Runtime (or matching target framework).
3. **WebView2 Runtime:** Microsoft Edge WebView2 (pre-installed on most Windows 10/11 systems).
4. **Windows English Language Pack:** Required for `Windows.Media.Ocr` (`en-US` OCR support must be installed in *Windows Settings -> Time & Language -> Language*).
5. **Warframe Settings:**
   * Game language must be set to **English**.
   * Display mode must be set to **Borderless Fullscreen** or **Windowed** (overlays cannot render over Exclusive Fullscreen).

## 🚀 Getting Started

1. Launch **Warframe Relic Helper**.
2. Wait a few seconds for the initial database sync with Warframe Market (if a Cloudflare verification checkbox appears inside the window, click it once).
3. Once the status says `Check was done!`, the window becomes transparent to clicks.
4. Run a Void Fissure mission in Warframe. When the reward selection screen appears, press **F9**.
5. Press **F8** anytime to hide the overlay while playing, or **Shift + F8** to exit.

## 🏗️ Building from Source

```bash
git clone https://github.com/Kolobok900/WarframeRelicHelper.git
cd WarframeRelicHelper
dotnet build -c Release
```

## 🛠️ Built With

* **C# / WPF** (.NET) with **Microsoft.Extensions.DependencyInjection**
* **Windows.Media.Ocr** — Native hardware-accelerated optical character recognition
* **WebView2** — Session & cookie initialization
* **FuzzySharp** — Levenshtein distance fuzzy matching
* **Warframe Market API v2** — Live in-game seller pricing & Ducat data

## ⚠️ Disclaimer

This project is an independent fan-made tool and is not affiliated with, endorsed, or sponsored by Digital Extremes or Warframe Market.