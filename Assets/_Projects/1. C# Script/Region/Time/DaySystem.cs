using UnityEngine;
using NaughtyAttributes;
using UnityEngine.InputSystem;
using System;

public class DaySystem : MonoBehaviour
{
    public static DaySystem Instance {get; private set;}

    [Header("DAY")]
    [SerializeField] private float dayDuration = 15f;
    [SerializeField] private int startHour = 7;
    [SerializeField] private int startMinute = 30;

    [ReadOnly] public int currentDay = 1;
    [ReadOnly] public string region;
    [ReadOnly] public int currentMinuteOfDay;
    [ReadOnly] public int previousMinuteOfDay;
    [ReadOnly] public string currentTimeDisplay;

    [Header("REFERENCES")]
    [SerializeField] private HUDUI hudUI;

    private float inGameMinutesPerSecond;
    private float accumulatedMinutes;

    public event Action<int, int> OnTimeChanged;
    public event Action<int> OnDayChanged;

    public int CurrentMinuteOfDay => currentMinuteOfDay;
    public int CurrentHour => TimeOfDay.Hour(currentMinuteOfDay);
    public int CurrentMinute => TimeOfDay.Minute(currentMinuteOfDay);
    public string CurrentTimeDisplay => currentTimeDisplay;

    void Awake(){
        if(Instance == null) Instance = this;
        else{
            Destroy(gameObject);
            return;
        }
    }

    void Start(){
        inGameMinutesPerSecond = TimeOfDay.MinutesPerDay / Mathf.Max(0.01f, dayDuration * 60f);

        accumulatedMinutes = TimeOfDay.At(startHour, startMinute);
        currentMinuteOfDay = Mathf.FloorToInt(accumulatedMinutes) % TimeOfDay.MinutesPerDay;
        previousMinuteOfDay = currentMinuteOfDay;
        currentTimeDisplay = TimeOfDay.FormatAmPm(currentMinuteOfDay);

        if(hudUI != null){
            hudUI.UpdateTime(currentTimeDisplay);
            hudUI.UpdateDay(currentDay);
        }
        OnTimeChanged?.Invoke(CurrentHour, CurrentMinute);
    }

    void Update() => HandleDayProgression();
    void AdvanceDay(){
        currentDay++;
        OnDayChanged?.Invoke(currentDay);
    }

    void HandleDayProgression(){
        previousMinuteOfDay = currentMinuteOfDay;

        accumulatedMinutes += inGameMinutesPerSecond * Time.deltaTime;

        int wrapped = Mathf.FloorToInt(accumulatedMinutes);
        currentMinuteOfDay = wrapped % TimeOfDay.MinutesPerDay;

        if(accumulatedMinutes >= TimeOfDay.MinutesPerDay){
            accumulatedMinutes -= TimeOfDay.MinutesPerDay * Mathf.Floor(accumulatedMinutes / TimeOfDay.MinutesPerDay);
            AdvanceDay();
            if(hudUI != null) hudUI.UpdateDay(currentDay);
        }

        if(currentMinuteOfDay != previousMinuteOfDay){
            currentTimeDisplay = TimeOfDay.FormatAmPm(currentMinuteOfDay);
            if(hudUI != null) hudUI.UpdateTime(currentTimeDisplay);
            OnTimeChanged?.Invoke(CurrentHour, CurrentMinute);
        }
    }

    public void RestoreTime(CalendarData data){
        if(data == null) return;

        int m = ((data.currentMinuteOfDay % TimeOfDay.MinutesPerDay) + TimeOfDay.MinutesPerDay) % TimeOfDay.MinutesPerDay;
        accumulatedMinutes = m;
        currentMinuteOfDay = m;
        previousMinuteOfDay = m;
        currentTimeDisplay = !string.IsNullOrEmpty(data.currentTimeDisplay) ? data.currentTimeDisplay : TimeOfDay.FormatAmPm(m);

        if(hudUI != null) hudUI.UpdateTime(currentTimeDisplay);
        OnTimeChanged?.Invoke(CurrentHour, CurrentMinute);
    }

    public void RestoreDay(int totalDays){
        currentDay = Mathf.Max(1, totalDays + 1);
        if(hudUI != null) hudUI.UpdateDay(currentDay);
    }

    public void SnapshotTime(CalendarData data){
        if(data == null) return;
        data.currentMinuteOfDay = currentMinuteOfDay;
        data.currentTimeDisplay = currentTimeDisplay;
    }

    public bool CrossedMinute(int targetMinuteOfDay){
        int t = ((targetMinuteOfDay % TimeOfDay.MinutesPerDay) + TimeOfDay.MinutesPerDay) % TimeOfDay.MinutesPerDay;
        int p = previousMinuteOfDay;
        int c = currentMinuteOfDay;

        if(p == c) return false;
        if(p < c) return t > p && t <= c;
        return t > p || t <= c;
    }

    public bool IsTimeBetween(int fromInclusive, int toExclusive) => TimeOfDay.IsBetween(currentMinuteOfDay, fromInclusive, toExclusive);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics(){
        if(Instance != null) Instance = null;
    }
}