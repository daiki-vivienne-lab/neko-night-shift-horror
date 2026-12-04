using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class TitleTransitionTests
{
    [UnityTest]
    public IEnumerator StartGameFromTitleActivatesGameScene()
    {
        yield return SceneManager.LoadSceneAsync("Title", LoadSceneMode.Single);
        var title = SceneManager.GetActiveScene();
        Assert.That(title.name, Is.EqualTo("Title"));

        var menu = Object.FindFirstObjectByType<TitleMenu>();
        Assert.That(menu, Is.Not.Null);
        Assert.That(menu.gameObject.scene, Is.EqualTo(title));
        Assert.That(menu.isActiveAndEnabled, Is.True);

        menu.StartGame();
        yield return null;

        Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Game"));
    }
}
