using UnityEngine;

namespace Ermo
{
    // Trigger in the anomalous screen opening. It exists only as a second way
    // to catch the crossing; ShoppingCinemaRoom also checks the walker position
    // because a CharacterController does not always raise trigger callbacks.
    public sealed class ShoppingCinemaSlit : MonoBehaviour
    {
        private ShoppingCinemaRoom room;

        public void Initialize(ShoppingCinemaRoom owner) => room = owner;

        private void OnTriggerEnter(Collider other)
        {
            if (room == null) return;
            if (other.GetComponentInParent<FirstPersonWalker>() != null) room.Crossed();
        }
    }
}
