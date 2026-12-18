## Intermediary Namings
Since Crab Game is obfuscated, the names of most types, fields, methods, etc have been changed to gibberish, making it difficult to tell what anything actually is, or what is real in the case of all of the generated garbage methods.

Everything has been given a human readable name, so no more wondering what something is or which method is the one you want among all the garbage!
Do note that since the game is compiled with Il2Cpp, this does not give you access to any source code, only the deobfuscated names of the obfuscated names ripped from the Il2Cpp Unhollower.

You don't need to add CrabDevKit as a dependency to use these namings! Feel free to copy the entire files into your project, or just what you need!

## Depending on CrabDevKit
To use anything else from CrabDevKit, add it as a dependency with the oldest version your mod works with.
```cs
[BepInDependency("lammas123.CrabDevKit", ">=1.5.0")]
```
With an older version, BepInEx won't load your mod and says why in the log. Don't leave out the `>=`, as `"1.5.0"` by itself refuses every version other than 1.5.0, newer ones included.

## CrabDevPreloader
A preloader (BepInEx/patchers) packaged with CrabDevKit for general purpose fixes and utilities. It has to be the same version as CrabDevKit, which tells you in the log and on the main menu if it isn't.

### Asset Bundle Patch
The class for Asset Bundles isn't properly unhollowed by the unhollower, leading to it not inheriting from Il2CppObjectBase and missing a constructor that takes in an IntPtr. This results in any attempt to load an Asset Bundle throwing exceptions and just not working. This was partially fixed in the past with Asset Bundle Ptr (avoiding calling the constructor by directly working with the IntPtr and never contructing Asset Bundle, though you couldn't load more than 1 at once) but this is no longer necessary! CrabDevPreloader will force Asset Bundle to inherit Il2CppObjectBase and give it the missing constructor, allowing Asset Bundles to be used as they normally would in any other Unity game!

### Custom scripts in Asset Bundles
Your own MonoBehaviours can be put on objects in an Asset Bundle, and keep the values you gave them in the Unity editor. [How to set one up](https://github.com/lammas321/CrabDevKit/blob/main/docs/AssetBundleScripts.md)

### The game's own scripts and shaders in Asset Bundles
Asset Bundles can use the game's own scripts and shaders too. [CrabProjectGenerator](https://github.com/lammas321/CrabProjectGenerator) makes a Unity project with all of the game's assets, scripts and shaders from your own install.

### Detour Patch
Detours used to occasionally fail at random depending on how your memory (RAM) was allocated when you started the game, breaking most, if not all mods that use Harmony. CrabDevPreloader now always places them in memory close enough to the game's code to work.

## CrabNet
A simple networking solution (utilizing channel 123 of SteamNetworkingMessages) to allow mod makers to register and send custom messages between users of CrabDevKit through their mods. [Documentation and examples](https://github.com/lammas321/CrabDevKit/blob/main/docs/CrabNet.md)

## CrabUi
Lets your mod add to the game's menus, and make its own windows that look just like them. [Documentation and examples](https://github.com/lammas321/CrabDevKit/blob/main/docs/CrabUi.md)
- Add settings and categories to the settings and lobby creation menus.
- Make your own windows with toggles, sliders, dropdowns, keybinds, textboxes, picture grids and more.
- Add buttons to the main menu and pause menu.
- Add tags, statuses, icons and buttons to the player list.

## FakeClients
A simple solution for simulating what it'd be like to do anything with more players than you have available. (Useful if you have no friends, or they just aren't available right when you need them xD) [Example](https://github.com/lammas321/CrabDevKit/blob/main/docs/FakeClients.md)

## Other Utilities
### ChatUtil
Provides a couple methods for sending chat messages with better formatting.

### GiveUtil
Allows you to directly give vanilla players any item with any amount of ammo.

## Found a problem?
Let me know by opening an issue on [GitHub](https://github.com/lammas321/CrabDevKit/issues), or by reaching out to me (`@lammas123`) in the [CrabGame+ Discord](https://discord.gg/jBGMZqndT3), with:
- What happened, and what you were doing at the time.
- `BepInEx/LogOutput.log` from that session. It's overwritten the next time you start the game, so grab it first.
- Which other mods you have installed.
- If the game crashed, the newest folder in `%TEMP%\Dani\Crab Game\Crashes`.

These files can contain your Windows username and players' Steam names, so send them to me privately on Discord if you'd rather not post them.

Parts of CrabDevKit's code were written with the help of AI (Claude). I decide what it does and how it should work, review the code myself, and test it thoroughly in game before releasing it.