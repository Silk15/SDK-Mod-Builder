using UnityEditor;
using UnityEngine;

namespace ThunderRoad.Mods.Editor
{
    public static class ProjectLinkPause
    {
        private const string PauseKey = "TRMB.PauseProjectLinkSync";

        private static bool paused;
        private static bool initialised;

        public static bool Paused
        {
            get => paused;
            set
            {
                if (paused == value) return;
                paused = value;
                EditorPrefs.SetBool(PauseKey, paused);
                SetWatchersEnabled(!paused);

                if (!paused)
                {
                    foreach (ProjectLink link in ProjectLink.GetAllLinks())
                    {
                        if (link && link.linkState == ProjectLink.LinkState.Linked)
                            link.ForceSync();
                    }
                }
            }
        }

        [InitializeOnLoadMethod]
        private static void Init()
        {
            if (initialised) return;
            initialised = true;

            paused = EditorPrefs.GetBool(PauseKey, false);
            SetWatchersEnabled(!paused);
        }

        private static void SetWatchersEnabled(bool enabled)
        {
            foreach (ProjectLink link in ProjectLink.GetAllLinks())
            {
                if (link) 
                    link.SetWatchersEnabled(enabled);
            }
        }
    }
}
