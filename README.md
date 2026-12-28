A cleaner replacement for the SDK's Asset Bundle Builder and Unity's Addressables Groups windows so you don't have to manually create and link groups, JSONs, and assets by hand, just to forget about a bundle and wonder why your mod isn't working for 30 minutes.

## Installation
1. In Unity, open **Window > Package Manager**.
2. Click **+** in the top-left and select **Install package from git URL**.
3. Paste the repository URL: `https://github.com/Silk15/SDK-Mod-Builder.git`

## Mod (`Create -> ThunderRoad -> Mods -> Mod`)
An extension of `AssetBundleGroup` that keeps all of your mod's groups in one place. It automatically links everything to your mod and updates your JSONs, Addressable Groups, and manifest across your project.

**Features:**
* Color-coded view
* Automatic Addressable group updating
* View owned JSONs
* View owned script tools
* Advanced: Scripting (`ScriptBridge` & `ProjectLink`)

<img width="495" height="964" alt="Screenshot 2026-12-28 195517" src="https://github.com/user-attachments/assets/9e49f44b-7ff7-4f28-8249-00d7bd44be70" />

## Mod Builder (`Tools/Mods/Mod Builder (SDK)`)
A cleaner, easier-to-read alternative to the SDK's Asset Bundle Builder. It works the same way, except it uses `Mod` assets instead of `AssetBundleGroup` assets, with a cleaner UI layout and better borders.

**Features:**
* Color-coded foldouts for mods
* Inline Addressable Groups list
* Search bar, right-click pinning, and a toggle to hide private/WIP mods
* Optional build confirmation prompt and auto-save toggle
* Manual JSON export buttons (`.jsondb` and raw folders)
* Script sync controls (`Refresh Links` and `Pause Script Syncing`)

> [!TIP]
> **First-Time Setup:** If you don't have any `Mod` assets yet, you'll see a `"No Mod assets found!"` message in the window. Run `Tools/Mods/Convert (Asset Bundles -> Mods)` to convert your existing setup automatically.

> [!NOTE]
> By default, mods save to `Assets/Personal/Mods`. You can move them anywhere in your project manually or change the default path in `Mods Config`.

<img width="1136" height="627" alt="Screenshot 2026-12-28 195418" src="https://github.com/user-attachments/assets/9f56b01e-bf6c-46c0-ad09-0480a234650b" />

## Addressables Groups (`Tools/Mods/Addressables Groups (SDK)`)
An updated version of Unity's Addressables Groups window that hooks directly into your `Mod` assets. Instead of making categories yourself, each mod automatically becomes its own category so you can right-click it to create new groups directly inside it.

**Features:**
* Visual separators and category colors matching your mods
* Automatic Asset Bundle Group linking
* Cleaner UI with inline sub-asset views
* Drag-and-drop support for reordering mods, moving groups, and dropping assets straight from the Project window
* Right-click context actions, including multi-select label editing and address simplification
* Warnings if an asset is missing a label

> [!TIP]
> **Setup:** Running `Tools/Mods/Convert (Asset Bundles -> Mods)` automatically splits your existing mods into categories. For brand-new mods, right-click the mod category to create groups inside it, or drag any groups created outside this window out of `Default` into your mod.

<img width="1138" height="627" alt="Screenshot 2026-12-28 195401" src="https://github.com/user-attachments/assets/72694232-c46f-4a7c-a1b0-f3acbfb1f77e" />

## Credits
* Idiot - Testing
* BowtAI - Initial `ProjectLink` script (heavily modified to fit this workflow)
