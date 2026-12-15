A cleaner replacement for the SDK's **Asset Bundle Builder** and Unity's **Addressables Groups** windows so you don't have to manually create and link groups, JSONs, and assets by hand, just to forget about a bundle and wonder why your mod isn't working for 30 minutes.

## Installation (Git URL)

1. Make sure **Git** is installed on your system (and **Git LFS** if required).
2. In Unity, open **Window > Package Manager**.
3. Click **`+`** in the top-left and select **Install package from git URL**.
4. Paste the repository URL: `https://github.com/Silk15/SDK-Mod-Builder.git`
   
## Mod (`Create -> ThunderRoad -> Mods`)

An extension of an "Asset Bundle Group" that keeps all your mod's groups in one place. It automatically links everything to your mod and updates your JSONs, Addressable Groups, and manifest across your project.

**Features:**
- Color-coded view
- Automatic Addressable group updating
- View owned JSONs
- View owned script tools

<details>
<summary><b>Advanced: Scripting (ScriptBridge & ProjectLink)</b></summary>

Most mods won't need to touch this, as it is only for mods using custom C# scripts. You can link a `Mod` file to either a `ScriptBridge` or a `ProjectLink`:
- **`ScriptBridge`:** Compiles your script assets into the mod. Only assets linked through `ScriptBridge` get compiled.
- **`ProjectLink`:** Links external project scripts without compiling them through `ScriptBridge`.

</details>

<img width="657" height="964" alt="Screenshot 2026-12-15 040708" src="https://github.com/user-attachments/assets/c9c4c1b8-95f5-4a9a-a798-eb04f44c97a8" />

---

## Mod Builder (`Tools/Mods/Mod Builder (SDK)`)

A cleaner, easier-to-read alternative to the SDK's **Asset Bundle Builder**. It works the same way, except it uses `Mod` files instead of `AssetBundleGroup` files. As well as a cleaner UI layout and better borders. 

**Features:**
- Color-coded foldouts for mods
- Addressable Groups list
- Manual JSON export buttons (`Jsondb` and raw folders)

> [!TIP]
> **First-Time Setup:** When you open this window after importing the package, you'll see a `"No mods found."` popup. Click **`Tools/Mods/Convert (Asset Bundles -> Mods)`** to convert your existing setup automatically.

> [!NOTE]
> By default, mods save to `Assets/Personal/Mods`. You can move them anywhere in your project manually or change the default path in **Mods Config**.

<img width="993" height="625" alt="Screenshot 2026-12-15 040634" src="https://github.com/user-attachments/assets/322ecd80-f54c-4a64-87f2-45dbb08f4a9f" />

---

## Addressable Groups (`Tools/Mods/Addressables Groups (SDK)`)

An updated version of Unity's **Addressables Groups** window that hooks directly into your `Mod` files. Instead of making categories yourself, each mod automatically becomes its own category so you can create new groups directly inside it.

**Features:**
- Visual separators and category colors
- Automatic Asset Bundle Group linking
- Cleaner UI with better sub-asset views
- Right-click context actions
- Warnings if an asset is missing a label

> [!TIP]
> **Setup:** Running **`Tools/Mods/Convert (Asset Bundles -> Mods)`** automatically splits your existing mods into categories. For brand-new mods, drag newly created groups from **Default** into your mod's category.

<img width="999" height="378" alt="Screenshot 2026-12-15 040601" src="https://github.com/user-attachments/assets/8a6f9a9a-ad4c-46ce-aa6c-e7e39f7c1692" />

---

## Credits
- **Idiot** - Testing
- **BowtAI** - Initial `ProjectLink` script (heavily modified to fit this workflow)
