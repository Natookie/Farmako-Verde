using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Nova;
using NaughtyAttributes;
using TMPro;

public class DialogueManager : MonoBehaviour
{
    public static DialogueManager Instance { get; private set; }

    [Header("UI REFERENCES")]
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private TextBlock speakerNameText;
    [SerializeField] private UIBlock2D characterPortrait;
    [SerializeField] private Transform choicesContainer;
    [SerializeField] private GameObject choiceButtonPrefab;

    [Header("LETTER ROWS")]
    [SerializeField] private Transform row1Parent;
    [SerializeField] private Transform row2Parent;
    [SerializeField] private Transform row3Parent;
    [SerializeField] private GameObject letterPrefab;
    [SerializeField] private int letterCount = 10;

    [Header("LETTER ARRAYS")]
    [SerializeField, ReadOnly] private GameObject[] row1Letters;
    [SerializeField, ReadOnly] private GameObject[] row2Letters;
    [SerializeField, ReadOnly] private GameObject[] row3Letters;

    [Header("TYPING")]
    [SerializeField] private float textRevealSpeed = 0.05f;
    [SerializeField] private float commaDelayMultiplier = 3f;
    [SerializeField] private float periodDelayMultiplier = 5f;
    [SerializeField] private float tildeDelayMultiplier = 8f;

    [Header("INPUT")]
    [SerializeField] private float continueCooldown = 0.25f;

    [Header("QUICK DEBUG")]
    [SerializeField, ReadOnly] public int revealedCount;
    [SerializeField, ReadOnly] public int totalVisibleChars;
    [SerializeField, ReadOnly] public Speaker currentTalkSpeaker;

    public System.Action OnDialogueEnded;

    private static readonly Regex tagPattern = new Regex(@"<[^>]+>", RegexOptions.Compiled);

    private struct RevealStep {
        public int row;
        public int col;
        public char ch;
    }

    private DialogueNode currentNode;
    private DialogueGraph currentGraph;
    private string visibleText;
    private int revealIndex;
    private float revealTimer;
    private bool isRevealing;
    private float continueArmedAt;

    private GameObject[][] rows;
    private TMP_Text[][] rowTexts;
    private PanelItem[][] rowPanelItems;

    private readonly List<RevealStep> revealQueue = new List<RevealStep>();
    private readonly List<GameObject> choiceInstances = new List<GameObject>();

    #region EDITOR BUTTONS
    [Button("Initialize Letters", EButtonEnableMode.Editor)]
    void InitializeLettersEditor(){
        InitializeLetters();
        MarkDirty();
    }

    [Button("Spawn Letters", EButtonEnableMode.Editor)]
    void SpawnLettersEditor(){
        if(letterPrefab == null){
            Debug.LogWarning("DialogueManager: letterPrefab is not assigned.");
            return;
        }

        if(letterCount <= 0){
            Debug.LogWarning("DialogueManager: letterCount must be > 0.");
            return;
        }

        ClearChildren(row1Parent);
        ClearChildren(row2Parent);
        ClearChildren(row3Parent);

        SpawnInto(row1Parent, letterCount);
        SpawnInto(row2Parent, letterCount);
        SpawnInto(row3Parent, letterCount);

        InitializeLetters();
        MarkDirty();
    }

    void ClearChildren(Transform parent){
        if(parent == null) return;

        List<GameObject> toRemove = new List<GameObject>();
        for(int i = 0; i < parent.childCount; i++)
            toRemove.Add(parent.GetChild(i).gameObject);

        foreach(GameObject go in toRemove)
            DestroyImmediate(go);
    }

    void SpawnInto(Transform parent, int count){
        if(parent == null) return;

        for(int i = 0; i < count; i++){
            GameObject instance = Instantiate(letterPrefab, parent);
            instance.name = $"{letterPrefab.name}_{i}";
        }
    }

    void MarkDirty(){
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
        if(gameObject.scene.IsValid())
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
    }
    #endregion

