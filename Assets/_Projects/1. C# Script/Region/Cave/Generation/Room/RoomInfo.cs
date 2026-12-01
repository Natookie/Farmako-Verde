using UnityEngine;

public class RoomInfo
{
    public RectInt bounds;
    public RoomData specialRoom;

    public RoomInfo(RectInt bounds){
        this.bounds = bounds;
        this.specialRoom = null;
    }

    public Vector2Int Center => new Vector2Int(
        bounds.x + bounds.width / 2,
        bounds.y + bounds.height / 2);

    public bool IsSpecial => specialRoom != null;
}