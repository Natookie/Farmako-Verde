using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;
using Nova;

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

    private DialogueNode currentNode;
    private string fullText;
    private int revealIndex;
    private float revealTimer;
    private bool isRevealing;

    void Awake(){
        if(Instance == null) Instance = this;
        else{
            Destroy(gameObject);
            return;
        }
    }

    void Update(){
        if(dialoguePanel == null || !dialoguePanel.activeSelf) return;

        if(isRevealing) TickReveal();

        if(Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            HandleLeftClick();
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
            speakerNameText.Text = node.speaker.speakerName;
            Sprite portrait = node.speaker.GetPortrait(node.portraitIndex);
            if(portrait != null) characterPortrait.SetImage(portrait);
        }
        else speakerNameText.Text = "";

        BeginReveal(node.dialogueText);

        if(node.HasChoices) SetupChoices(node);
    }

    #region TYPEWRITER
    void BeginReveal(string rawText){
        fullText = rawText ?? "";
        revealIndex = 0;
        revealTimer = 0f;
        isRevealing = true;
        dialogueText.Text = "";
    }

    void TickReveal(){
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
        return !isRevealing && dialogueText.Text == fullText;
    }

    void SkipReveal(){
        revealIndex = fullText.Length;
        dialogueText.Text = fullText;
        isRevealing = false;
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
            if(choiceText != null) choiceText.Text = choice.choiceText;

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
        currentNode = null;
        fullText = "";
        revealIndex = 0;
        isRevealing = false;
    }
}