using UnityEngine;

namespace Prototype.Player
{
    [CreateAssetMenu(fileName = "NewCharacterProfile", menuName = "Prototype/Character Profile")]
    public class CharacterProfile : ScriptableObject
    {
        [Header("Profile Information")]
        public string characterName = "Standard Hero";
        public int goldCost = 0;
        public bool isUnlockedByDefault = false;

        [Header("Movement Stats")]
        public float movementSpeed = 8f;
        public float acceleration = 40f;
        public float frictionDecay = 0.92f; // Slide factor when input stops (0 = instant stop, 1 = no slide)
        
        [Header("Jump Stats")]
        public float jumpForce = 6f;
        public float gravityScale = 2f; // Custom gravity for better feel

        [Header("Dash Stats")]
        public float dashForce = 25f;
        public float dashDuration = 0.15f;
        public float dashCooldown = 1.5f;

        [Header("Combat Stats")]
        public float maxHealth = 100f;
    }
}