    #region LIFECYCLE
    void Awake(){
        if(Instance == null) Instance = this;
        else{
            Destroy(gameObject);
            return;
        }

        InitializeLetters();
    }

    void InitializeLetters(){
        row1Letters = CollectChildren(row1Parent);
        row2Letters = CollectChildren(row2Parent);
        row3Letters = CollectChildren(row3Parent);

        rows = new GameObject[][] { row1Letters, row2Letters, row3Letters };
        CacheLetterComponents();
        HideAllLetters();
    }

    GameObject[] CollectChildren(Transform parent){
        if(parent == null) return new GameObject[0];

        GameObject[] result = new GameObject[parent.childCount];
        for(int i = 0; i < parent.childCount; i++)
            result[i] = parent.GetChild(i).gameObject;

        return result;
    }

    void CacheLetterComponents(){
        rowTexts = new TMP_Text[rows.Length][];
        rowPanelItems = new PanelItem[rows.Length][];

        for(int r = 0; r < rows.Length; r++){
            GameObject[] rowLetters = rows[r];
            int count = rowLetters != null ? rowLetters.Length : 0;

            rowTexts[r] = new TMP_Text[count];
            rowPanelItems[r] = new PanelItem[count];

            for(int c = 0; c < count; c++){
                GameObject letter = rowLetters[c];
                if(letter == null) continue;

                rowTexts[r][c] = letter.GetComponentInChildren<TMP_Text>(true);
                rowPanelItems[r][c] = letter.GetComponent<PanelItem>();
                if(rowPanelItems[r][c] == null)
                    rowPanelItems[r][c] = letter.GetComponentInChildren<PanelItem>(true);
            }
        }
    }

