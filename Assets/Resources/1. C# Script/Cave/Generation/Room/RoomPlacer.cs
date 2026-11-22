using UnityEngine;
using System.Collections.Generic;

public class RoomPlacer
{
    public List<RoomInfo> PlaceRooms(FloorConfig config){
        List<RoomInfo> rooms = new List<RoomInfo>();

        int maxW = Mathf.Max(config.roomWidth.max, GetMaxSpecialWidth(config));
        int maxH = Mathf.Max(config.roomHeight.max, GetMaxSpecialHeight(config));
        int cellSize = Mathf.Max(maxW, maxH) + config.roomPadding;

        int cellsX = config.floorSize.x / cellSize;
        int cellsY = config.floorSize.y / cellSize;

        if(cellsX <= 0 || cellsY <= 0){
            Debug.LogWarning("Floor size too small for room sizes!");
            return rooms;
        }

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

        // Entrance (always normal)
        Vector2Int entranceCell = cellCoords[0];
        cellCoords.RemoveAt(0);

        int entranceW = config.roomWidth.Roll();
        int entranceH = config.roomHeight.Roll();
        rooms.Add(new RoomInfo(new RectInt(
            entranceCell.x * cellSize + config.roomPadding,
            entranceCell.y * cellSize + config.roomPadding,
            entranceW, entranceH)));

        // Stairs room (special, guaranteed)
        if(config.stairsRoom != null && cellCoords.Count > 0){
            Vector2Int cell = cellCoords[0];
            cellCoords.RemoveAt(0);

            RectInt bounds = CenteredInCell(cell, cellSize, 
                config.stairsRoom.width, config.stairsRoom.height);

            RoomInfo info = new RoomInfo(bounds);
            info.specialRoom = config.stairsRoom;
            rooms.Add(info);
        }

        // Other special rooms
        int specialCount = config.specialRoomCount.Roll();
        for(int i = 0; i < specialCount && cellCoords.Count > 0; i++){
            RoomData picked = PickWeightedSpecialRoom(config.specialRoomPool);
            if(picked == null) break;

            int chosenIdx = -1;
            for(int c = 0; c < cellCoords.Count; c++){
                if(DoesRoomFit(cellSize, picked.width, picked.height, config.roomPadding)){
                    chosenIdx = c;
                    break;
                }
            }
            if(chosenIdx < 0) continue;

            Vector2Int cell = cellCoords[chosenIdx];
            cellCoords.RemoveAt(chosenIdx);

            RectInt bounds = CenteredInCell(cell, cellSize, picked.width, picked.height);
            RoomInfo info = new RoomInfo(bounds);
            info.specialRoom = picked;
            rooms.Add(info);
        }

        // Remaining normal rooms
        int remaining = config.roomCount.Roll() - rooms.Count;
        if(remaining < 0) remaining = 0;

        int placed = 0;
        for(int i = 0; i < cellCoords.Count && placed < remaining; i++){
            Vector2Int cell = cellCoords[i];

            int w = config.roomWidth.Roll();
            int h = config.roomHeight.Roll();

            int cellWorldX = cell.x * cellSize + config.roomPadding;
            int cellWorldY = cell.y * cellSize + config.roomPadding;

            int maxOffsetX = cellSize - w - config.roomPadding;
            int maxOffsetY = cellSize - h - config.roomPadding;

            int offsetX = Random.Range(0, Mathf.Max(1, maxOffsetX));
            int offsetY = Random.Range(0, Mathf.Max(1, maxOffsetY));

            rooms.Add(new RoomInfo(new RectInt(cellWorldX + offsetX, cellWorldY + offsetY, w, h)));
            placed++;
        }

        return rooms;
    }

    int GetMaxSpecialWidth(FloorConfig config){
        int max = 0;
        if(config.stairsRoom != null && config.stairsRoom.width > max) max = config.stairsRoom.width;
        if(config.specialRoomPool != null)
            foreach(WeightedSpecialRoom s in config.specialRoomPool)
                if(s.room != null && s.room.width > max) max = s.room.width;
        return max;
    }

    int GetMaxSpecialHeight(FloorConfig config){
        int max = 0;
        if(config.stairsRoom != null && config.stairsRoom.height > max) max = config.stairsRoom.height;
        if(config.specialRoomPool != null)
            foreach(WeightedSpecialRoom s in config.specialRoomPool)
                if(s.room != null && s.room.height > max) max = s.room.height;
        return max;
    }

    bool DoesRoomFit(int cellSize, int w, int h, int padding){
        return w + padding * 2 <= cellSize && h + padding * 2 <= cellSize;
    }

    RectInt CenteredInCell(Vector2Int cell, int cellSize, int w, int h){
        int cellX = cell.x * cellSize;
        int cellY = cell.y * cellSize;
        int offsetX = (cellSize - w) / 2;
        int offsetY = (cellSize - h) / 2;
        return new RectInt(cellX + offsetX, cellY + offsetY, w, h);
    }

    RoomData PickWeightedSpecialRoom(List<WeightedSpecialRoom> list){
        if(list == null || list.Count == 0) return null;
        int total = 0;
        foreach(WeightedSpecialRoom w in list) total += w.weight;
        if(total <= 0) return null;

        int roll = Random.Range(0, total);
        int cum = 0;
        foreach(WeightedSpecialRoom w in list){
            cum += w.weight;
            if(roll < cum) return w.room;
        }
        return list[list.Count - 1].room;
    }
}