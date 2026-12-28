using UnityEngine;

namespace GridLegacy
{
    /// <summary>
    /// Procedurally constructs the TRON: Legacy obsidian-and-glass Grid Arena:
    /// Tier 0 floor with glowing coordinate grid, outer containment walls,
    /// and Tier 1 elevated ramps & bridges.
    /// </summary>
    public class GridArenaBuilder : MonoBehaviour
    {
        [Header("Arena Dimensions")]
        [SerializeField] private float arenaHalfSize = 180f;
        [SerializeField] private float wallHeight = 14f;
        [SerializeField] private float gridCellWorldSize = 12f;

        [Header("Tier 1 Verticality")]
        [SerializeField] private bool buildElevatedTier = true;
        [SerializeField] private float tier1Height = 6f;
        [SerializeField] private float bridgeWidth = 16f;
        [SerializeField] private float rampLength = 26f;

        [Header("Aesthetics")]
        [SerializeField] private Color floorColor = new Color(0.02f, 0.03f, 0.05f);
        [SerializeField] private Color gridLineColor = new Color(0f, 0.55f, 0.72f);
        [SerializeField] private Color wallTrimColor = new Color(0f, 0.94f, 1f);
        [SerializeField] private Color glassPlatformColor = new Color(0.04f, 0.14f, 0.22f, 0.78f);

        private void Start()
        {
            if (transform.childCount == 0)
            {
                BuildArena();
            }
        }

        [ContextMenu("Rebuild Arena")]
        public void BuildArena()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                if (Application.isPlaying) Destroy(transform.GetChild(i).gameObject);
                else DestroyImmediate(transform.GetChild(i).gameObject);
            }

            CreateFloor();
            CreateContainmentWalls();