    void Update(){
        if(dialoguePanel == null || !dialoguePanel.activeSelf) return;

        if(isRevealing) TickReveal();
        if(Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            HandleLeftClick();
    }
    #endregion

    #region DIALOGUE FLOW
    public void StartDialogue(DialogueGraph graph, Speaker talkSpeaker = null){
        currentTalkSpeaker = talkSpeaker;
        currentGraph = graph;
        currentNode = graph.GetStartNode();
        if(currentNode == null){
            Debug.LogWarning("Dialogue graph has no start node!");
            return;
        }

        dialoguePanel.SetActive(true);
        ShowDialogueNode(currentNode);
    }

    void ShowDialogueNode(DialogueNode node){
        ClearChoices();
        currentNode = node;

        if(node.speaker != null){
            speakerNameText.Text = DialogueTextFormatter.Resolve(node.speaker.speakerName);
            Sprite portrait = node.speaker.GetPortrait(node.portraitIndex);
            if(portrait != null) characterPortrait.SetImage(portrait);
        }
        else speakerNameText.Text = "";

        BeginReveal(DialogueTextFormatter.Resolve(node.dialogueText));

        if(node.HasChoices) SetupChoices(node);
    }
    #endregion

    #region TYPEWRITER
    void BeginReveal(string rawText){
        visibleText = StripTags(rawText ?? "");
        revealIndex = 0;
        revealTimer = 0f;
        isRevealing = true;
        revealedCount = 0;
        totalVisibleChars = visibleText.Length;
        continueArmedAt = Time.unscaledTime + continueCooldown;

        HideAllLetters();
        BuildRevealQueue();

        if(revealQueue.Count == 0){
            isRevealing = false;
            continueArmedAt = Time.unscaledTime + continueCooldown;
            return;
        }

        RevealNextChar();
    }

    void BuildRevealQueue(){
        revealQueue.Clear();

        int rowCapacity = GetRowCapacity();
        if(rowCapacity <= 0){
            Debug.LogWarning("DialogueManager: row capacity is 0, no letters to reveal.");
            return;
        }

        List<string> chunks = ChunkText(visibleText, rowCapacity, rows.Length);

        for(int r = 0; r < chunks.Count; r++){
            string chunk = chunks[r];
            for(int c = 0; c < chunk.Length; c++)
                revealQueue.Add(new RevealStep { row = r, col = c, ch = chunk[c] });
        }
    }

    int GetRowCapacity(){
        if(rows == null || rows.Length == 0) return 0;
        if(rows[0] == null) return 0;
        return rows[0].Length;
    }

    List<string> ChunkText(string text, int rowCapacity, int maxRows){
        List<string> result = new List<string>();
        if(string.IsNullOrEmpty(text)) return result;
        if(rowCapacity <= 0 || maxRows <= 0) return result;

        string[] words = text.Split(' ');
        string current = "";

        for(int w = 0; w < words.Length; w++){
            string word = words[w];
            if(string.IsNullOrEmpty(word)) continue;

            int needed = word.Length + (current.Length > 0 ? 1 : 0);

            if(current.Length + needed <= rowCapacity){
                if(current.Length > 0) current += " ";
                current += word;
                continue;
            }

            if(current.Length > 0){
                result.Add(current);
                if(result.Count >= maxRows) return result;
                current = "";
            }

            if(word.Length > rowCapacity){
                int offset = 0;
                while(offset < word.Length){
                    int take = Mathf.Min(rowCapacity, word.Length - offset);
                    string chunk = word.Substring(offset, take);
                    offset += take;

                    if(offset < word.Length){
                        result.Add(chunk);
                        if(result.Count >= maxRows) return result;
                    }
                    else current = chunk;
                }
            }
            else{
                current = word;
            }
        }

        if(current.Length > 0 && result.Count < maxRows)
            result.Add(current);

        return result;
    }

    void TickReveal(){
        if(!isRevealing) return;
        if(revealIndex >= revealQueue.Count){
            isRevealing = false;
            continueArmedAt = Time.unscaledTime + continueCooldown;
            return;
        }

        revealTimer -= Time.deltaTime;
        if(revealTimer > 0f) return;

        RevealNextChar();
    }

    void RevealNextChar(){
        if(revealIndex >= revealQueue.Count){
            isRevealing = false;
            continueArmedAt = Time.unscaledTime + continueCooldown;
            return;
        }

        RevealStep step = revealQueue[revealIndex];
        revealIndex++;
        revealedCount = revealIndex;

        ApplyStep(step, animate: true);

        revealTimer = GetCharDelay(step.ch);

        if(revealIndex >= revealQueue.Count){
            isRevealing = false;
            continueArmedAt = Time.unscaledTime + continueCooldown;
        }
    }

    void ApplyStep(RevealStep step, bool animate){
        if(step.row < 0 || step.row >= rows.Length) return;
        GameObject[] rowLetters = rows[step.row];
        if(rowLetters == null || step.col < 0 || step.col >= rowLetters.Length) return;

        GameObject letter = rowLetters[step.col];
        if(letter == null) return;

        TMP_Text text = rowTexts[step.row][step.col];
        if(text != null)
            text.text = step.ch == ' ' ? "\u00A0" : step.ch.ToString();

        letter.SetActive(true);

        PanelItem panelItem = rowPanelItems[step.row][step.col];
        if(panelItem != null){
            if(animate) panelItem.PopIn();
            else panelItem.SnapToScale(Vector3.one);
        }
    }

    float GetCharDelay(char c){
        switch(c){
            case ',': return textRevealSpeed * commaDelayMultiplier;
            case '.': return textRevealSpeed * periodDelayMultiplier;
            case '~': return textRevealSpeed * tildeDelayMultiplier;
            default:  return textRevealSpeed;
        }
    }

    bool IsTextFullyRevealed() => !isRevealing && revealIndex >= revealQueue.Count;

    void SkipReveal(){
        for(int i = 0; i < revealQueue.Count; i++){
            RevealStep step = revealQueue[i];

            if(step.row < 0 || step.row >= rows.Length) continue;
            GameObject[] rowLetters = rows[step.row];
            if(rowLetters == null || step.col < 0 || step.col >= rowLetters.Length) continue;

            GameObject letter = rowLetters[step.col];
            if(letter == null) continue;

            TMP_Text text = rowTexts[step.row][step.col];
            if(text != null) text.text = step.ch == ' ' ? "\u00A0" : step.ch.ToString();

            if(!letter.activeSelf) letter.SetActive(true);

            PanelItem panelItem = rowPanelItems[step.row][step.col];
            if(panelItem != null) panelItem.SnapToScale(Vector3.one);
        }

        revealIndex = revealQueue.Count;
        revealedCount = revealIndex;
        isRevealing = false;
        continueArmedAt = Time.unscaledTime + continueCooldown;
    }

    void HideAllLetters(){
        if(rows == null) return;

        for(int r = 0; r < rows.Length; r++){
            GameObject[] rowLetters = rows[r];
            if(rowLetters == null) continue;

            for(int c = 0; c < rowLetters.Length; c++){
                GameObject letter = rowLetters[c];
                if(letter == null) continue;

                if(rowPanelItems != null && r < rowPanelItems.Length && rowPanelItems[r] != null && c < rowPanelItems[r].Length && rowPanelItems[r][c] != null)
                    rowPanelItems[r][c].SnapToScale(Vector3.zero);

                letter.SetActive(false);
            }
        }
    }

    string StripTags(string input){
        if(string.IsNullOrEmpty(input)) return "";
        return tagPattern.Replace(input, "");
    }
    #endregion

    #region INPUT
    void HandleLeftClick(){
        if(currentNode == null) return;

        if(!IsTextFullyRevealed()){
            SkipReveal();
            return;
        }

        if(Time.unscaledTime < continueArmedAt) return;

        if(currentNode.HasChoices) return;

        DialogueNode next = currentNode.GetNextNode();
        if(next != null) ShowDialogueNode(next);
        else EndDialogue();
    }
    #endregion

    #region CHOICES
    void SetupChoices(DialogueNode node){
        for(int i = 0; i < node.choices.Count; i++){
            DialogueChoice choice = node.choices[i];

            GameObject choiceObj = Instantiate(choiceButtonPrefab, choicesContainer);
            choiceObj.name = $"Choice_{i}";

            TextBlock choiceText = choiceObj.GetComponentInChildren<TextBlock>();
            if(choiceText != null) choiceText.Text = DialogueTextFormatter.Resolve(choice.choiceText);

            UIBlock2D block = choiceObj.GetComponent<UIBlock2D>();
            if(block != null){
                int capturedIndex = i;
                DialogueNode capturedNode = node;
                block.AddGestureHandler<Gesture.OnClick>(_ => SelectChoice(capturedNode, capturedIndex));
            }

            choiceInstances.Add(choiceObj);
        }
    }

    public void SelectChoice(DialogueNode sourceNode, int choiceIndex){
        ClearChoices();
        DialogueNode next = sourceNode.GetNextNode(choiceIndex);
        if(next != null) ShowDialogueNode(next);
        else EndDialogue();
    }

    void ClearChoices(){
        for(int i = 0; i < choiceInstances.Count; i++){
            if(choiceInstances[i] != null) Destroy(choiceInstances[i]);
        }
        choiceInstances.Clear();
    }
    #endregion

    void EndDialogue(){
        DialogueNode endingNode = currentNode;
        DialogueGraph endingGraph = currentGraph;
        Speaker talkSpeaker = currentTalkSpeaker;
        currentTalkSpeaker = null;

        dialoguePanel.SetActive(false);
        ClearChoices();
        HideAllLetters();

        currentNode = null;
        currentGraph = null;
        visibleText = "";
        revealIndex = 0;
        isRevealing = false;
        revealedCount = 0;
        totalVisibleChars = 0;
        revealQueue.Clear();

        endingNode?.onEndAction?.Execute();
        endingGraph?.onEndAction?.Execute();

        if(talkSpeaker != null)
            QuestEvents.TalkedTo(talkSpeaker);

        OnDialogueEnded?.Invoke();
    }
}