using UnityEngine;
using NaughtyAttributes;

[RequireComponent(typeof(CoreTextField))]
public class CoreSearchField : MonoBehaviour
{
    [Header("REFERENCES")]
    [SerializeField] private CoreTextField textField;

    [Header("SEARCH")]
    [SerializeField] private CoreTextField.InputFilter filter = CoreTextField.InputFilter.All;
    [SerializeField] private bool caseSensitive = false;
    [SerializeField] private bool trimWhitespace = true;
    [SerializeField] private float debounce = 0.1f;

    [Header("QUICK DEBUG")]
    [SerializeField, ReadOnly] private string query = "";

    public string Query => query;
    public bool HasQuery => !string.IsNullOrEmpty(query);

    public event System.Action<string> OnQueryChanged;

    private float debounceTimer;
    private bool debouncePending;
    private string pendingQuery = "";

    void Awake(){
        if(textField == null) textField = GetComponent<CoreTextField>();
        if(textField == null) return;

        textField.SetFilter(filter);
        textField.OnTextChanged += HandleTextChanged;
    }

    void OnDestroy(){
        if(textField == null) return;
        textField.OnTextChanged -= HandleTextChanged;
    }

    void Update(){
        if(!debouncePending) return;

        debounceTimer -= Time.unscaledDeltaTime;
        if(debounceTimer > 0f) return;

        debouncePending = false;
        Apply(pendingQuery);
    }

    void HandleTextChanged(string text){
        string normalized = Normalize(text);

        if(debounce <= 0f){
            Apply(normalized);
            return;
        }

        pendingQuery = normalized;
        debounceTimer = debounce;
        debouncePending = true;
    }

    void Apply(string normalized){
        if(query == normalized) return;

        query = normalized;
        OnQueryChanged?.Invoke(query);
    }

    string Normalize(string raw){
        if(raw == null) return "";

        string result = trimWhitespace ? raw.Trim() : raw;
        if(!caseSensitive) result = result.ToLowerInvariant();

        return result;
    }

    public bool Matches(string candidate){
        if(!HasQuery) return true;
        if(string.IsNullOrEmpty(candidate)) return false;

        string c = Normalize(candidate);
        return c.Contains(query);
    }

    public void SetQuery(string text, bool notify = true){
        if(textField != null) textField.SetText(text, notify: false);

        string normalized = Normalize(text);
        pendingQuery = normalized;
        debouncePending = false;

        if(notify) Apply(normalized);
        else query = normalized;
    }

    public void Clear(bool notify = true) => SetQuery("", notify);
    public void SetFilter(CoreTextField.InputFilter newFilter){
        filter = newFilter;
        if(textField != null) textField.SetFilter(newFilter);
    }
    public void SetInteractable(bool enable){
        if(textField != null) textField.SetInteractable(enable);
    }
}