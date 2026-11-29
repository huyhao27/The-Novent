using Novent.Core;
using Novent.Core.Rng;
using Novent.Core.Session;
using UnityEngine;

namespace Novent.Gameplay.Player.Dev
{
    /// <summary>
    /// Scatters greybox asteroids (solid, on the flight plane) and stars (far below it, for parallax)
    /// so speed and drift are readable in an empty space test scene. Seeded from the world seed so
    /// everyone sees the same field; not the real map generator.
    /// </summary>
    public sealed class DevSpaceField : MonoBehaviour
    {
        [SerializeField] private Material _asteroidMaterial;
        [SerializeField] private Material _starMaterial;

        [Tooltip("Half size of the square area to fill, u.")]
        [SerializeField, Min(5f)] private float _halfExtent = 60f;

        [Tooltip("No asteroid closer than this to the origin, so the player spawns in open space, u.")]
        [SerializeField, Min(0f)] private float _clearRadius = 6f;

        [SerializeField, Min(0)] private int _asteroidCount = 70;
        [SerializeField] private Vector2 _asteroidSizeRange = new(0.8f, 3.5f);

        [SerializeField, Min(0)] private int _starCount = 500;

        [Tooltip("Stars sit this far below the flight plane (min, max), u. Deeper = slower parallax.")]
        [SerializeField] private Vector2 _starDepthRange = new(15f, 60f);

        [SerializeField] private Vector2 _starSizeRange = new(0.08f, 0.25f);

        private void Start()
        {
            var random = new SeededRandom(Services.Get<INetSession>().WorldSeed).Fork("dev-space-field");
            SpawnAsteroids(random.Fork("asteroids"));
            SpawnStars(random.Fork("stars"));
        }

        private void SpawnAsteroids(SeededRandom random)
        {
            var parent = new GameObject("Asteroids").transform;
            parent.SetParent(transform, false);
            var placed = 0;
            for (var attempt = 0; placed < _asteroidCount && attempt < _asteroidCount * 4; attempt++)
            {
                var position = new Vector3(random.Range(-_halfExtent, _halfExtent), 0f, random.Range(-_halfExtent, _halfExtent));
                if (position.magnitude < _clearRadius)
                {
                    continue;
                }
                var asteroid = GameObject.CreatePrimitive(random.Chance(0.6f) ? PrimitiveType.Sphere : PrimitiveType.Cube);
                asteroid.name = "Asteroid";
                asteroid.transform.SetParent(parent, false);
                asteroid.transform.SetLocalPositionAndRotation(position,
                    Quaternion.Euler(random.Range(0f, 360f), random.Range(0f, 360f), random.Range(0f, 360f)));
                var size = random.Range(_asteroidSizeRange.x, _asteroidSizeRange.y);
                asteroid.transform.localScale = new Vector3(
                    size * random.Range(0.75f, 1.25f), size * random.Range(0.75f, 1.25f), size * random.Range(0.75f, 1.25f));
                asteroid.isStatic = true;
                ApplyMaterial(asteroid, _asteroidMaterial);
                placed++;
            }
        }

        private void SpawnStars(SeededRandom random)
        {
            var parent = new GameObject("Stars").transform;
            parent.SetParent(transform, false);
            // Deeper stars must cover a wider area or the 45° camera sees their edge.
            var spread = _halfExtent + _starDepthRange.y;
            for (var i = 0; i < _starCount; i++)
            {
                var star = GameObject.CreatePrimitive(PrimitiveType.Quad);
                star.name = "Star";
                Destroy(star.GetComponent<Collider>());
                star.transform.SetParent(parent, false);
                star.transform.SetLocalPositionAndRotation(
                    new Vector3(random.Range(-spread, spread), -random.Range(_starDepthRange.x, _starDepthRange.y), random.Range(-spread, spread)),
                    Quaternion.Euler(90f, 0f, 0f));
                star.transform.localScale = Vector3.one * random.Range(_starSizeRange.x, _starSizeRange.y);
                ApplyMaterial(star, _starMaterial);
            }
        }

        private static void ApplyMaterial(GameObject target, Material material)
        {
            if (material != null)
            {
                target.GetComponent<Renderer>().sharedMaterial = material;
            }
        }
    }
}
