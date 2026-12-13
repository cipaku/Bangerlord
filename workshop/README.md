# Publishing Bangerlord to the Steam Workshop

The game ships an official uploader, `TaleWorlds.MountAndBlade.SteamWorkshop.exe`
(found in `bin\Win64_Shipping_Client`). This folder contains ready-made config
files for it plus double-click launcher scripts.

## One-time setup

1. Steam must be running and signed in.
2. Steam Cloud must be enabled for the game: Steam → right-click
   Mount & Blade II: Bannerlord → Properties → General → Steam Cloud.
3. The mod must be installed at `...\Mount & Blade II Bannerlord\Modules\Bangerlord`.
4. All `.bat` files default to the game being installed in
   `D:\Steam\steamapps\common\Mount & Blade II Bannerlord`. If your install is
   elsewhere, open the `.bat` in Notepad and edit the `set "GAME=..."` line
   (and the paths in the XML files).

## First publish

Double-click `Publish-Workshop.bat`. It fills in your game path and the featured
image, then calls the uploader with `WorkshopCreate.xml`. When it finishes:

- Open your Workshop item's page and set the title ("Bangerlord"), add
  screenshots, and edit the description if you like.
- Copy the Item ID from the page URL (`?id=1234567890`) for future updates.

## Future updates

1. Update the mod files in `Modules\Bangerlord` (new DLL etc.).
2. Open `WorkshopUpdate.xml` in Notepad and replace `PASTE_YOUR_ITEM_ID_HERE`
   with your Item ID (one time only); optionally edit the change notes.
3. Double-click `Update-Workshop.bat`.

## Notes

- Tags used: Utility / Native / Singleplayer. You can add a compatible-version
  tag (e.g. `<Tag Value="v1.5.7" />`) inside the `<Tags>` block — use the exact
  spelling listed on the Workshop's "Browse by Tag" section.
- If the console prints an endless stream of
  `Status: k_EItemUpdateStatusInvalid 0/0`, the upload may still have completed
  successfully — check the item page before retrying.
- The size shown on the Workshop page may differ from the module's real size;
  that is normal.
- **Warning:** do not run both Bangerlord and CoastalEmbark — they patch the
  same game methods and must not run together. Bangerlord supersedes
  CoastalEmbark.
