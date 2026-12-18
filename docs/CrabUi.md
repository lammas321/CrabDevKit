# CrabUi
Lets your mod add to the game's settings and lobby creation menus, and make its own windows that look just like them. Needs CrabDevKit 1.5.0 or newer.

## Adding to the settings menu
Subscribe to `SettingsCreated` while your mod is loading. It runs each time the game creates its settings menu, which is once for the main menu and once for every map.
```cs
CrabUi.SettingsCreated += settings =>
{
    // Add to one of the game's own categories
    CrabCategory controls = settings.GetCategory("Controls");
    controls.AddToggle("Hold to jump", holdJump, Place.After("Jump")).Changed += value => holdJump = value;

    // Or make your own
    CrabCategory category = settings.CreateCategory("My Mod", Place.After("Gameplay"));
    category.AddSlider("Volume", volume, 0f, 100f).Changed += value => volume = value;
    category.AddKeybind("Open Menu", menuKey).Changed += key => menuKey = key;
};
```
`Place.After` and `Place.Before` take the name of the setting or category to place yours next to, and `Place.First` puts it at the top. Leave it out to place it at the end. Methods with other optional parameters need `at: Place.After("Jump")`.

## Adding to the lobby creation menu
`LobbySettingsCreated` works the same way. It runs the first time the player opens the lobby creation menu after reaching the main menu.
```cs
CrabUi.LobbySettingsCreated += lobby =>
{
    CrabCategory settings = lobby.GetCategory("Settings");
    settings.AddScroll("Config", configNames, 0, Place.After("Server Name")).Changed += index => LoadConfig(configNames[index]);
};
```
The map and mode categories don't hold settings (`HasSettings` is false), so you can't add to them.

## Making a window
```cs
CrabWindow window = CrabUi.CreateWindow();

CrabCategory general = window.CreateCategory("General");
general.AddButton("Say hello", "Press me").Pressed += () => Log.LogInfo("Hello!");
general.AddDropdown("Colour", ["Red", "Green", "Blue"], 0).Changed += index => Log.LogInfo($"Picked option {index}");

window.Open();
```
You can create a window whenever you like, including while your mod is loading. It's up to you how it gets opened, with a key for example:
```cs
if (!CrabUi.IsCapturingInput && Input.GetKeyDown(menuKey))
    window.Open();
```
`IsCapturingInput` is true while the player is typing or choosing a key for a keybind, including in the game's own chat and menus. Check it before reacting to any key, or typing in a textbox could set off your mod's keys.

- Windows look the same as the settings menu by default. Use `CreateWindow("My Mod")` to show a title at the top.
- `window.AddFooterButton("Save").Pressed += Save;` adds a button below the categories. It works in the settings and lobby creation menus too.
- If you open a window before the main menu has loaded, it'll show up once it has.
- Only one window can be open at a time. Windows close when the player presses Escape or the scene changes, and can be opened again afterwards.
- The player stops moving and can't pause while a window is open.

## Controls
| Method | Event | Value |
| --- | --- | --- |
| `AddToggle` | `Changed` | `bool` |
| `AddSlider` | `Changed` | `float` |
| `AddScroll` | `Changed` | `int`, the chosen option's index |
| `AddDropdown` | `Changed`, and `Applied` with `hasApplyButton: true` | `int`, the chosen option's index |
| `AddKeybind` | `Changed` | `KeyCode` |
| `AddTextbox` | `Changed`, once the player is done typing | `string` |
| `AddButton` | `Pressed` | |
| `AddCheckboxes`, `AddPictures` | `Changed` | `Selected`, the chosen options' indexes |
| `AddHeading`, `AddText` | | |

Some of them have more options:
```cs
category.AddHeading("Sound");
category.AddText("Only affects sounds added by this mod.");

category.AddSlider("Volume", 50f, 0f, 100f, step: 5f, unit: "%");
category.AddTextbox("Welcome message", message, "Type a message", lines: 4).CharacterLimit = 200;
category.AddTextbox("Port", "7777").ContentType = TMP_InputField.ContentType.IntegerNumber;
category.AddKeybind("Open Menu", menuKey, canUnbind: false);
category.AddButton("Presets", "Save").Color = Color.blue;
```
- Keybinds have an X that unbinds them, which sets their value to `KeyCode.None`. Use `canUnbind: false` to leave it out.
- `ContentType` limits what can be typed, but the value is still a `string` and can be empty.

