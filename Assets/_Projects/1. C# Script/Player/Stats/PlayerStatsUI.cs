using UnityEngine;
using Nova;
using NaughtyAttributes;

public class PlayerStatsUI : MonoBehaviour
{
    [Header("STATS VALUES")]
    [SerializeField] private GameObject maxHealth;
    [SerializeField] private GameObject defend;
    [SerializeField] private GameObject attackSpeed;
    [SerializeField] private GameObject damage;
    [SerializeField] private GameObject critChance;
    [SerializeField] private GameObject critDamage;
    [SerializeField] private GameObject fireCD;
    [SerializeField] private GameObject maxStamina;
    [Space(10)]
    [Foldout("StatsValue")][ReadOnly] public TextBlock maxHealthText;
    [Foldout("StatsValue")][ReadOnly] public TextBlock defendText;
    [Foldout("StatsValue")][ReadOnly] public TextBlock attackSpeedText;
    [Foldout("StatsValue")][ReadOnly] public TextBlock damageText;
    [Foldout("StatsValue")][ReadOnly] public TextBlock critChanceText;
    [Foldout("StatsValue")][ReadOnly] public TextBlock critDamageText;
    [Foldout("StatsValue")][ReadOnly] public TextBlock fireCDText;
    [Foldout("StatsValue")][ReadOnly] public TextBlock maxStaminaText;

    void Start(){
        if(PlayerStatsProvider.Instance != null){
            PlayerStatsProvider.Instance.OnStatsChanged += Refresh;
            Refresh();
        }
    }

    [Button("APPLY TEXTBLOCKS")]
    public void ApplyTextBlocks(){
        if(maxHealth != null) maxHealthText = maxHealth.GetComponentInChildren<TextBlock>();
        if(defend != null) defendText = defend.GetComponentInChildren<TextBlock>();
        if(attackSpeed != null) attackSpeedText = attackSpeed.GetComponentInChildren<TextBlock>();
        if(damage != null) damageText = damage.GetComponentInChildren<TextBlock>();
        if(critChance != null) critChanceText = critChance.GetComponentInChildren<TextBlock>();
        if(critDamage != null) critDamageText = critDamage.GetComponentInChildren<TextBlock>();
        if(fireCD != null) fireCDText = fireCD.GetComponentInChildren<TextBlock>();
        if(maxStamina != null) maxStaminaText = maxStamina.GetComponentInChildren<TextBlock>();
    }

    void OnDestroy(){
        if(PlayerStatsProvider.Instance != null)
            PlayerStatsProvider.Instance.OnStatsChanged -= Refresh;
    }

    void Refresh(){
        if(PlayerStatsProvider.Instance == null) return;
        PlayerStats s = PlayerStatsProvider.Instance.Stats;
        if(s == null) return;

        if(maxHealthText != null) maxHealthText.Text = s.maxHealth.ToString("F0");
        if(defendText != null) defendText.Text = s.defend.ToString("F0");
        if(attackSpeedText != null) attackSpeedText.Text = s.attackSpeed.ToString("F2");
        if(damageText != null) damageText.Text = s.damage.ToString("F0");
        if(critChanceText != null) critChanceText.Text = (s.critRate * 100f).ToString("F1") + "%";
        if(critDamageText != null) critDamageText.Text = (s.critDamage * 100f).ToString("F0") + "%";
        if(fireCDText != null) fireCDText.Text = s.baseFireCooldown.ToString("F2") + "s";
        if(maxStaminaText != null) maxStaminaText.Text = s.maxStamina.ToString("F0");
    }
}