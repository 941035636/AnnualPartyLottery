using UnityEditor;
using UnityEngine.SceneManagement;

namespace AnnualPartyLottery.Editor
{
    // The production session, video decoders and reveal coroutine cannot be
    // serialized across an in-play domain reload. Apply edits after exiting play.
    [InitializeOnLoad]
    internal static class LotteryPlayGuard
    {
        private static bool locked;

        static LotteryPlayGuard()
        {
            EditorApplication.playModeStateChanged += OnStateChanged;
        }

        private static void OnStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode && !locked &&
                SceneManager.GetActiveScene().path == "Assets/Scenes/Main.unity")
            {
                EditorApplication.LockReloadAssemblies();
                locked = true;
            }
            else if (state == PlayModeStateChange.EnteredEditMode && locked)
            {
                locked = false;
                EditorApplication.UnlockReloadAssemblies();
            }
        }
    }
}