            if (buildElevatedTier)
            {
                CreateTier1PlatformsAndRamps();
            }
        }

        private void CreateFloor()
        {
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "GridFloor_Tier0";
            floor.transform.SetParent(transform);
            floor.transform.position = Vector3.zero;
            float scale = (arenaHalfSize * 2f) / 10f;
            floor.transform.localScale = new Vector3(scale, 1f, scale);

            Texture2D gridTex = GenerateGridTexture(256, 4);
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = new Material(urpLit);
            mat.color = floorColor;
            mat.SetTexture("_BaseMap", gridTex);
            mat.SetTexture("_MainTex", gridTex);
            float tiling = (arenaHalfSize * 2f) / gridCellWorldSize;
            mat.mainTextureScale = new Vector2(tiling, tiling);
            if (mat.HasProperty("_BaseMap")) mat.SetTextureScale("_BaseMap", new Vector2(tiling, tiling));

            // Glossy obsidian finish
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.92f);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.45f);
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetTexture("_EmissionMap", gridTex);
                mat.SetTextureScale("_EmissionMap", new Vector2(tiling, tiling));
                mat.SetColor("_EmissionColor", gridLineColor * 1.4f);
            }

            floor.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        private void CreateContainmentWalls()
        {
            Shader urpUnlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            Material wallMat = new Material(urpUnlit);
            wallMat.color = new Color(0.02f, 0.05f, 0.09f);

            Material trimMat = new Material(urpUnlit);
            Color hdrTrim = wallTrimColor * 2.5f;
            trimMat.color = hdrTrim;
            if (trimMat.HasProperty("_BaseColor")) trimMat.SetColor("_BaseColor", hdrTrim);

            float size = arenaHalfSize * 2f;
            Vector3[] positions =
            {
                new Vector3(0f, wallHeight * 0.5f, arenaHalfSize),
                new Vector3(0f, wallHeight * 0.5f, -arenaHalfSize),
                new Vector3(arenaHalfSize, wallHeight * 0.5f, 0f),
                new Vector3(-arenaHalfSize, wallHeight * 0.5f, 0f)
            };

            Vector3[] scales =
            {
                new Vector3(size, wallHeight, 1.5f),
                new Vector3(size, wallHeight, 1.5f),
                new Vector3(1.5f, wallHeight, size),
                new Vector3(1.5f, wallHeight, size)
            };

            for (int i = 0; i < 4; i++)
            {
                GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                wall.name = $"ContainmentWall_{i}";
                wall.transform.SetParent(transform);
                wall.transform.position = positions[i];
                wall.transform.localScale = scales[i];
                wall.GetComponent<MeshRenderer>().sharedMaterial = wallMat;

                // Glowing top trim
                GameObject trim = GameObject.CreatePrimitive(PrimitiveType.Cube);
                trim.name = $"WallTrim_{i}";
                trim.transform.SetParent(wall.transform);
                trim.transform.localPosition = new Vector3(0f, 0.48f, 0f);
                trim.transform.localScale = new Vector3(1f, 0.04f, 1.15f);
                Destroy(trim.GetComponent<Collider>());
                trim.GetComponent<MeshRenderer>().sharedMaterial = trimMat;
            }
        }

        private void CreateTier1PlatformsAndRamps()
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material glassMat = new Material(urpLit);
            glassMat.color = glassPlatformColor;
            if (glassMat.HasProperty("_BaseColor")) glassMat.SetColor("_BaseColor", glassPlatformColor);
            if (glassMat.HasProperty("_Smoothness")) glassMat.SetFloat("_Smoothness", 0.95f);
            if (glassMat.HasProperty("_EmissionColor"))
            {
                glassMat.EnableKeyword("_EMISSION");
                glassMat.SetColor("_EmissionColor", gridLineColor * 0.55f);
            }

            // Central elevated cross-platform with gap-jump breaks
            CreateBox("Tier1_CenterHub", new Vector3(0f, tier1Height - 0.25f, 0f), new Vector3(36f, 0.5f, 36f), Quaternion.identity, glassMat);

            float rampOffset = 58f;
            float rampAngle = Mathf.Atan2(tier1Height, rampLength) * Mathf.Rad2Deg;
            float rampHypotenuse = Mathf.Sqrt(tier1Height * tier1Height + rampLength * rampLength);

            // 4 symmetrical ramps leading up toward the center (leaving a 10m boost-jump gap before the hub)
            CreateBox("Tier1_Ramp_North", new Vector3(0f, tier1Height * 0.5f, rampOffset), new Vector3(bridgeWidth, 0.5f, rampHypotenuse), Quaternion.Euler(rampAngle, 0f, 0f), glassMat);
            CreateBox("Tier1_Ramp_South", new Vector3(0f, tier1Height * 0.5f, -rampOffset), new Vector3(bridgeWidth, 0.5f, rampHypotenuse), Quaternion.Euler(-rampAngle, 0f, 0f), glassMat);
            CreateBox("Tier1_Ramp_East", new Vector3(rampOffset, tier1Height * 0.5f, 0f), new Vector3(rampHypotenuse, 0.5f, bridgeWidth), Quaternion.Euler(0f, 0f, -rampAngle), glassMat);
            CreateBox("Tier1_Ramp_West", new Vector3(-rampOffset, tier1Height * 0.5f, 0f), new Vector3(rampHypotenuse, 0.5f, bridgeWidth), Quaternion.Euler(0f, 0f, rampAngle), glassMat);

            // Elevated approach decks between ramps and the jump gap
            float deckOffset = 36f;
            CreateBox("Tier1_Deck_North", new Vector3(0f, tier1Height - 0.25f, deckOffset), new Vector3(bridgeWidth, 0.5f, 20f), Quaternion.identity, glassMat);
            CreateBox("Tier1_Deck_South", new Vector3(0f, tier1Height - 0.25f, -deckOffset), new Vector3(bridgeWidth, 0.5f, 20f), Quaternion.identity, glassMat);
            CreateBox("Tier1_Deck_East", new Vector3(deckOffset, tier1Height - 0.25f, 0f), new Vector3(20f, 0.5f, bridgeWidth), Quaternion.identity, glassMat);
            CreateBox("Tier1_Deck_West", new Vector3(-deckOffset, tier1Height - 0.25f, 0f), new Vector3(20f, 0.5f, bridgeWidth), Quaternion.identity, glassMat);
        }

        private GameObject CreateBox(string objName, Vector3 pos, Vector3 scale, Quaternion rot, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = objName;
            go.transform.SetParent(transform);
            go.transform.position = pos;
            go.transform.rotation = rot;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        private Texture2D GenerateGridTexture(int resolution, int lineThicknessPx)
        {
            Texture2D tex = new Texture2D(resolution, resolution, TextureFormat.RGBA32, true);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Trilinear;

            Color bg = Color.black;
            Color line = Color.white;

            for (int y = 0; y < resolution; y++)
            {
                for (int x = 0; x < resolution; x++)
                {
                    bool isLine = (x < lineThicknessPx || y < lineThicknessPx);
                    tex.SetPixel(x, y, isLine ? line : bg);
                }
            }

            tex.Apply();
            return tex;
        }
    }
}
