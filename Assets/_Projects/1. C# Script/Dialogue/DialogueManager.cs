using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;
using System.Collections.Generic;
using Nova;
using TMPro;

public class DialogueManager : MonoBehaviour
{
    public static DialogueManager Instance { get; private set; }

    [Header("UI REFERENCES")]
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private TextBlock speakerNameText;
    [SerializeField] private TextBlock dialogueText;
    [SerializeField] private UIBlock2D characterPortrait;
    [SerializeField] private Transform choicesContainer;
    [SerializeField] private GameObject choiceButtonPrefab;

    [Header("TYPING")]
    [SerializeField] private float textRevealSpeed = 0.05f;
    [SerializeField] private float commaDelayMultiplier = 3f;
    [SerializeField] private float periodDelayMultiplier = 5f;
    [SerializeField] private float tildeDelayMultiplier = 8f;

    [Header("POP EFFECT")]
    [SerializeField] private bool enablePop = true;
    [SerializeField] private float popStartScale = 1.6f;
    [SerializeField] private float popDuration = 0.12f;

    private PanelAnimator panelAnimator;

    private class ActivePop{
        public int charIndex;
        public float timer;
    }

    private DialogueNode currentNode;
    private string fullText;
    private int revealIndex;
    private float revealTimer;
    private bool isRevealing;

    private TMP_Text tmpText;
    private readonly List<ActivePop> activePops = new List<ActivePop>();

    void Awake(){
        if(Instance == null) Instance = this;
        else{
            Destroy(gameObject);
            return;
        }

        if(dialogueText != null){
            tmpText = dialogueText.GetComponent<TMP_Text>();
            if(tmpText == null) tmpText = dialogueText.GetComponentInChildren<TMP_Text>();
        }

        panelAnimator = GetComponent<PanelAnimator>();
    }

    void Update(){
        if(dialoguePanel == null || !dialoguePanel.activeSelf) return;

        if(isRevealing) TickReveal();

        if(Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            HandleLeftClick();
    }

    void LateUpdate(){
        if(dialoguePanel == null || !dialoguePanel.activeSelf) return;
        if(tmpText == null) return;
        if(activePops.Count == 0) return;

        TickPops();
    }

    public void StartDialogue(DialogueGraph graph){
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

    #region TYPEWRITER
    void BeginReveal(string rawText){
        fullText = rawText ?? "";
        revealIndex = 0;
        revealTimer = 0f;
        isRevealing = true;

        ClearPops();

        if(tmpText != null){
            tmpText.text = fullText;
            tmpText.maxVisibleCharacters = 0;
            tmpText.ForceMeshUpdate();
        }
        else dialogueText.Text = "";
    }

    void TickReveal(){
        if(tmpText == null){
            FallbackReveal();
            return;
        }

        int total = tmpText.textInfo.characterCount;
        if(tmpText.maxVisibleCharacters >= total){
            tmpText.maxVisibleCharacters = total;
            isRevealing = false;
            return;
        }

        revealTimer -= Time.deltaTime;
        if(revealTimer > 0f) return;

        int visible = tmpText.maxVisibleCharacters;

        if(visible >= total){
            isRevealing = false;
            return;
        }

        int sourceIndex = tmpText.textInfo.characterInfo[visible].index;
        char c = sourceIndex < fullText.Length ? fullText[sourceIndex] : ' ';

        visible++;
        tmpText.maxVisibleCharacters = visible;

        if(enablePop) TriggerPop(visible - 1);

        revealTimer = GetCharDelay(c);
    }

    void FallbackReveal(){
        if(revealIndex >= fullText.Length){
            dialogueText.Text = fullText;
            isRevealing = false;
            return;
        }

        revealTimer -= Time.deltaTime;
        if(revealTimer > 0f) return;

        char c = fullText[revealIndex];

        if(c == '<'){
            int close = fullText.IndexOf('>', revealIndex);
            revealIndex = close >= 0 ? close + 1 : fullText.Length;
            dialogueText.Text = fullText.Substring(0, revealIndex);
            revealTimer = 0f;
        }
        else{
            revealIndex++;
            dialogueText.Text = fullText.Substring(0, revealIndex);
            revealTimer = GetCharDelay(c);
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

    bool IsTextFullyRevealed(){
        if(tmpText != null) return !isRevealing && tmpText.maxVisibleCharacters >= tmpText.textInfo.characterCount;
        return !isRevealing && dialogueText.Text == fullText;
    }

    void SkipReveal(){
        if(tmpText != null){
            tmpText.maxVisibleCharacters = tmpText.textInfo.characterCount;
        }
        else{
            revealIndex = fullText.Length;
            dialogueText.Text = fullText;
        }

        isRevealing = false;
        ClearPops();
    }
    #endregion

    #region POP
    void TriggerPop(int charIndex){
        activePops.Add(new ActivePop{ charIndex = charIndex, timer = 0f });
    }

    void TickPops(){
        tmpText.ForceMeshUpdate();

        float dt = Time.deltaTime;

        for(int i = activePops.Count - 1; i >= 0; i--){
            ActivePop pop = activePops[i];
            pop.timer += dt;

            float t = Mathf.Clamp01(pop.timer / Mathf.Max(0.01f, popDuration));

            if(t >= 1f){
                activePops.RemoveAt(i);
                continue;
            }

            float scale = Mathf.Lerp(popStartScale, 1f, t);
            ApplyCharScale(pop.charIndex, scale);
        }

        tmpText.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);
    }

    void ApplyCharScale(int charIndex, float scale){
        if(tmpText == null) return;
        if(charIndex < 0 || charIndex >= tmpText.textInfo.characterCount) return;

        TMP_TextInfo textInfo = tmpText.textInfo;
        TMP_CharacterInfo charInfo = textInfo.characterInfo[charIndex];
        if(!charInfo.isVisible) return;

        int materialIndex = charInfo.materialReferenceIndex;
        int vertexIndex = charInfo.vertexIndex;
        Vector3[] vertices = textInfo.meshInfo[materialIndex].vertices;

        Vector3 center = (vertices[vertexIndex] + vertices[vertexIndex + 2]) * 0.5f;

        for(int i = 0; i < 4; i++){
            Vector3 offset = vertices[vertexIndex + i] - center;
            vertices[vertexIndex + i] = center + offset * scale;
        }
    }

    void ClearPops(){
        activePops.Clear();
        if(tmpText != null) tmpText.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);
    }
    #endregion

    #region INPUT
    void HandleLeftClick(){
        if(currentNode == null) return;

        if(!IsTextFullyRevealed()){
            SkipReveal();
            return;
        }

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
        }
    }

    public void SelectChoice(DialogueNode sourceNode, int choiceIndex){
        ClearChoices();
        DialogueNode next = sourceNode.GetNextNode(choiceIndex);
        if(next != null) ShowDialogueNode(next);
        else EndDialogue();
    }

    void ClearChoices(){
        foreach(Transform child in choicesContainer)
            Destroy(child.gameObject);
    }
    #endregion

    void EndDialogue(){
        dialoguePanel.SetActive(false);
        ClearChoices();
        ClearPops();
        currentNode = null;
        fullText = "";
        revealIndex = 0;
        isRevealing = false;
    }
}