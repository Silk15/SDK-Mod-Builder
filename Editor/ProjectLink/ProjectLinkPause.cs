using UnityEditor;

namespace ThunderRoad.Mods
{
    public static class ProjectLinkPause
    {
        public static bool paused;
        public static bool initialised;

        public static bool Paused
        {
            get => paused;
            set
            {
                if (paused == value) return;
                paused = value;
                EditorPrefs.SetBool("TRMB.PauseProjectLinkSync", paused);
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
        public static void Init()
        {
            if (initialised) return;
            initialised = true;

            paused = EditorPrefs.GetBool("TRMB.PauseProjectLinkSync", false);
            if (paused) SetWatchersEnabled(false);
        }

        public static void SetWatchersEnabled(bool enabled)
        {
            foreach (ProjectLink link in ProjectLink.GetAllLinks())
            {
                if (link) 
                    link.SetWatchersEnabled(enabled);
            }
        }
    }
}