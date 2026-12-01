using UnityEngine;
using System.Collections.Generic;

public static class DialogueTyping
{
    public static float GetPunctuationDelay(char c, float baseDelay, float commaMul, float periodMul, float tildeMul){
        switch(c){
            case ',': return baseDelay * commaMul;
            case '.': return baseDelay * periodMul;
            case '~': return baseDelay * tildeMul;
            default: return baseDelay;
        }
    }

    public static bool IsTagOpen(char c) => c == '<';
    public static int FindTagEnd(string s, int startIndex){
        int end = s.IndexOf('>', startIndex);
        return end;
    }
}