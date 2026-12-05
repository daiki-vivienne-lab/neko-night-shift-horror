using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class StoreWalkTests
{
    [UnityTest]
    public IEnumerator CanWalkFromParkingLotThroughEntranceButNotThroughBackWall()
    {
#if NEKO_TEST_VIDEO
        yield return VideoCapture.Begin(nameof(CanWalkFromParkingLotThroughEntranceButNotThroughBackWall));
#endif
        yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Single);
        var cat = Object.FindFirstObjectByType<CatController>();
        var catBody = cat.GetComponent<CharacterController>();
        cat.enabled = false;
        catBody.enabled = false;
#if NEKO_TEST_VIDEO
        var camera = Camera.main;
        var cameraPosition = camera.transform.localPosition;
        var cameraRotation = camera.transform.localRotation;
#endif
        var probe = new GameObject("Walk probe");
        try
        {
            probe.transform.position = new Vector3(0f, 1f, -10f);
            var walker = probe.AddComponent<CharacterController>();
            walker.height = 1f;
            walker.radius = 0.25f;
            walker.Move(Vector3.down * 2f);
            Assert.That(walker.isGrounded, Is.True, "Parking lot must support the walker.");

#if NEKO_TEST_VIDEO
            camera.transform.SetParent(probe.transform, false);
            camera.transform.localPosition = new Vector3(0f, 0.4f, 0f);
            camera.transform.localRotation = Quaternion.identity;
            yield return new WaitForSeconds(0.5f);
#endif
            for (int i = 0; i < 45; i++)
            {
                walker.Move(new Vector3(0f, -0.05f, 0.25f));
#if NEKO_TEST_VIDEO
                yield return null;
#endif
            }

            Assert.That(probe.transform.position.z, Is.GreaterThan(0f), "Entrance must be passable.");
            Assert.That(walker.isGrounded, Is.True, "Store floor must support the walker.");

#if NEKO_TEST_VIDEO
            VideoCapture.MarkPreview();
#endif
            CollisionFlags hits = CollisionFlags.None;
            for (int i = 0; i < 40; i++)
            {
                hits |= walker.Move(new Vector3(0f, -0.05f, 0.25f));
#if NEKO_TEST_VIDEO
                yield return null;
#endif
            }

            Assert.That(hits.HasFlag(CollisionFlags.Sides), Is.True);
            Assert.That(probe.transform.position.z, Is.InRange(6.3f, 6.8f), "Back wall must stop the walker.");
#if NEKO_TEST_VIDEO
            yield return new WaitForSeconds(0.5f);
#endif
        }
        finally
        {
#if NEKO_TEST_VIDEO
            camera.transform.SetParent(cat.transform, false);
            camera.transform.SetLocalPositionAndRotation(cameraPosition, cameraRotation);
#endif
            Object.Destroy(probe);
            catBody.enabled = true;
            cat.enabled = true;
        }
    }
}
