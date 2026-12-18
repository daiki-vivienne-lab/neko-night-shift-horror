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
#if NEKO_TEST_VIDEO
        yield return VideoCapture.Begin(nameof(StartGameFromTitleActivatesGameScene));
#endif
        yield return SceneManager.LoadSceneAsync("Title", LoadSceneMode.Single);
        var title = SceneManager.GetActiveScene();
        Assert.That(title.name, Is.EqualTo("Title"));

        var menu = Object.FindFirstObjectByType<TitleMenu>();
        Assert.That(menu, Is.Not.Null);
        Assert.That(menu.gameObject.scene, Is.EqualTo(title));
        Assert.That(menu.isActiveAndEnabled, Is.True);

#if NEKO_TEST_VIDEO
        yield return new WaitForSeconds(1f);
        VideoCapture.MarkPreview();
#endif
        menu.StartGame();
        yield return null;

        Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Game"));
        Assert.That(Object.FindFirstObjectByType<StoreEmployee>(), Is.Not.Null);
        Assert.That(Object.FindFirstObjectByType<PatrolClock>(), Is.Not.Null);
        Assert.That(Object.FindFirstObjectByType<MimicClerkEncounter>(), Is.Null);
        Assert.That(Object.FindFirstObjectByType<InvisibleDoorArrival>(), Is.Null);
        Assert.That(Object.FindFirstObjectByType<PrototypeCaseFault>(), Is.Null);
#if NEKO_TEST_VIDEO
        yield return new WaitForSeconds(1f);
#endif
    }
}
