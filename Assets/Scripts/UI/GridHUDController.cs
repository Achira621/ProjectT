using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace GridLegacy
{
    /// <summary>
    /// Minimalist diegetic TRON: Legacy HUD: Team Alive Counter, Speedometer,
    /// Boost Energy Bar, Graze Indicator, and Round-Over / Restart Overlay.
    /// Auto-builds its Canvas if no UI references are manually wired.
    /// </summary>
    public class GridHUDController : MonoBehaviour
    {
        [Header("Optional Manual UI References")]
        [SerializeField] private TextMeshProUGUI teamScoreText;
        [SerializeField] private TextMeshProUGUI speedText;
        [SerializeField] private Image boostFillBar;
        [SerializeField] private TextMeshProUGUI grazeText;
        [SerializeField] private GameObject roundOverPanel;
        [SerializeField] private TextMeshProUGUI roundOverTitle;

        private LightCycleController _playerCycle;

        private void Start()
        {
            if (teamScoreText == null)
            {
                BuildRuntimeHUD();
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnTeamCountsChanged += HandleTeamCountsChanged;
                GameManager.Instance.OnRoundEnded += HandleRoundEnded;
            }

            if (roundOverPanel != null) roundOverPanel.SetActive(false);
            if (grazeText != null) grazeText.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnTeamCountsChanged -= HandleTeamCountsChanged;
                GameManager.Instance.OnRoundEnded -= HandleRoundEnded;
            }
        }

        private void Update()
        {
            if (_playerCycle == null)
            {
                foreach (var cycle in FindObjectsOfType<LightCycleController>())
                {
                    if (cycle.IsPlayer)
                    {
                        _playerCycle = cycle;
                        break;
                    }
                }
            }

            if (_playerCycle == null) return;

            if (speedText != null)
            {
                int kmh = Mathf.RoundToInt(_playerCycle.CurrentSpeed * 3.8f);
                speedText.text = $"{kmh} KM/H";
            }

            if (boostFillBar != null)
            {
                boostFillBar.fillAmount = _playerCycle.BoostEnergy / Mathf.Max(1f, _playerCycle.MaxBoostEnergy);
            }

            if (grazeText != null)
            {
                grazeText.gameObject.SetActive(_playerCycle.IsAlive && _playerCycle.IsGrazing);
            }
        }

        private void HandleTeamCountsChanged(int blue, int orange)
        {
            if (teamScoreText != null)
            {
                teamScoreText.text = $"<color=#00F0FF>BLUE {blue}</color>   |   <color=#FF5500>{orange} ORANGE</color>";
            }
        }

        private void HandleRoundEnded(string winnerMessage)
        {
            if (roundOverPanel != null) roundOverPanel.SetActive(true);
            if (roundOverTitle != null) roundOverTitle.text = $"{winnerMessage}\n<size=24><color=#00F0FF>[R] RIDE AGAIN</color></size>";
        }

        private void BuildRuntimeHUD()
        {
            GameObject canvasGo = new GameObject("GridHUD_Canvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            canvasGo.AddComponent<GraphicRaycaster>();

            // Top-Center Team Score
            teamScoreText = CreateTMP(canvasGo.transform, "TeamScore", new Vector2(0.5f, 1f), new Vector2(0f, -38f), 32, TextAlignmentOptions.Center);
            teamScoreText.text = "<color=#00F0FF>BLUE 1</color>   |   <color=#FF5500>3 ORANGE</color>";

            // Bottom-Right Speedometer
            speedText = CreateTMP(canvasGo.transform, "SpeedText", new Vector2(1f, 0f), new Vector2(-140f, 75f), 36, TextAlignmentOptions.Right);
            speedText.color = new Color(0f, 0.94f, 1f);

            // Bottom-Right Boost Bar
            GameObject bgBar = new GameObject("BoostBarBG");
            bgBar.transform.SetParent(canvasGo.transform, false);
            var bgImg = bgBar.AddComponent<Image>();
            bgImg.color = new Color(0.05f, 0.1f, 0.15f, 0.8f);
            var bgRect = bgBar.GetComponent<RectTransform>();
            bgRect.anchorMin = bgRect.anchorMax = new Vector2(1f, 0f);
            bgRect.anchoredPosition = new Vector2(-150f, 38f);
            bgRect.sizeDelta = new Vector2(240f, 14f);

            GameObject fillBar = new GameObject("BoostBarFill");
            fillBar.transform.SetParent(bgBar.transform, false);
            boostFillBar = fillBar.AddComponent<Image>();
            boostFillBar.color = new Color(0f, 0.94f, 1f);
            boostFillBar.type = Image.Type.Filled;
            boostFillBar.fillMethod = Image.FillMethod.Horizontal;
            var fillRect = fillBar.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = fillRect.offsetMax = Vector2.zero;

            // Graze Indicator
            grazeText = CreateTMP(canvasGo.transform, "GrazeText", new Vector2(0.5f, 0.22f), Vector2.zero, 24, TextAlignmentOptions.Center);
            grazeText.text = "RIBBON GRAZE // +ENERGY";
            grazeText.color = Color.white;

            // Round Over Overlay
            roundOverPanel = new GameObject("RoundOverPanel");
            roundOverPanel.transform.SetParent(canvasGo.transform, false);
            var panelImg = roundOverPanel.AddComponent<Image>();
            panelImg.color = new Color(0.02f, 0.04f, 0.07f, 0.72f);
            var panelRect = roundOverPanel.GetComponent<RectTransform>();
            panelRect.anchorMin = Vector2.zero;
            panelRect.anchorMax = Vector2.one;
            panelRect.offsetMin = panelRect.offsetMax = Vector2.zero;

            roundOverTitle = CreateTMP(roundOverPanel.transform, "RoundOverTitle", new Vector2(0.5f, 0.5f), Vector2.zero, 56, TextAlignmentOptions.Center);
            roundOverTitle.color = Color.white;
        }

        private TextMeshProUGUI CreateTMP(Transform parent, string objName, Vector2 anchor, Vector2 anchoredPos, float fontSize, TextAlignmentOptions align)
        {
            GameObject go = new GameObject(objName);
            go.transform.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.fontSize = fontSize;
            tmp.alignment = align;
            tmp.fontStyle = FontStyles.Bold;
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = new Vector2(600f, 120f);
            return tmp;
        }
    }
}
