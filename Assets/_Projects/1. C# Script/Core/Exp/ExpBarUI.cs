using Nova;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Shows an EXP bar. Put it on the bar's GameObject and drag in whichever parts the bar has:
/// a Slider, or an Image set to "Filled", plus optional level and EXP texts.
/// </summary>
public class ExpBarUI : MonoBehaviour
{
    public enum Track { Aura, Intellect }

    [SerializeField] private Track track = Track.Aura;

    [Header("Use ONE of these for the bar (Slider, Image or Nova UIBlock2D)")]
    [SerializeField] private Slider slider;          // Min 0, Max 1
    [SerializeField] private Image fillImage;        // Image Type = Filled
    [SerializeField] private UIBlock2D fillBlock;    // Nova UI: width is set as a percent of its parent

    [Header("Optional: gain preview behind the fill")]
    [Tooltip("Jumps to the new value at once; the main fill then grows to meet it. Image Type = Filled, placed BEHIND the main fill.")]
    [SerializeField] private Image delayFillImage;
    [SerializeField] private float fillSpeed = 0.8f; // fill per second when a delay image is used

    [Header("Optional texts")]
    [SerializeField] private TMP_Text levelText;     // shows "Lv 2"
    [SerializeField] private TMP_Text expText;       // shows "25 / 60"
    [SerializeField] private GameObject readyIcon;   // Aura only: "visit the shrine" icon

    private ExperienceManager exp;
    private float targetFill;

    private void OnEnable()
    {
        exp = ExperienceManager.Instance;
        if (exp == null) { Debug.LogWarning("[ExpBarUI] No ExperienceManager in the scene."); return; }

        exp.OnAuraExpChanged += OnExpChanged;
        exp.OnIntellectExpChanged += OnExpChanged;
        exp.OnAuraLevelUp += OnLevelChanged;
        exp.OnIntellectLevelUp += OnLevelChanged;
        exp.OnAuraReadyToLevel += Refresh;
        Refresh();
        SetMainFill(targetFill); // no animation on first show
    }

    private void OnDisable()
    {
        if (exp == null) return;
        exp.OnAuraExpChanged -= OnExpChanged;
        exp.OnIntellectExpChanged -= OnExpChanged;
        exp.OnAuraLevelUp -= OnLevelChanged;
        exp.OnIntellectLevelUp -= OnLevelChanged;
        exp.OnAuraReadyToLevel -= Refresh;
    }

    private void Update()
    {
        if (delayFillImage == null) return;
        float current = CurrentMainFill();
        SetMainFill(Mathf.MoveTowards(current, targetFill, fillSpeed * Time.unscaledDeltaTime));
    }

    private void OnExpChanged(int total, int gained) => Refresh();
    private void OnLevelChanged(int level) => Refresh();

    private void Refresh()
    {
        if (exp == null) return;

        bool aura = track == Track.Aura;
        float fill = aura ? exp.AuraProgress01() : exp.IntellectProgress01();
        int level = aura ? exp.AuraLevel : exp.IntellectLevel;
        var (current, needed) = aura ? exp.AuraLevelExp() : exp.IntellectLevelExp();

        targetFill = fill;
        if (delayFillImage != null)
        {
            delayFillImage.fillAmount = fill;
            if (fill < CurrentMainFill()) SetMainFill(fill); // new level started: reset instead of shrinking slowly
        }
        else
        {
            SetMainFill(fill);
        }

        if (levelText != null) levelText.text = $"Lv {level}";
        if (expText != null) expText.text = needed > 0 ? $"{Mathf.Min(current, needed)} / {needed}" : "MAX";
        if (readyIcon != null) readyIcon.SetActive(aura && exp.CanClaimAuraLevel);
    }

    private float CurrentMainFill()
    {
        if (slider != null) return slider.value;
        if (fillImage != null) return fillImage.fillAmount;
        if (fillBlock != null) return fillBlock.Size.X.Percent;
        return 0f;
    }

    private void SetMainFill(float value)
    {
        if (slider != null) slider.value = value;
        if (fillImage != null) fillImage.fillAmount = value;
        if (fillBlock != null)
        {
            Length3 size = fillBlock.Size;
            size.X.Percent = value; // 1 = 100% of the bar background
            fillBlock.Size = size;
        }
    }
}