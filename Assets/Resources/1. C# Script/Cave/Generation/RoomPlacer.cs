using UnityEngine;
using System.Collections.Generic;

public class RoomPlacer
{
    public List<RectInt> PlaceRooms(FloorConfig config){
        List<RectInt> rooms = new List<RectInt>();

        int cellSize = Mathf.Max(config.roomSizeMax.x, config.roomSizeMax.y) + config.roomPadding;
        int cellsX = config.floorSize.x / cellSize;
        int cellsY = config.floorSize.y / cellSize;

        if(cellsX <= 0 || cellsY <= 0){
            Debug.LogWarning("Floor size too small for room sizes!");
            return rooms;
        }

        int targetRoomCount = Random.Range(config.roomCountMin, config.roomCountMax);

        List<Vector2Int> cellCoords = new List<Vector2Int>();
        for(int x = 0; x < cellsX; x++)
            for(int y = 0; y < cellsY; y++)
                cellCoords.Add(new Vector2Int(x, y));

        for(int i = 0; i < cellCoords.Count; i++){
            Vector2Int temp = cellCoords[i];
            int r = Random.Range(i, cellCoords.Count);
            cellCoords[i] = cellCoords[r];
            cellCoords[r] = temp;
        }

        int placeCount = Mathf.Min(targetRoomCount, cellCoords.Count);

        for(int i = 0; i < placeCount; i++){
            Vector2Int cell = cellCoords[i];

            int w = Random.Range(config.roomSizeMin.x, config.roomSizeMax.x + 1);
            int h = Random.Range(config.roomSizeMin.y, config.roomSizeMax.y + 1);

            int cellWorldX = cell.x * cellSize + config.roomPadding;
            int cellWorldY = cell.y * cellSize + config.roomPadding;

            int maxOffsetX = cellSize - w - config.roomPadding;
            int maxOffsetY = cellSize - h - config.roomPadding;

            int offsetX = Random.Range(0, Mathf.Max(1, maxOffsetX));
            int offsetY = Random.Range(0, Mathf.Max(1, maxOffsetY));

            rooms.Add(new RectInt(cellWorldX + offsetX, cellWorldY + offsetY, w, h));
        }

        return rooms;
    }
}