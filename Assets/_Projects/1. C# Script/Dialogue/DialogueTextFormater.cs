using UnityEngine;
using System.Text.RegularExpressions;

public static class DialogueTextFormatter
{
    private static readonly Regex tokenPattern = new Regex(@"\{(\w+)\}", RegexOptions.Compiled);

    public static string Resolve(string raw){
        if(string.IsNullOrEmpty(raw)) return raw;

        return tokenPattern.Replace(raw, match => ResolveToken(match.Groups[1].Value));
    }

    private static string ResolveToken(string key){
        switch(key){
            case "playerName": return GetPlayerName();
            case "playerLevel": return GetPlayerLevel();
            default: return $"{{{key}}}";
        }
    }

    private static string GetPlayerName(){
        GameAssets assets = GameAssets.Instance;
        if(assets != null && assets.playerStats != null && !string.IsNullOrEmpty(assets.playerIdentity.name))
            return assets.playerIdentity.playerName;

        if(assets != null && assets.playerIdentity != null)
            return assets.playerIdentity.playerName;

        return "Player";
    }

    private static string GetPlayerLevel(){
        GameAssets assets = GameAssets.Instance;
        if(assets != null && assets.playerStats != null)
            return Mathf.FloorToInt(assets.playerIdentity.currentLevel).ToString();

        return "1";
    }
}