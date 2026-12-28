using UnityEngine;

namespace GridLegacy
{
    /// <summary>
    /// Spawns a burst of glowing physics-driven voxels on Light Cycle Derez.
    /// </summary>
    public class DerezVFXController : MonoBehaviour
    {
        [SerializeField] private int voxelCount = 90;
        [SerializeField] private float explosionForce = 18f;
        [SerializeField] private float voxelLifetime = 2.4f;
        [SerializeField] private Vector2 voxelSizeRange = new Vector2(0.18f, 0.45f);

        public void TriggerDerez(Vector3 origin, Vector3 inheritedVelocity, Color neonColor)
        {
            Shader urpUnlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            Material mat = new Material(urpUnlit);
            Color hdr = neonColor * 3.5f;
            mat.color = hdr;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", hdr);

            GameObject container = new GameObject("DerezExplosion");
            container.transform.position = origin;

            for (int i = 0; i < voxelCount; i++)
            {
                GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube.transform.SetParent(container.transform);
                cube.transform.position = origin + Random.insideUnitSphere * 1.2f + Vector3.up * 0.6f;

                float size = Random.Range(voxelSizeRange.x, voxelSizeRange.y);
                cube.transform.localScale = Vector3.one * size;
                cube.transform.rotation = Random.rotation;

                var renderer = cube.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = mat;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

                var rb = cube.AddComponent<Rigidbody>();
                rb.mass = 0.2f;
                Vector3 burst = Random.insideUnitSphere * explosionForce + Vector3.up * Random.Range(4f, 12f);
                rb.velocity = inheritedVelocity * 0.35f + burst;
                rb.angularVelocity = Random.insideUnitSphere * 12f;
            }

            Destroy(container, voxelLifetime);
            Destroy(mat, voxelLifetime + 0.1f);
        }
    }
}
