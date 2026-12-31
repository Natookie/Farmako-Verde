using UnityEngine;
using UnityEngine.Playables;
using System;
using System.Collections;
using NaughtyAttributes;

[Serializable]
public class MenuPanelLink
{
    public CoreButton button;
    public GameObject panel;
    public GameObject character;
    public float targetTime;
    [ReadOnly] public PanelAnimator panelAnimator;
}

public class MainMenuUI : MonoBehaviour
{
    [Header("MENU LINKS")]
    [SerializeField] private MenuPanelLink[] links;
    [SerializeField][Range(0, 2)] private int debugIndex;

    [Header("CAMERA TIMELINE")]
    [SerializeField] private PlayableDirector cameraDirector;
    [SerializeField] private float dollyDuration = 0.6f;
    [SerializeField] private AnimationCurve dollyEase = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("PANEL REVEAL")]
    [SerializeField][Range(0f, 1f)] private float panelRevealPercent = 0.6f;

    private Coroutine dollyRoutine;
    private MenuPanelLink currentLink;

    void Start(){
        if(links == null || links.Length == 0) return;

        currentLink = links[0];
        ActivateCharacters(currentLink);
        ActivatePanel(currentLink);
    }

    void Awake(){
        if(links == null) return;

        foreach(MenuPanelLink link in links){
            if(link == null) continue;

            if(link.panel != null)
                link.panelAnimator = link.panel.GetComponent<PanelAnimator>();

            if(link.button == null) continue;
            MenuPanelLink captured = link;
            link.button.OnClick.AddListener(() => OnLinkClicked(captured));
        }
    }

    void OnLinkClicked(MenuPanelLink link){
        if(link == null) return;
        if(link == currentLink) return;

        HideAllPanels();
        ActivateCharacters(link);
        currentLink = link;

        GoToTime(link.targetTime, () => ActivatePanel(link));
    }

    void ActivateCharacters(MenuPanelLink target){
        if(links == null) return;
        foreach(MenuPanelLink link in links){
            if(link == null || link.character == null) continue;
            link.character.SetActive(link == target);
        }
    }

    void ActivatePanel(MenuPanelLink target){
        if(links == null) return;
        foreach(MenuPanelLink link in links){
            if(link == null || link.panel == null) continue;
            if(link == target) OpenPanel(link);
            else ClosePanel(link);
        }
    }

    void HideAllPanels(){
        if(links == null) return;
        foreach(MenuPanelLink link in links){
            if(link == null || link.panel == null) continue;
            ClosePanel(link);
        }
    }

    void OpenPanel(MenuPanelLink link){
        if(link == null || link.panel == null) return;

        if(!link.panel.activeSelf){
            link.panel.SetActive(true);
            return;
        }

        if(link.panelAnimator != null) link.panelAnimator.PlayEnter();
    }

    void ClosePanel(MenuPanelLink link){
        if(link == null || link.panel == null) return;
        if(!link.panel.activeSelf) return;

        if(link.panelAnimator != null) link.panelAnimator.CloseAndDisable();
        else link.panel.SetActive(false);
    }

    void GoToTime(float targetTime, Action onComplete){
        if(cameraDirector == null){
            onComplete?.Invoke();
            return;
        }

        if(dollyRoutine != null) StopCoroutine(dollyRoutine);
        dollyRoutine = StartCoroutine(DollyTo(targetTime, onComplete));
    }

    IEnumerator DollyTo(float targetTime, Action onComplete){
        float startTime = (float)cameraDirector.time;
        float t = 0f;
        bool panelRevealed = false;

        while(t < 1f){
            t += Time.unscaledDeltaTime / Mathf.Max(0.01f, dollyDuration);
            float rawT = Mathf.Clamp01(t);
            float e = dollyEase.Evaluate(rawT);

            cameraDirector.time = Mathf.Lerp(startTime, targetTime, e);
            cameraDirector.Evaluate();

            if(!panelRevealed && rawT >= panelRevealPercent){
                panelRevealed = true;
                onComplete?.Invoke();
            }

            yield return null;
        }

        cameraDirector.time = targetTime;
        cameraDirector.Evaluate();
        dollyRoutine = null;

        if(!panelRevealed) onComplete?.Invoke();
    }

    [Button("Set Camera")]
    void DebugOnLinkClicked() => OnLinkClicked(links[debugIndex]);
}