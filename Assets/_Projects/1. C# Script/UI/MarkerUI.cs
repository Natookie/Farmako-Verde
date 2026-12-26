using UnityEngine;
using Nova;

public class MarkerUI : MonoBehaviour
{
    [SerializeField] private TextBlock distanceText;
    [SerializeField] private float maxDistance = 200f;
    [SerializeField] private bool hideBeyondMax = true;

    private MarkerTarget target;
    private Transform player;

    public void Init(MarkerTarget target, Transform player){
        this.target = target;
        this.player = player;
        gameObject.SetActive(true);
    }

    void LateUpdate(){
        if(target == null || player == null) return;

        Vector3 worldPos = target.WorldPosition;
        transform.position = worldPos;

        float dist = Vector3.Distance(player.position, worldPos);
        if(distanceText != null) distanceText.Text = $"{Mathf.RoundToInt(dist)}m";

        if(hideBeyondMax && dist > maxDistance){
            if(gameObject.activeSelf) gameObject.SetActive(false);
        }
        else if(!gameObject.activeSelf) gameObject.SetActive(true);
    }

    public void SetTarget(MarkerTarget target) => this.target = target;
}