using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>
    /// Greybox pets (ticket 157): a small body with ears, a snout and a tail, made from basic shapes in code and named with an
    /// "_AI" suffix as the placeholders they are. Real models replace these later.
    /// </summary>
    public static class PetLooks
    {
        public static Color Colour(string petId)
        {
            switch (petId)
            {
                case "kangaroo": return new Color(0.72f, 0.45f, 0.28f);
                case "tasmanian-devil": return new Color(0.16f, 0.14f, 0.14f);
                case "sugar-glider": return new Color(0.62f, 0.64f, 0.7f);
                case "wombat": return new Color(0.5f, 0.42f, 0.34f);
                case "koala": return new Color(0.58f, 0.6f, 0.62f);
                case "cockatoo": return new Color(0.96f, 0.96f, 0.92f);
                case "platypus": return new Color(0.4f, 0.32f, 0.26f);
                case "quokka": return new Color(0.66f, 0.5f, 0.34f);
                default: return new Color(0.6f, 0.55f, 0.5f);
            }
        }

        /// <summary>Builds a pet about half a metre long, standing on the ground at its origin.</summary>
        public static GameObject Build(string petId, bool wild)
        {
            var root = new GameObject((wild ? "Wild pet " : "Pet ") + petId + "_AI");
            var colour = Colour(petId);
            var tall = petId == "kangaroo" || petId == "cockatoo";
            Part(root, PrimitiveType.Capsule, new Vector3(0f, tall ? 0.45f : 0.28f, 0f), new Vector3(0.34f, tall ? 0.42f : 0.26f, 0.34f), colour, "Body_AI");
            Part(root, PrimitiveType.Sphere, new Vector3(0f, tall ? 0.95f : 0.58f, 0.1f), new Vector3(0.26f, 0.24f, 0.26f), colour, "Head_AI");
            Part(root, PrimitiveType.Sphere, new Vector3(-0.1f, tall ? 1.12f : 0.74f, 0.08f), new Vector3(0.09f, 0.12f, 0.05f), colour, "Ear_AI");
            Part(root, PrimitiveType.Sphere, new Vector3(0.1f, tall ? 1.12f : 0.74f, 0.08f), new Vector3(0.09f, 0.12f, 0.05f), colour, "Ear_AI");
            Part(root, PrimitiveType.Capsule, new Vector3(0f, 0.2f, -0.28f), new Vector3(0.1f, 0.22f, 0.1f), colour, "Tail_AI", new Vector3(-60f, 0f, 0f));
            if (wild) root.transform.localScale = Vector3.one * 1.3f;
            return root;
        }

        private static void Part(GameObject root, PrimitiveType shape, Vector3 at, Vector3 scale, Color colour, string name, Vector3? angles = null)
        {
            var part = GameObject.CreatePrimitive(shape);
            part.name = name;
            Object.Destroy(part.GetComponent<Collider>());
            part.transform.SetParent(root.transform, false);
            part.transform.localPosition = at;
            part.transform.localScale = scale;
            part.transform.localEulerAngles = angles ?? Vector3.zero;
            var renderer = part.GetComponent<Renderer>();
            renderer.material.color = colour;
        }
    }
}
