# lightroom-mcp errors

lightroom-mcp returns the WinGuiMcp error envelope ([win-gui-mcp/docs/errors.md](../../win-gui-mcp/docs/errors.md)) and uses its codes (`InvalidArgument`, `Timeout`, `WindowGone`, `CaptureFailed`, `InternalError`, plus the scenario codes), with these additions:

| Code | When | Recovery |
|---|---|---|
| `ControllerUnavailable` | No `connections.json`, nothing listening on the port, or the connection dropped | Start Lightroom Desktop and enable Preferences > Interface > Enable external controllers, then restart it |
| `ApprovalPending` | `register` got no answer: Lightroom is showing its Allow dialog | Click Allow in Lightroom, then call `lr_connect` again |
| `ApprovalDenied` | Lightroom refused the registration | Re-run `lr_connect` and allow it |
| `ControllerCallFailed` | Lightroom answered `success: false`, or `lr_set_values` couldn't read the current value of one or more ids. It then lists every unreadable id in `details.unreadable` and writes nothing; `dryRun` fails the same way | Check the message name and params (`lr_call`); is a photo open in Edit? Leave out the ids it lists, then retry |
| `UnknownParameter` | `getRange` failed for an id | Use Camera Raw ids (`Exposure2012`, `LocalShadows2012`); see `lr_list_parameters` |
| `ConfirmationRequired` | A write without `confirmed: true` | Preview with `dryRun`, get approval, then resend |
| `PhotoMismatch` | `expectedPhoto` missing or different from the current photo, or Lightroom didn't report the photo | Check `lr_get_status`. Use `skipPhotoCheck` only after confirming the photo on screen. If `lr_get_status` doesn't list the main window, it went hidden and took its title with it: win-gui-mcp's `set_window_state` with `restore` on the last known handle brings it back, then retry |
| `ExternalControllerActive` | TourBox Console is running | Close it, or pass `allowExternalControllers: true` and leave the device alone |
| `ReadbackRequired` | An earlier write's outcome is unknown (`lr_set_values` or a writing `lr_call` timed out or lost the connection). `details.pending` lists the ids still to read back | Call `lr_get_values` for the ids in `details.pending`; an id that reads back empty doesn't count |
| `ReadbackMismatch` | A value didn't read back as written | Check the selected mask and other controllers; read the values and retry |
| `SettingsNotFound` | No settings folder or file | Has Lightroom saved anything yet? Leave the photo to make it save |
| `SaveUnverified` | No file saved since `sinceUtc`, a value differs, or the catalog doesn't reference the file | Make Lightroom save (leave the photo), then verify again |
