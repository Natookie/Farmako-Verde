using UnityEngine;
using XNode;

[CreateAssetMenu(fileName = "Dialogue Graph", menuName = "Dialogue/Graph")]
public class DialogueGraph : NodeGraph
{
    [Header("ON END")]
    public DialogueAction onEndAction;

    public DialogueNode GetStartNode(){
        DialogueNode fallback = null;

        foreach(Node n in nodes){
            if(!(n is DialogueNode dn)) continue;
            if(fallback == null) fallback = dn;

            NodePort input = dn.GetInputPort("incoming");
            if(input == null || !input.IsConnected) return dn;
        }

        return fallback;
    }
}