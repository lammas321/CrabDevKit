# 1.5.0
- Fixed mods randomly breaking on launch due to failed detours.
  - Patches are now always placed in memory close enough to the game's code to work, instead of sometimes ending up too far away.
  - Removed the DetourFailures check and its main menu prompt, as they're no longer needed.
- Custom scripts in asset bundles can now keep the values you give them in the Unity editor.
  - Add `[InjectSerializedFields]` to your MonoBehaviour to opt in. Public fields are included, use `[InjectedSerializeField]` for private ones.
  - Registering a class throws an exception if it has a field that Unity would save but that isn't supported, such as a managed array or List.
- Asset bundles can now use the game's own scripts and shaders.
  - They need a Unity project made by [CrabProjectGenerator](https://github.com/lammas321/CrabProjectGenerator).
  - Shaders are swapped for the game's own after an asset or scene loads.
- Fixed some crashes and bugs with custom classes registered through Unhollower.
  - Fields that use another custom class as their type no longer crash Unity.
  - Fields are now properly aligned, and their references are properly tracked by the garbage collector.
- CrabUi is finished, and now documented on GitHub!
  - Mods can add their own settings and categories to the game's settings and lobby creation menus.
  - Mods can make their own windows that look just like the settings menu.
  - Added textboxes, which can have several lines.
  - Added tooltips, which also show the rest of any text that was cut off.
  - Added grids of checkboxes or pictures, like the game's own map and mode selection.
  - Added small descriptions below a setting's label, and buttons at the bottom of a menu.
  - Added an event for updating a dropdown's options right before it opens.
  - Mods can add their own buttons to the main menu and pause menu.
  - Added an event for when the player switches tabs.
  - Mods can add tags, statuses, icons, colors and tooltips to the player list, and buttons and sliders to the window that opens from it.
  - Added headings, rows of text, slider steps and units, unbinding keys, and button colors.
  - Settings added by mods can be hidden, disabled and removed while the menu is open, and their categories can be hidden. The game's own can only be added to.
  - Menus, settings and the player list no longer jump back to the top when something in them changes.
  - Added IsCapturingInput, for mods to ignore their own keys while the player is typing or choosing a key.
- CrabDevKit now tells you in the log and on the main menu if its preloader is missing or from a different version.
- Changes that may affect existing mods:
  - FakeClients.Create now throws an exception if you aren't the lobby owner, instead of returning null.
  - DimensionalArrayUtil's ToManaged2D and FromManaged2D were replaced with separate methods for values, objects, and strings.
  - CrabUi was rewritten, so anything using the old version needs to be updated.

# 1.4.0
- Added ProtocolVersion to CrabNet, starting at 1 (empty is treated as 1). If a breaking change is ever made to CrabNet that breaks its networking, this value will increase so clients aren't sending improperly formatted packets to one another.
- Refactored the currently undocumented CrabUi Utility. It's in a much better state now in my opinion. Will likely remain in the format it's in if modders want to start tinkering with it, will really only make additions and slight changes.
- Removed Preloader Unity Web Request patches, I deemed it too broken/inconvenient to try and fix (if I even could). There's probably alternative ways to do what Unity Web Requests can.

# 1.3.2
- Added CrabUi, will allow you to easily and programmatically add your own UI elements to certain pages, like settings and lobby creation when it's more complete.
- Added Preloader Unity Web Request Patch. This fixes part of Unity Web Requests and allows you to load textures with it, will expand on this more later to allow loading more types of assets.

# 1.3.1
- TextMeshPro warnings were disabled to improve the logging lag caused by players having characters in their names that aren't supported by the font being used.
- Added DetourFailures check. Detouring can VERY rarely, but occasionally fail randomly depending on how your memory (RAM) is allocated at the time when you run the game. When it fails, it leads to most, if not all mods that use Harmony bugging out and a very broken game state.
  - To help rectify this, CrabDevKit's preloader will now patch the method that catches and warns about the exceptions and record the failures. If any failures do occur, you will be immediately alerted on the main menu once the game starts up about them via prompt and how to rectify them. The easiest way to do so is by restarting your computer, as it will clear up memory for allocating patches.
    - Though less common, it will also show these prompts if these failures occur during gameplay.

# 1.3.0
- Added the CrabDevPreloader patcher, which fixes the improperly unhollowed Asset Bundle class!
  - Marked AssetBundlePtr as obsolete, to be removed in the future.

# 1.2.1
- Added ChatUtil and GiveUtil.
- Moved the Patches for FakeClients to be within the FakeClients class.

# 1.2.0
- Updated several internal parts of CrabDevKit to make the source code neater.

# 1.1.0
- Increased priority of the SteamManager.LobbyEnter postfix patch for CrabNet, that way it runs ahead of an exception sometimes caused by MapMod that led to message handlers not being registered.
- Added a utility for FakeClients which allows host side mods to spawn fake clients as players, who at the bare minimum are recognized as and act like real players on the hosts end, but unless the mod does anything with them, they will just spawn and float there doing nothing.

# 1.0.0
- Initial release.