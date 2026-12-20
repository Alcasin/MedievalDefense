namespace MedievalDefense.Tests.PlayMode
{
    // Historical fixtures stay accessible without shipping their scenes.
    internal static class DevelopmentScenes
    {
        public static void Load(string name)
        {
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                "Assets/_Project/Scenes/" + name + ".unity",
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#else
            NUnit.Framework.Assert.Ignore("Historical scene fixtures require the Unity Editor.");
#endif
        }
    }
}
