using UnityEngine;

namespace Prototype.Bombs
{
    [CreateAssetMenu(fileName = "NewBombType", menuName = "Prototype/Bomb Type")]
    public class BombType : ScriptableObject
    {
        [Header("Identity")]
        public string bombName = "Standard Bomb";
        public Color bombColor = Color.red;

        [Header("Descent Properties")]
        public float fallingSpeed = 5f;
        public float spawnHeight = 15f;

        [Header("Explosion Properties")]
        public float explosionRadius = 4f;
        public float damage = 40f;

        [Header("Spawn Progression Rules")]
        [Tooltip("Minimum time (in seconds) that must pass in the session before this bomb can spawn.")]
        public float introductionTime = 0f;
        
        [Tooltip("Weight for spawning. Higher weight means more common.")]
        public float baseSpawnWeight = 10f;
    }
}
