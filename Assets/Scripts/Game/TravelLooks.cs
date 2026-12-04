using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>
    /// Greybox travel looks (tickets 90, 156): a horse made from boxes and cylinders, until there is a model. Made in code
    /// at run time, so there is no art file to label "AI" yet (its parts are named "_AI" all the same).
    /// </summary>
    public static class TravelLooks
    {
        private static MaterialPropertyBlock _tint;

        private static readonly Color Dark = new Color(0.1f, 0.09f, 0.09f);

        /// <summary>
        /// A horse under the hunter, facing their way, its body in the coat's colour (ticket 156). Named "Mount", like the
        /// mount it is. The hunter sits on its back.
        /// </summary>
        public static GameObject Horse(Transform hunter, Material material, int coat)
        {
            var horse = new GameObject("Mount");
            horse.transform.SetParent(hunter, false);
            var colour = HorseCoats.Colour(coat);
            Part(horse, material, colour, PrimitiveType.Cube, new Vector3(0f, 0.8f, 0f), new Vector3(0.5f, 0.5f, 1.3f), Vector3.zero, "Body_AI");
            Part(horse, material, colour, PrimitiveType.Cube, new Vector3(0f, 1.2f, 0.7f), new Vector3(0.24f, 0.7f, 0.28f), new Vector3(30f, 0f, 0f), "Neck_AI");
            Part(horse, material, colour, PrimitiveType.Cube, new Vector3(0f, 1.5f, 1.05f), new Vector3(0.22f, 0.26f, 0.55f), new Vector3(-15f, 0f, 0f), "Head_AI");
            Part(horse, material, Dark, PrimitiveType.Cube, new Vector3(0f, 1.2f, 0.55f), new Vector3(0.06f, 0.5f, 0.22f), new Vector3(30f, 0f, 0f), "Mane_AI");
            Part(horse, material, Dark, PrimitiveType.Cube, new Vector3(0f, 0.9f, -0.75f), new Vector3(0.1f, 0.5f, 0.1f), new Vector3(-25f, 0f, 0f), "Tail_AI");
            foreach (var (x, z) in new[] { (-0.18f, 0.5f), (0.18f, 0.5f), (-0.18f, -0.5f), (0.18f, -0.5f) })
                Part(horse, material, colour, PrimitiveType.Cylinder, new Vector3(x, 0.28f, z), new Vector3(0.12f, 0.3f, 0.12f), Vector3.zero, "Leg_AI");
            Part(horse, material, Dark, PrimitiveType.Cube, new Vector3(0f, 1.08f, -0.05f), new Vector3(0.52f, 0.06f, 0.4f), Vector3.zero, "Saddle_AI");
            return horse;
        }

        private static void Part(GameObject root, Material material, Color colour, PrimitiveType shape, Vector3 position, Vector3 scale, Vector3 euler, string name)
        {
            var part = GameObject.CreatePrimitive(shape);
            part.name = name;
            Object.Destroy(part.GetComponent<Collider>());
            part.transform.SetParent(root.transform, false);
            part.transform.localPosition = position;
            part.transform.localRotation = Quaternion.Euler(euler);
            part.transform.localScale = scale;
            var renderer = part.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            var block = _tint ??= new MaterialPropertyBlock(); // kept and refilled: SetPropertyBlock copies it (ticket 170)
            block.Clear();
            block.SetColor("_BaseColor", colour);
            block.SetColor("_Color", colour);
            renderer.SetPropertyBlock(block);
        }
    }
}
