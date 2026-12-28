using UnityEngine;

namespace GridLegacy
{
    /// <summary>
    /// Procedurally constructs a sleek TRON: Legacy hubless-wheel Light Cycle silhouette
    /// if no custom 3D model is assigned, and applies HDR neon trim colors.
    /// </summary>
    public class LightCycleVisuals : MonoBehaviour
    {
        [SerializeField] private Transform visualRoot;
        [SerializeField] private bool autoBuildIfEmpty = true;

        private Material _neonMat;
        private Material _chassisMat;

        public Transform VisualRoot => visualRoot;

        public void BuildOrApplyColor(Color neonColor)
        {
            if (visualRoot == null)
            {
                GameObject root = new GameObject("VisualRoot");
                root.transform.SetParent(transform);
                root.transform.localPosition = Vector3.zero;
                root.transform.localRotation = Quaternion.identity;
                visualRoot = root.transform;
            }

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Shader urpUnlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");

            _chassisMat = new Material(urpLit);
            _chassisMat.color = new Color(0.05f, 0.06f, 0.09f);
            if (_chassisMat.HasProperty("_Smoothness")) _chassisMat.SetFloat("_Smoothness", 0.9f);
            if (_chassisMat.HasProperty("_Metallic")) _chassisMat.SetFloat("_Metallic", 0.7f);

            _neonMat = new Material(urpUnlit);
            Color hdr = neonColor * 3.2f;
            _neonMat.color = hdr;
            if (_neonMat.HasProperty("_BaseColor")) _neonMat.SetColor("_BaseColor", hdr);

            if (autoBuildIfEmpty && visualRoot.childCount == 0)
            {
                BuildProceduralCycle();
            }
        }

        private void BuildProceduralCycle()
        {
            // Main sleek fuselage
            CreatePart("Chassis_Body", PrimitiveType.Cube, new Vector3(0f, 0.72f, 0f), new Vector3(0.65f, 0.55f, 2.3f), Quaternion.identity, _chassisMat);

            // Angled canopy
            CreatePart("Canopy", PrimitiveType.Cube, new Vector3(0f, 1.02f, 0.15f), new Vector3(0.52f, 0.35f, 1.4f), Quaternion.Euler(-12f, 0f, 0f), _chassisMat);

            // Front & Rear hubless glowing wheels
            CreatePart("Wheel_Front", PrimitiveType.Cylinder, new Vector3(0f, 0.55f, 1.15f), new Vector3(1.1f, 0.22f, 1.1f), Quaternion.Euler(0f, 0f, 90f), _chassisMat);
            CreatePart("Wheel_Rear", PrimitiveType.Cylinder, new Vector3(0f, 0.55f, -1.15f), new Vector3(1.1f, 0.24f, 1.1f), Quaternion.Euler(0f, 0f, 90f), _chassisMat);

            // Glowing wheel rims & side light strips
            CreatePart("Rim_Front", PrimitiveType.Cylinder, new Vector3(0f, 0.55f, 1.15f), new Vector3(0.95f, 0.25f, 0.95f), Quaternion.Euler(0f, 0f, 90f), _neonMat);
            CreatePart("Rim_Rear", PrimitiveType.Cylinder, new Vector3(0f, 0.55f, -1.15f), new Vector3(0.95f, 0.27f, 0.95f), Quaternion.Euler(0f, 0f, 90f), _neonMat);

            CreatePart("SideStrip_L", PrimitiveType.Cube, new Vector3(-0.34f, 0.75f, 0f), new Vector3(0.05f, 0.1f, 2.1f), Quaternion.identity, _neonMat);
            CreatePart("SideStrip_R", PrimitiveType.Cube, new Vector3(0.34f, 0.75f, 0f), new Vector3(0.05f, 0.1f, 2.1f), Quaternion.identity, _neonMat);
        }

        private void CreatePart(string partName, PrimitiveType type, Vector3 localPos, Vector3 localScale, Quaternion localRot, Material mat)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = partName;
            part.transform.SetParent(visualRoot);
            part.transform.localPosition = localPos;
            part.transform.localScale = localScale;
            part.transform.localRotation = localRot;

            // Colliders are handled via spatial-hash & bounds, not per-part primitive colliders
            Collider col = part.GetComponent<Collider>();
            if (col != null) Destroy(col);

            part.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }
    }
}
