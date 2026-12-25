using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.AddressableAssets.Settings;
using UnityEngine;

namespace ThunderRoad.Mods.Editor
{
    public class AssetLabelPopup : PopupWindowContent
    {
        public AddressableAssetSettings settings;
        public List<AddressableAssetEntry> entries = new();
        public Action onUpdateCallback;

        public GUIStyle searchFieldStyle;
        public Vector2 scrollPosition;

        public string searchString = "";

        public AssetLabelPopup(List<AddressableAssetEntry> entries, AddressableAssetSettings settings, Action onUpdateCallback)
        {
            this.entries = entries;
            this.settings = settings;
            this.onUpdateCallback = onUpdateCallback;
        }

        public override Vector2 GetWindowSize() => new(250, 300);

        public override void OnGUI(Rect rect)
        {
            if (searchFieldStyle == null) searchFieldStyle = GUI.skin.FindStyle("SearchTextField");
            GUILayout.BeginArea(new Rect(10, 10, rect.width - 20, rect.height - 20));

            searchString = EditorGUILayout.TextField(searchString, searchFieldStyle);
            GUILayout.Space(5);

            List<string> allLabels = settings.GetLabels();
            foreach (string pinned in new[] { "Low", "High", "Android", "Windows" })
                if (allLabels.Remove(pinned)) allLabels.Insert(0, pinned);

            using (EditorGUILayout.ScrollViewScope scrollViewScope = new(scrollPosition, "box", GUILayout.ExpandHeight(true)))
            {
                scrollPosition = scrollViewScope.scrollPosition;
                foreach (string label in allLabels)
                {
                    if (!string.IsNullOrEmpty(searchString) && !label.Contains(searchString, StringComparison.OrdinalIgnoreCase))
                        continue;

                    bool isApplied = entries.All(e => e.labels.Contains(label));
                    bool toggleState = EditorGUILayout.ToggleLeft(label, isApplied);

                    if (toggleState != isApplied)
                    {
                        foreach (AddressableAssetEntry entry in entries)
                            entry.SetLabel(label, toggleState);

                        EditorUtility.SetDirty(settings);
                        onUpdateCallback?.Invoke();
                    }
                }
            }

            if (Event.current.keyCode == KeyCode.KeypadEnter && Event.current.type == EventType.KeyDown)
            {
                if (!allLabels.Contains(searchString))
                {
                    settings.AddLabel(searchString);
                    foreach (AddressableAssetEntry entry in entries)
                        entry.SetLabel(searchString, true);

                    EditorUtility.SetDirty(settings);
                    onUpdateCallback?.Invoke();
                }

                Event.current.Use();
            }

            GUILayout.EndArea();
        }
    }
}