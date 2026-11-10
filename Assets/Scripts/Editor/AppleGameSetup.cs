using UnityEditor;
using UnityEngine;

namespace AppleCatch.Editor
{
    /// <summary>
    /// Mostek uruchamiający SceneSetupTool przy starcie edytora oraz dodający skrót w menu AppleCatch.
    /// </summary>
    [InitializeOnLoad]
    public static class AppleGameSetup
    {
        private const string SetupTriggerKey = "AppleGameSetup_Triggered_v12";

        static AppleGameSetup()
        {
            EditorApplication.delayCall += OnEditorReady;
        }

        private static void OnEditorReady()
        {
            if (SessionState.GetBool(SetupTriggerKey, false))
            {
                return;
            }

            SessionState.SetBool(SetupTriggerKey, true);
            SceneSetupTool.SetupScene(showDialog: false);
        }

        [MenuItem("AppleCatch/Utwórz Scenę i Pełne UI Canvas")]
        public static void RunSetupManual()
        {
            SceneSetupTool.SetupScene(showDialog: true);
        }
    }
}
