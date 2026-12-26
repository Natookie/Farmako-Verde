using UnityEngine;
using System.Collections.Generic;
using XNode;

[CreateNodeMenu("Dialogue/Line")]
public class DialogueNode : Node
{
    [Header("SPEAKER")]
    public Speaker speaker;
    public int portraitIndex = 0;

    [Header("TEXT")]
    [TextArea(3, 5)] public string dialogueText;

    [Header("ON END")]
    public DialogueAction onEndAction;

    [Input] public DialogueNode incoming;
    [Output] public DialogueNode nextNode;
    [Output(dynamicPortList = true)] public List<DialogueChoice> choices = new List<DialogueChoice>();

    public override object GetValue(NodePort port) => null;

    public bool HasChoices => choices != null && choices.Count > 0;

    public DialogueNode GetNextNode(int choiceIndex = -1){
        if(choiceIndex >= 0){
            NodePort port = GetOutputPort($"choices {choiceIndex}");
            return port != null ? port.Connection?.node as DialogueNode : null;
        }
        NodePort nextPort = GetOutputPort("nextNode");
        return nextPort != null ? nextPort.Connection?.node as DialogueNode : null;
    }
}

[System.Serializable]
public class DialogueChoice
{
    public string choiceText;
    public int requiredSomething;
    public bool unlocksContent;
}