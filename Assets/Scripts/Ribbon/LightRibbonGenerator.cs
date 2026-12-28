using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace GridLegacy
{
    /// <summary>
    /// Extrudes a continuous 3D glowing Light Ribbon mesh behind the Light Cycle
    /// and registers segments with RibbonCollisionManager.
    /// </summary>
    public class LightRibbonGenerator : MonoBehaviour
    {
        [Header("Ribbon Dimensions")]
        [SerializeField] private float ribbonHeight = 1.8f;
        [SerializeField] private float minSegmentLength = 0.75f;
        [SerializeField] private float rearOffset = 1.4f;
        [SerializeField] private float dissolveDuration = 0.55f;

        [Header("Material")]
        [SerializeField] private Material ribbonBaseMaterial;

        private LightCycleController _owner;
        private GameObject _ribbonObject;
        private Mesh _mesh;
        private MeshRenderer _renderer;
        private Material _runtimeMaterial;

        private readonly List<Vector3> _vertices = new List<Vector3>(1024);
        private readonly List<int> _triangles = new List<int>(2048);
        private Vector3 _lastAnchorPos;
        private int _segmentCount;
        private bool _isActive;

        public void Initialize(LightCycleController owner, Color neonColor)
        {
            _owner = owner;
            _segmentCount = 0;
            _vertices.Clear();
            _triangles.Clear();

            _ribbonObject = new GameObject($"LightRibbon_Cycle_{owner.CycleId}");
            var mf = _ribbonObject.AddComponent<MeshFilter>();
            _renderer = _ribbonObject.AddComponent<MeshRenderer>();

            _mesh = new Mesh { name = $"RibbonMesh_{owner.CycleId}" };
            _mesh.MarkDynamic();
            mf.sharedMesh = _mesh;

            if (ribbonBaseMaterial != null)
            {
                _runtimeMaterial = new Material(ribbonBaseMaterial);
            }
            else
            {
                Shader urpUnlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
                _runtimeMaterial = new Material(urpUnlit);
            }

            // HDR emissive color for URP Bloom
            Color hdrColor = neonColor * 3.2f;
            _runtimeMaterial.color = hdrColor;
            if (_runtimeMaterial.HasProperty("_BaseColor"))
                _runtimeMaterial.SetColor("_BaseColor", hdrColor);
            if (_runtimeMaterial.HasProperty("_EmissionColor"))
                _runtimeMaterial.SetColor("_EmissionColor", hdrColor);

            _renderer.sharedMaterial = _runtimeMaterial;
            _renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            _lastAnchorPos = owner.transform.position - owner.transform.forward * rearOffset;
            AppendVertexPair(_lastAnchorPos);
            _isActive = true;
        }

        public void TickRibbon(Vector3 cyclePos)
        {
            if (!_isActive || _owner == null) return;

            Vector3 anchor = cyclePos - _owner.transform.forward * rearOffset;
            float dist = Vector3.Distance(anchor, _lastAnchorPos);
            if (dist < minSegmentLength) return;

            AppendVertexPair(anchor);
            AddQuadTriangles();

            if (RibbonCollisionManager.Instance != null)
            {
                RibbonCollisionManager.Instance.RegisterSegment(_owner.CycleId, _segmentCount, _lastAnchorPos, anchor);
            }

            _segmentCount++;
            _lastAnchorPos = anchor;
            RebuildMesh();
        }

        private void AppendVertexPair(Vector3 basePos)
        {
            _vertices.Add(basePos);
            _vertices.Add(basePos + Vector3.up * ribbonHeight);
        }

        private void AddQuadTriangles()
        {
            int count = _vertices.Count;
            if (count < 4) return;

            int b0 = count - 4;
            int t0 = count - 3;
            int b1 = count - 2;
            int t1 = count - 1;

            // Double-sided quad
            _triangles.Add(b0); _triangles.Add(t0); _triangles.Add(t1);
            _triangles.Add(b0); _triangles.Add(t1); _triangles.Add(b1);

            _triangles.Add(b0); _triangles.Add(t1); _triangles.Add(t0);
            _triangles.Add(b0); _triangles.Add(b1); _triangles.Add(t1);
        }

        private void RebuildMesh()
        {
            _mesh.SetVertices(_vertices);
            _mesh.SetTriangles(_triangles, 0);
            _mesh.RecalculateNormals();
            _mesh.RecalculateBounds();
        }

        public void DissolveAndDestroy()
        {
            _isActive = false;
            if (RibbonCollisionManager.Instance != null && _owner != null)
            {
                RibbonCollisionManager.Instance.RemoveCycleSegments(_owner.CycleId);
            }

            if (_ribbonObject != null)
            {
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.StartCoroutine(DissolveRoutine());
                }
                else
                {
                    Destroy(_ribbonObject);
                }
            }
        }

        private IEnumerator DissolveRoutine()
        {
            float elapsed = 0f;
            Color startColor = _runtimeMaterial.color;
            Color flashColor = Color.white * 4f;

            while (elapsed < dissolveDuration && _ribbonObject != null)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / dissolveDuration;
                Color c = Color.Lerp(flashColor, Color.black, t);
                c.a = 1f - t;
                _runtimeMaterial.color = c;
                if (_runtimeMaterial.HasProperty("_BaseColor"))
                    _runtimeMaterial.SetColor("_BaseColor", c);
                yield return null;
            }

            if (_ribbonObject != null) Destroy(_ribbonObject);
            if (_runtimeMaterial != null) Destroy(_runtimeMaterial);
            if (_mesh != null) Destroy(_mesh);
        }
    }
}
