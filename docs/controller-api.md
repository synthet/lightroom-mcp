# Lightroom Controller API (Lightroom Desktop 9.x and 10.0)

Adobe's live-control channel for **Lightroom Desktop (cloud)**. TourBox Console uses it to read and write sliders, and its HUD reads values through it. This is not Lightroom Classic's Lua SDK; that is `lightroom-classic-mcp`.

**Authority:** Adobe's exported `LrControllerAPI_9.5.1.html` (saved locally in [vendor/](vendor/README.md) on 2026-11-07; gitignored). Where this page and that file disagree, the file wins. Evidence labels:

- **[D]** documented in LrControllerAPI_9.5.1.html
- **[L]** observed live through lightroom-mcp: on 2026-11-07 (Lightroom 9.5.1, DSC_8750 open) unless a section gives another date and version

- **[E]** text embedded in `lightroom.exe` 9.5.1
- **[T]** observed in TourBox's log (`%APPDATA%\TourBox Console\tourbox.log`)
- **[I]** inferred, unconfirmed

## Enabling it

- **Turn it on:** Preferences > Interface > **Enable external controllers**, then restart Lightroom. The pref key is `ExternalControllers_enabled` in `%APPDATA%\Adobe\Lightroom CC\Preferences\Lightroom CC Preferences.agprefs` [E].
- **Find the port:** it's written to `%LOCALAPPDATA%\Adobe\Lightroom CC\Connections\connections.json`, e.g. `{"port":7682}`. 7682 is the default; another port is used when it's taken [E][T].
- **Export the full docs:** Preferences > Interface shows "Developers: hold … to access API documentation", which writes `LrControllerAPI_<ver>.html` to temp [E].

## Protocol [E]

```json
{ "requestId": "<guid>", "object": "<object handle>", "message": "<operation>", "params": [ ... ] }
{ "requestId": "<request guid>", "success": true, "response": ... }
```

- **Object handle:** messages go to the root object when `object` is omitted. TourBox sends `setValue` with no `object` [T].
- **Several responses per request:** "Each request can be served by one or many responses". `ControllerClient` completes a call on the first response and raises later ones as `Pushed` events, which is how observer notifications arrive [I].
- **Register first:** `{"object": null, "message": "register", "params": ["<appName>", "<appVersion>", "<optional clientGUID>"]}`. The first time, Lightroom shows an approval dialog, then replies `[clientGUID, lightroomVersion]`, e.g. `["<client guid>","9.5.1"]` [E][T]. Sending the same GUID later skips the dialog. lightroom-mcp stores it in `%LOCALAPPDATA%\LightroomMcp\client.json` and never returns it from tools.
- **Close:** `{"object": "<handle>", "message": "close", "params": []}` closes an object [E].

## Messages

| Message | Params → response | Status |
|---|---|---|
| `getRange` | `[param]` → `[min, max, precision, smallIncrement, largeIncrement]`, e.g. Exposure `[-4,4,2,0.025,0.0825]` | [T] |
| `getValue` | `[param]` → `[value]` as a float, e.g. `-10.000000149011612`; round it | [T] |
| `setValue` | `[param, value]` | [T] |
| `addAdjustmentChangeObserver` | `[param?]` → `{}` | [T] |
| `getParameterNames`, `getPanelNames`, `getParameterType`, `getLabel`, `getDefault`, `increment`, `decrement`, `resetToDefault`, `resetAllDevelopAdjustments`, `setImageSettingsXMP`, `setAutoTone`, `setWhiteBalance`, `setUpright`, `toggleHDR`, `runEnhance`, `getPresetIDs`, `applyPreset`, `getProfileIDs`, `applyProfile`, `selectTool`, `getSelectedTool`, `startTracking`, `stopTracking`, `setMultipleAdjustmentThreshold`, `undo`, `redo`, `renderImage`, `nextPhoto`, `previousPhoto` | — | [E] names only |
| Masking: `getMaskTypes`, `createMaskGroup`, `addMaskComponent`, `subtractMaskComponent`, `intersectMaskComponent`, `selectMaskGroup`, `selectMaskComponent` (1-based, or `"-1"`/`"+1"`), `renameMaskGroup`, `duplicateMaskGroup`, `invertMaskGroup`, `deleteMaskGroup`, `getMaskGroupName` | — | [E] names only |
| Current photo: `getActiveImageName`, `getActivePhotoId`, `getLibraryImageId` | — | [E] names only; lr-mcp probes them in order |

These are Lua names in `lightroom.exe`. The exported doc [D] settles most of them:

- **Documented:** `showView` ("loupe", "square_grid", "compare", "dynamic_grid"), `renderImage` ("base64" | "filepath"), `openImage`, `setImageSettingsXMP`, `resetToOpen`, `selectTool` ("loupe", "crop", "heal", "whiteBalance", "masking", "upright"), all masking calls (`getMaskGroupName()` with no index returns the **selected** group), `getRating` / `getColorLabel` / `getFlag`, `undo` / `redo`, `startTracking` / `stopTracking`, `setMultipleAdjustmentThreshold` (default 0.5 s), and the setters for rating, labels and flags.
- **Not documented:** any current-photo getter (`getActiveImageName`, `getActivePhotoId`, `getLibraryImageId`). Live, they return nothing [L]. **The current photo comes from the main window title instead**: `Lightroom - DSC_8750-DxO_DeepPRIME XD3.dng` [L].
- **Not documented:** any save call. `lr_save` uses `showView("square_grid")`, the Grid trip that made Lightroom save in the GUI session, and succeeds only if a new settings file appears. Confirmed live on Lightroom 10.0 [L].

