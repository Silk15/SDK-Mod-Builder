using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.AddressableAssets.Settings;
using UnityEngine;

namespace ThunderRoad.Mods
{
    public class AssetLabelPopup : PopupWindowContent
    {
        public AddressableAssetSettings settings;
        public AddressableAssetEntry entry;
        public Action onUpdateCallback;

        public GUIStyle searchFieldStyle;
        public Vector2 scrollPosition;

        public string searchString = "";

        public AssetLabelPopup(AddressableAssetEntry entry, AddressableAssetSettings settings, Action onUpdateCallback)
        {
            this.entry = entry;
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
            if (allLabels.Contains("Windows") && allLabels.Contains("Android"))
            {
                allLabels.Insert(0, "Windows");
                allLabels.Insert(1, "Android");
            }
            
            if (allLabels.Contains("High") && allLabels.Contains("Low"))
            {
                allLabels.Insert(0, "High");
                allLabels.Insert(1, "Low");
            }
            
            using (EditorGUILayout.ScrollViewScope scrollViewScope = new(scrollPosition, "box", GUILayout.ExpandHeight(true)))
            {
                scrollPosition = scrollViewScope.scrollPosition;
                foreach (string label in allLabels)
                {
                    if (!string.IsNullOrEmpty(searchString) && !label.Contains(searchString, StringComparison.OrdinalIgnoreCase))
                        continue;

                    bool isApplied = entry.labels.Contains(label);
                    bool toggleState = EditorGUILayout.ToggleLeft(label, isApplied);

                    if (toggleState != isApplied)
                    {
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