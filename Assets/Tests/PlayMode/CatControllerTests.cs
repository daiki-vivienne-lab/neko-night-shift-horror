using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class CatControllerTests
{
    [TestCase(KeyCode.W, 0, 1)]
    [TestCase(KeyCode.A, -1, 0)]
    [TestCase(KeyCode.S, 0, -1)]
    [TestCase(KeyCode.D, 1, 0)]
    public void WasdMapsToMovement(KeyCode key, int x, int z)
    {
        Assert.That(CatController.ReadMovement(candidate => candidate == key), Is.EqualTo(new Vector2(x, z)));
    }

    [UnityTest]
    public IEnumerator CatCanWalkUnderShelfAndStopsAtBackWall()
    {
#if NEKO_TEST_VIDEO
        yield return VideoCapture.Begin(nameof(CatCanWalkUnderShelfAndStopsAtBackWall));
#endif
        yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Single);
        var cat = Object.FindFirstObjectByType<CatController>();
        Assert.That(cat, Is.Not.Null);
        Assert.That(cat.isActiveAndEnabled, Is.True);
        var body = cat.GetComponent<CharacterController>();
        var camera = Camera.main;
        Assert.That(camera.transform.parent, Is.EqualTo(cat.transform));
        Assert.That(camera.orthographic, Is.False);

        // Feed deterministic input to the same step that Update uses.
        cat.enabled = false;
        body.enabled = false;
        cat.transform.position = new Vector3(-5f, 0.02f, -4f);
        cat.transform.rotation = Quaternion.identity;
        body.enabled = true;
        const float step = 0.02f;
        for (int i = 0; i < 10; i++)
            cat.Step(Vector2.zero, Vector2.zero, step);
#if NEKO_TEST_VIDEO
        yield return null;
#endif

        Assert.That(body.isGrounded, Is.True);
        Assert.That(camera.transform.position.y, Is.EqualTo(0.30f).Within(0.025f));
        float idleHeight = camera.transform.localPosition.y;
        bool bobbed = false;
        Vector2 forward = CatController.ReadMovement(key => key == KeyCode.W);
        for (int i = 0; i < 160; i++)
        {
            cat.Step(forward, Vector2.zero, step);
            float offset = Mathf.Abs(camera.transform.localPosition.y - idleHeight);
            bobbed |= offset > 0.005f;
            Assert.That(offset, Is.LessThanOrEqualTo(0.015f));
#if NEKO_TEST_VIDEO
            if (i % 2 == 1)
                yield return null;
            if (i == 79)
                VideoCapture.MarkPreview();
#endif
        }

        Assert.That(cat.transform.position.z, Is.GreaterThan(3.1f), "The cat must emerge from under the shelf.");
        Assert.That(bobbed, Is.True);
        // Strafe away from the refrigerated case before heading into the back wall.
        for (int i = 0; i < 100; i++)
        {
            cat.Step(Vector2.right, Vector2.zero, step);
#if NEKO_TEST_VIDEO
            if (i % 2 == 1)
                yield return null;
#endif
        }
        Assert.That(cat.transform.position.x, Is.EqualTo(0f).Within(0.1f));
        for (int i = 0; i < 100; i++)
        {
            cat.Step(forward, Vector2.zero, step);
#if NEKO_TEST_VIDEO
            if (i % 2 == 1)
                yield return null;
#endif
        }

        Assert.That(cat.transform.position.z, Is.InRange(6.55f, 6.80f));
        Assert.That((body.collisionFlags & CollisionFlags.Sides) != 0, Is.True);

        cat.Step(Vector2.zero, new Vector2(15f, 10f), step);
        Assert.That(Mathf.DeltaAngle(0f, cat.transform.eulerAngles.y), Is.EqualTo(30f).Within(0.1f));
        Assert.That(Mathf.DeltaAngle(0f, camera.transform.localEulerAngles.x), Is.EqualTo(-20f).Within(0.1f));
        Assert.That(camera.transform.localPosition.y, Is.EqualTo(idleHeight).Within(0.001f));
#if NEKO_TEST_VIDEO
        yield return new WaitForSeconds(0.5f);
#endif
    }
}
