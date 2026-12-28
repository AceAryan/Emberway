using System;
using System.Collections.Generic;
using UnityEngine;

// Phase 8: the world map, baked by the room builder from the layouts (WorldAtlas) into Resources/WorldMap.asset.
public class WorldMapData : ScriptableObject
{
    [Serializable]
    public class RoomEntry
    {
        public string Room;
        public RectInt Rect;          // tiles on the world map, y up
        public string Biome = "forest";
        public string HearthId = "";
        public Vector2Int HearthCell; // in room tiles (y up)
        public string Boss = "";
    }

    public List<RoomEntry> Rooms = new List<RoomEntry>();

    private static WorldMapData _instance;
    public static WorldMapData Instance => _instance != null ? _instance : (_instance = Resources.Load<WorldMapData>("WorldMap"));

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => _instance = null;

    public RoomEntry Find(string room) => Rooms.Find(r => r.Room == room);
    public RoomEntry FindHearth(string hearthId) => Rooms.Find(r => r.HearthId == hearthId);
}
