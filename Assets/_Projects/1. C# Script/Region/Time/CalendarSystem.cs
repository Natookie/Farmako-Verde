using UnityEngine;
using NaughtyAttributes;
using System;

public class CalendarSystem : MonoBehaviour
{
    public static CalendarSystem Instance { get; private set; }

    [Header("CALENDAR")]
    [Tooltip("Length in days of each month")]
    [SerializeField] private int[] monthLengths = { 31, 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31 };
    [SerializeField] private int startYear = 1;
    [SerializeField] private int startMonth = 1;
    [SerializeField] private int startDayOfMonth = 1;

    [Header("QUICK DEBUG")]
    [ReadOnly] public int currentYear;
    [ReadOnly] public int currentMonth;
    [ReadOnly] public int currentDayOfMonth;
    [ReadOnly] public int totalDays;

    public event Action<int, int, int> OnDateChanged;

    public int Year => currentYear;
    public int Month => currentMonth;
    public int DayOfMonth => currentDayOfMonth;
    public int DaysInMonth => GetMonthLength(currentMonth);
    public int MonthsInYear => monthLengths != null ? monthLengths.Length : 12;
    public int DaysInYear => SumYear();
    public int CurrentDayNumber => totalDays + 1;

    void Awake(){
        if(Instance == null) Instance = this;
        else{
            Destroy(gameObject);
            return;
        }
    }

    void Start(){
        currentYear = Mathf.Max(1, startYear);
        currentMonth = Mathf.Clamp(startMonth, 1, Mathf.Max(1, MonthsInYear));
        currentDayOfMonth = Mathf.Clamp(startDayOfMonth, 1, GetMonthLength(currentMonth));
        totalDays = 0;

        if(DaySystem.Instance != null) DaySystem.Instance.OnDayChanged += HandleDayChanged;
        OnDateChanged?.Invoke(currentYear, currentMonth, currentDayOfMonth);
    }

    void OnDestroy(){
        if(DaySystem.Instance != null) DaySystem.Instance.OnDayChanged -= HandleDayChanged;
    }

    void HandleDayChanged(int dayNumber) => AdvanceOneDay();
    public void AdvanceOneDay(){
        totalDays++;
        currentDayOfMonth++;

        if(currentDayOfMonth > GetMonthLength(currentMonth)){
            currentDayOfMonth = 1;
            currentMonth++;

            if(currentMonth > MonthsInYear){
                currentMonth = 1;
                currentYear++;
            }
        }

        OnDateChanged?.Invoke(currentYear, currentMonth, currentDayOfMonth);
    }

    int GetMonthLength(int month){
        if(monthLengths == null || monthLengths.Length == 0) return 28;
        int idx = Mathf.Clamp(month - 1, 0, monthLengths.Length - 1);
        return Mathf.Max(1, monthLengths[idx]);
    }

    int SumYear(){
        if(monthLengths == null) return 0;
        int sum = 0;
        for(int i = 0; i < monthLengths.Length; i++)
            sum += Mathf.Max(1, monthLengths[i]);
        return sum;
    }

    public string GetMonthName(int month){
        if(monthLengths == null || month < 1 || month > monthLengths.Length) return "";
        return "Month " + month;
    }

    public bool IsLeapYear(int year){
        return monthLengths != null && monthLengths.Length > 1 && monthLengths[1] == 29;
    }

    public int GetDayOfYear(){
        int day = currentDayOfMonth;
        for(int i = 1; i < currentMonth; i++)
            day += GetMonthLength(i);
        return day;
    }

    public void Snapshot(CalendarData data){
        if(data == null) return;
        data.currentYear = currentYear;
        data.currentMonth = currentMonth;
        data.currentDayOfMonth = currentDayOfMonth;
        data.totalDays = totalDays;
    }

    public void Restore(CalendarData data){
        if(data == null) return;

        currentYear = Mathf.Max(1, data.currentYear);
        currentMonth = Mathf.Clamp(data.currentMonth, 1, Mathf.Max(1, MonthsInYear));
        currentDayOfMonth = Mathf.Clamp(data.currentDayOfMonth, 1, GetMonthLength(currentMonth));
        totalDays = Mathf.Max(0, data.totalDays);

        OnDateChanged?.Invoke(currentYear, currentMonth, currentDayOfMonth);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics(){
        if(Instance != null) Instance = null;
    }
}