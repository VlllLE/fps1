using UnityEngine;

namespace FpsMaps.Moon
{
    /// <summary>One comet pass: an arc on a sphere around the map, flown at a constant angular speed.</summary>
    public readonly struct CometPass
    {
        public readonly Vector3 StartDirection;
        public readonly Vector3 Axis;
        public readonly float DegreesPerSecond;
        public readonly float Lifetime;

        public CometPass(Vector3 startDirection, Vector3 axis, float degreesPerSecond, float lifetime)
        {
            StartDirection = startDirection;
            Axis = axis;
            DegreesPerSecond = degreesPerSecond;
            Lifetime = lifetime;
        }

        public Vector3 DirectionAt(float t)
        {
            return Quaternion.AngleAxis(DegreesPerSecond * t, Axis) * StartDirection;
        }
    }

    /// <summary>Pure random planning of comet passes so the bounds can be unit-tested without a scene.</summary>
    public static class MoonCometPlanner
    {
        public const float MinElevationDegrees = 8f;
        public const float MinDegreesPerSecond = 12f;
        public const float MaxDegreesPerSecond = 28f;
        public const float MinLifetime = 1.6f;
        public const float MaxLifetime = 2.6f;

        public static float ElevationDegrees(Vector3 direction)
        {
            return Mathf.Asin(Mathf.Clamp(direction.normalized.y, -1f, 1f)) * Mathf.Rad2Deg;
        }

        public static float NextDelay(System.Random rng, float min, float max)
        {
            return min + (float)rng.NextDouble() * Mathf.Max(0f, max - min);
        }

        public static CometPass Plan(System.Random rng)
        {
            for (int attempt = 0; attempt < 12; attempt++)
            {
                float azimuth = (float)rng.NextDouble() * 360f;
                float elevation = 22f + (float)rng.NextDouble() * 48f;
                Vector3 start = Quaternion.Euler(-elevation, azimuth, 0f) * Vector3.forward;
                float roll = (float)rng.NextDouble() * 360f;
                Vector3 tangent = Vector3.Cross(start, Vector3.up);
                if (tangent.sqrMagnitude < 1e-4f)
                    tangent = Vector3.right;
                tangent = Quaternion.AngleAxis(roll * 0.35f - 63f, start) * tangent.normalized;
                Vector3 axis = Vector3.Cross(start, tangent).normalized;
                float speed = MinDegreesPerSecond + (float)rng.NextDouble() * (MaxDegreesPerSecond - MinDegreesPerSecond);
                float life = MinLifetime + (float)rng.NextDouble() * (MaxLifetime - MinLifetime);
                if (rng.Next(2) == 0)
                    speed = -speed;
                var pass = new CometPass(start, axis, speed, life);
                if (StaysAboveHorizon(pass))
                    return pass;
            }

            return new CometPass(Quaternion.Euler(-40f, (float)rng.NextDouble() * 360f, 0f) * Vector3.forward, Vector3.up, MinDegreesPerSecond, MinLifetime);
        }

        public static bool StaysAboveHorizon(CometPass pass)
        {
            const int steps = 8;
            for (int i = 0; i <= steps; i++)
            {
                if (ElevationDegrees(pass.DirectionAt(pass.Lifetime * i / steps)) < MinElevationDegrees)
                    return false;
            }

            return true;
        }
    }

    /// <summary>
    /// Occasional comets streaking across the sky of Moon. A small fixed pool of head + trail objects is flown along sky-sphere
    /// arcs at random intervals; nothing here has a collider, so comets never touch gameplay.
    /// </summary>
    public sealed class MoonSkyComets : MonoBehaviour
    {
        [SerializeField] private Material cometMaterial;
        [SerializeField, Min(1)] private int poolSize = 3;
        [SerializeField] private float minDelay = 7f;
        [SerializeField] private float maxDelay = 20f;
        [SerializeField] private float radius = 420f;
        [SerializeField] private float headSize = 3f;
        [SerializeField] private int seed;

