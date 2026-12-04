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
        yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Single);
        var probe = new GameObject("Walk probe");
        try
        {
            probe.transform.position = new Vector3(0f, 1f, -10f);
            var walker = probe.AddComponent<CharacterController>();
            walker.height = 1f;
            walker.radius = 0.25f;
            walker.Move(Vector3.down * 2f);
            Assert.That(walker.isGrounded, Is.True, "Parking lot must support the walker.");

            for (int i = 0; i < 45; i++)
                walker.Move(new Vector3(0f, -0.05f, 0.25f));

            Assert.That(probe.transform.position.z, Is.GreaterThan(0f), "Entrance must be passable.");
            Assert.That(walker.isGrounded, Is.True, "Store floor must support the walker.");

            CollisionFlags hits = CollisionFlags.None;
            for (int i = 0; i < 40; i++)
                hits |= walker.Move(new Vector3(0f, -0.05f, 0.25f));

            Assert.That(hits.HasFlag(CollisionFlags.Sides), Is.True);
            Assert.That(probe.transform.position.z, Is.InRange(6.3f, 6.8f), "Back wall must stop the walker.");
        }
        finally
        {
            Object.Destroy(probe);
        }
    }
}
