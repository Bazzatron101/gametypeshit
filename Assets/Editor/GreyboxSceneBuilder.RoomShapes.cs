using HunterSystem.Game;
using HunterSystem.Simulation;
using UnityEditor;
using UnityEngine;

namespace HunterSystem.Editor
{
    /// <summary>
    /// The first room pieces that are not plain rectangles (ticket 75): an L-room, a round chamber, a hall with alcoves and a T-junction for branches.
    /// Each is data on a room piece (a box, a shape and the parts of its floor), so gate geometry is still built from data at run time. Made once.
    /// </summary>
    public static partial class GreyboxSceneBuilder
    {
        private static RoomPieceAsset.Part Part(float x, float z, float width, float length) => new RoomPieceAsset.Part { offset = new Vector3(x, 0f, z), width = width, length = length };

        private static void MakeShapedRooms()
        {
            // An L: a long bar along the south and a column going north up its west end. Doorways: the bar's south and east, the column's north and west.
            GetOrCreate<RoomPieceAsset>("Rooms", "L Room", a => { a.Set(16f, 16f, false); a.SetShape(RoomShape.Parts, new[] { Part(0f, -4f, 16f, 8f), Part(-4f, 4f, 8f, 8f) }); });
            // A circle as wide as the box: doorways on any side, meeting it at the middle of the side.
            GetOrCreate<RoomPieceAsset>("Rooms", "Round Chamber", a => { a.Set(14f, 14f, false); a.SetShape(RoomShape.Round); });
            // A long hall with two alcoves on each side. Doorways: its two ends.
            GetOrCreate<RoomPieceAsset>("Rooms", "Alcove Hall", a => { a.Set(18f, 20f, false); a.SetShape(RoomShape.Parts, new[] { Part(0f, 0f, 10f, 20f), Part(-7f, -5f, 4f, 4f), Part(-7f, 5f, 4f, 4f), Part(7f, -5f, 4f, 4f), Part(7f, 5f, 4f, 4f) }); });
            // A T: a bar across the north and a stem going south. Doorways: the bar's two ends and the stem's south end, for branches.
            GetOrCreate<RoomPieceAsset>("Rooms", "T Junction", a => { a.Set(18f, 16f, false); a.SetShape(RoomShape.Parts, new[] { Part(0f, 4f, 18f, 8f), Part(0f, -4f, 6f, 8f) }); });
            AssetDatabase.SaveAssets();
        }
    }
}