        private sealed class Comet
        {
            public Transform Root;
            public TrailRenderer Trail;
            public CometPass Pass;
            public float Age;
            public bool Active;
        }

        private Comet[] pool;
        private System.Random rng;
        private float nextSpawnIn;

        public int PoolSize => pool != null ? pool.Length : poolSize;
        public int ActiveCount { get; private set; }
        public float Radius => radius;

        public void Configure(Material material)
        {
            cometMaterial = material;
        }

        private void Awake()
        {
            EnsurePool();
        }

        private void EnsurePool()
        {
            if (pool != null)
                return;

            rng = new System.Random(seed != 0 ? seed : System.Environment.TickCount);
            nextSpawnIn = MoonCometPlanner.NextDelay(rng, minDelay * 0.4f, minDelay);
            pool = new Comet[Mathf.Max(1, poolSize)];
            Material mat = cometMaterial;
            if (mat == null)
                mat = new Material(Shader.Find("Sprites/Default"));

            for (int i = 0; i < pool.Length; i++)
            {
                var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                head.name = "Comet_" + i;
                Collider col = head.GetComponent<Collider>();
                if (col != null)
                    Destroy(col);
                head.transform.SetParent(transform, false);
                head.transform.localScale = Vector3.one * headSize;
                var rend = head.GetComponent<Renderer>();
                rend.sharedMaterial = mat;
                rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                rend.receiveShadows = false;

                var trail = head.AddComponent<TrailRenderer>();
                trail.sharedMaterial = mat;
                trail.time = 1.1f;
                trail.minVertexDistance = 1.5f;
                trail.widthMultiplier = headSize * 0.9f;
                trail.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));
                trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                trail.receiveShadows = false;
                trail.alignment = LineAlignment.View;
                var g = new Gradient();
                g.SetKeys(
                    new[] { new GradientColorKey(new Color(1f, 0.97f, 0.9f), 0f), new GradientColorKey(new Color(0.45f, 0.75f, 1f), 0.45f), new GradientColorKey(new Color(0.25f, 0.4f, 0.9f), 1f) },
                    new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.45f, 0.5f), new GradientAlphaKey(0f, 1f) });
                trail.colorGradient = g;
                trail.emitting = false;

                head.SetActive(false);
                pool[i] = new Comet { Root = head.transform, Trail = trail };
            }
        }

        /// <summary>Starts a comet now if the pool has a free slot; returns whether one was launched.</summary>
        public bool ForceSpawn()
        {
            EnsurePool();
            for (int i = 0; i < pool.Length; i++)
            {
                if (pool[i].Active)
                    continue;

                Launch(pool[i]);
                return true;
            }

            return false;
        }

        private void Launch(Comet c)
        {
            c.Pass = MoonCometPlanner.Plan(rng);
            c.Age = 0f;
            c.Active = true;
            ActiveCount++;
            c.Root.gameObject.SetActive(true);
            c.Root.position = transform.position + c.Pass.StartDirection * radius;
            c.Trail.Clear();
            c.Trail.emitting = true;
        }

        private void Update()
        {
            EnsurePool();
            float dt = Time.deltaTime;
            nextSpawnIn -= dt;
            if (nextSpawnIn <= 0f)
            {
                nextSpawnIn = MoonCometPlanner.NextDelay(rng, minDelay, maxDelay);
                ForceSpawn();
            }

            for (int i = 0; i < pool.Length; i++)
            {
                Comet c = pool[i];
                if (!c.Active)
                    continue;

                c.Age += dt;
                if (c.Age >= c.Pass.Lifetime)
                {
                    c.Active = false;
                    ActiveCount--;
                    c.Trail.emitting = false;
                    c.Root.gameObject.SetActive(false);
                    continue;
                }

                c.Root.position = transform.position + c.Pass.DirectionAt(c.Age) * radius;
            }
        }
    }
}