Checkboxes and pictures let the player pick from many options at once, like the game's own map and mode selection. Shift+click picks only that one, and `SelectsOne` makes every click do so.
```cs
CrabGrid maps = category.AddPictures(mapNames, mapPictures, selected: [0, 1, 2]);
maps.Changed += () => Log.LogInfo($"{maps.Selected.Count} maps picked");
```
Dropdowns can update their options right before they open, and the text of their Apply button can be changed.
```cs
CrabDropdown config = category.AddDropdown("Config", FindConfigs(), 0, hasApplyButton: true);
config.Opening += () => config.SetOptions(FindConfigs(), config.Value);
config.ApplyText = "Reload";
config.Applied += index => LoadConfig(index);
```

## Descriptions, tooltips, and changing the menu while it's open
Every control has a `Setting`, which is the row it's in. `GetSetting` gives you the same for existing rows, including the game's own.
```cs
CrabToggle holdToJump = controls.AddToggle("Hold to jump", holdJump, Place.After("Jump"));
holdToJump.Setting.Description = "Jumps again as soon as you land."; // Small text below the label
holdToJump.Setting.Tooltip = "Keeps jumping for as long as the key is held.";
```
Everything can change at any time, including while the player is looking at it. The other rows move to fill or make space.
```cs
mode.Changed += index =>
{
    bool isCustom = modes[index] == "Custom";
    volume.Setting.IsEnabled = isCustom; // Greyed out when false, and the player can't change it
    message.Setting.IsVisible = isCustom; // Hidden when false, and keeps its value
    advanced.IsVisible = isCustom; // Hides a whole category and its tab
};

CrabButton preset = category.AddButton("My preset", "Delete", Place.After("Presets"));
preset.Pressed += preset.Setting.Remove; // Removed for good
```
The game's own settings and categories can only be added to. Hiding, disabling, renaming or removing them throws an exception. If you added a control to one of the game's rows, hide just that control with `toggle.gameObject.SetActive(false)`.

## Adding to the main menu and pause menu
`MainMenuCreated` runs each time the player reaches the main menu, and `PauseMenuCreated` once per map. Both let you add buttons that look like the game's own.
```cs
CrabUi.MainMenuCreated += menu => menu.AddButton("My Mod", Place.After("Settings")).Pressed += window.Open;
CrabUi.PauseMenuCreated += menu => menu.AddButton("My Mod", Place.After("Settings")).Pressed += window.Open;
```
- The menu hides while a window is open and comes back when it closes, like with the game's settings.
- Buttons can be hidden with `IsVisible`, and their `Text` can be changed.
- The main menu has room for one more button and the pause menu for two. With more than that they all shrink to fit, the game's own included.

## Adding to the player list
`PlayerRowCreated` runs for each player the first time they show up in a map's player list, and `PlayerWindowCreated` once per map for the small window with Kick, Ban and Mute. What you add stays through the game's own updates.
```cs
CrabUi.PlayerRowCreated += row =>
{
    if (friends.Contains(row.ClientId))
        row.AddTag("[Friend]", Color.green); // After their name

    CrabPlayerText status = row.AddStatus(null, Color.yellow); // In the column that says Dead for dead players
    row.Updated += () => status.Text = IsAfk(row.ClientId) ? "AFK" : null;

    CrabPlayerIcon star = row.AddIcon(starTexture);
    star.Tooltip = "Add to favourites";
    star.Pressed += () => AddFavourite(row.ClientId);
};

CrabUi.PlayerWindowCreated += window =>
{
    window.AddButton("Profile", Place.After("Mute")).Pressed += () => SteamFriends.ActivateGameOverlayToUser("steamid", new(window.ClientId));

    CrabSlider size = window.AddSlider("Size", 100f, 50f, 200f, unit: "%");
    window.Opened += () => size.Value = GetSize(window.ClientId);
    size.Changed += value => SetSize(window.ClientId, value);
};
```
The window is shared by every player, so set its values in `Opened`. Rows also have a `BackgroundColor` and a `Tooltip`, and raise `Removed` when the player leaves.

## Things to note
- Long text shrinks, then ends in "…". Hovering over it shows all of it in a tooltip.
- With more than 7 categories, the tabs get a scrollbar.
- `CategorySelected` runs when the player switches tabs and when the menu opens, and `SelectedCategory` is the one they're looking at. Adding settings has to wait until the menu is open.
- Nothing is saved for you, so save your values when `Changed` runs. It also runs when you set `Value` yourself.
- To put several controls in one row, use `CreateSetting` and add each control to what it returns. `GetSetting` does the same for existing rows, including the game's own.