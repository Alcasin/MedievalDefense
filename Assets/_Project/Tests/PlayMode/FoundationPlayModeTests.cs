using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.InputSystem.UI;

namespace MedievalDefense.Tests.PlayMode
{
    public class FoundationPlayModeTests
    {
        [UnityTest]
        public IEnumerator FoundationLoadsWithWorkingUiAndInputModule()
        {
            SceneManager.LoadScene("M0_Foundation");
            yield return null;
            var canvas = Object.FindFirstObjectByType<Canvas>();
            Assert.IsNotNull(canvas);
            Assert.IsTrue(canvas.isActiveAndEnabled);
            Assert.IsNotNull(Object.FindFirstObjectByType<InputSystemUIInputModule>());
            Assert.IsNotNull(GameObject.Find("Battlefield"));
            Assert.IsNotNull(GameObject.Find("Foundation HUD"));
        }
    }
}