## Live observations [L]

- `lr_connect` registered, and returned version 9.5.1 on port 7682.
- **Ranges are the controller's own scale, not the XMP's.** `Exposure2012` is -5..5 (small step 0.1). **`Temperature` is 0..100 and read 33.5 for a photo saved at 5350 K**, so Kelvin values are refused as a unit mismatch instead of clamped. `Contrast2012` and `Shadows2012` are -100..100 (step 10 is the *large* increment Lightroom reports as small).
- `LocalExposure2012` reads null while the selected tool is `loupe`: `Local*` ids need Masking active and a mask selected.
- `getSelectedTool` → `["loupe"]`, `getWhiteBalanceModel` → `["absolute"]`, `appVersionString` → `["9.5.1"]`.

**Parameter ids** are Camera Raw names: `Exposure2012`, `Contrast2012`, `Highlights2012`, `Shadows2012`, `Whites2012`, `Blacks2012`, `Temperature`, `Tint`, `Vibrance`, `Saturation`, `Texture`, `Clarity2012`, `Dehaze`, and so on.

**Mask ids** apply to the **selected** mask: `LocalExposure2012` (-4..4), and `LocalContrast2012`, `LocalShadows2012`, `LocalTemperature`, `LocalTexture` and the rest (-100..100) [T].

### Lightroom 10.0, 2026-11-23 [L]

From one live editing run on a freshly imported raw file at default settings.

- **Writes and saves work.** `setValue` with read-back worked for 22 globals and two masks' `Local*` ids. `lr_save` (the Grid trip) wrote a new settings file within about 1 s, and `lr_verify_saved` passed with 32 values and a current catalog revision.
- **`createMaskGroup("smart_selection_subject")` does nothing.** It returns `{}` and no mask appears. Create the AI Subject mask with one click on the Masking panel's **Subject** button, then use the API for the rest.
- **`createMaskGroup("radial_gradient")` can't place the radial.** It adds a group ("Mask 1") with no position, and Lightroom discards that group as soon as another mask is selected. The API has no dedicated geometry setter, so radial and brush masks need the GUI for now; `setImageSettingsXMP` is untested for this.
- **These work:** `renameMaskGroup`, `duplicateMaskGroup` (the copy is named `<name> Copy` and is selected afterwards), `invertMaskGroup` (saved as `MaskInverted="true"` on the copied `Mask/Image`), `selectMaskGroup` and `getMaskGroupName`.
  - `getMaskGroupName` returns `{}` until at least one mask exists.
- **Mask order:** index 1 is the **newest** group. Selecting an index past the end leaves the selection unchanged, so confirm the name before every `Local*` write.
- **Crop:** the ids are lowercase `cropLeft`, `cropRight`, `cropTop` and `cropBottom`, given as edge coordinates from 0 to 1 (an uncropped frame reads 0 / 1 / 0 / 1). A DxO `CropRect {x, y, w, h}` maps to `cropLeft = x` and `cropRight = x + w`.
- **Two sliders can't be read:** `getValue` fails for `LuminanceNoiseReductionDetail` and `ColorNoiseReductionDetail`, even in Edit with Luminance NR above 0. Their defaults are 50.
- **The window title can go missing:** the main window went hidden once during the Grid trip, which removed the title, so the current photo couldn't be read. win-gui-mcp's `set_window_state` with `restore` brought both back.
- **Renders:** `renderImage("filepath")` returned a 1096×1370 JPEG for a 4:5 crop. That's a preview size, not an export.
- `appVersionString` → `["10.0"]`. Mask types: `smart_selection_subject`, `_background`, `_sky`, `_object`, `_landscape`, `_skin`, `_people`, then `local_brush`, `linear_gradient`, `radial_gradient`, `color_range`, `lum_range`, `depth_range`.

## Things that bit us

- **Edits aren't saved immediately.** Lightroom Desktop writes settings when you leave the photo, for example to Grid view. API read-back only proves the live value. `lr_verify_saved` checks the saved XMP and the catalog. `showView("square_grid")` triggers a save (`lr_save`); whether a write alone ever saves is open, see [LIVE_CHECKLIST.md](LIVE_CHECKLIST.md).
- **TourBox writes too.** On 2026-11-07 at 13:58:27, TourBox sent `setValue LocalExposure2012 -0.25` [T]; it was the "unexplained" −0.25 in a GUI session. lr-mcp refuses writes while `TourBox Console.exe` runs, unless `allowExternalControllers: true` is passed.
- **Two clients can be connected at once:** connecting and reading worked while TourBox Console was running (2026-11-07) [L]. Long sessions side by side are untested; see check 7 in [LIVE_CHECKLIST.md](LIVE_CHECKLIST.md).

## Saved state

- **Settings files:** `%LOCALAPPDATA%\Adobe\Lightroom CC\Data\<catalog-id>\settings\<sha256>` are plain XMP. Mask (`Correction`) values are stored as `LocalExposure2012` = EV ÷ 4, and every other `Local*` = slider ÷ 100. `XmpCrsParser` returns slider units.
- **Catalog:** `Managed Catalog.mcat` is SQLite with `docs` and `revs` tables, and revision content is a binary encoding. A current, winning revision whose content contains the settings file's SHA-256 proves the catalog points at it. `CatalogReader` byte-searches a temp copy and never opens the live file.
