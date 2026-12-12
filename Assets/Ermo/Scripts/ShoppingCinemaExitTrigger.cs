using UnityEngine;

namespace Ermo
{
    // Trigger just before the gate at the end of the transition corridor.
    public sealed class ShoppingCinemaExitTrigger : MonoBehaviour
    {
        private ShoppingCinemaTransition transition;

        public void Initialize(ShoppingCinemaTransition owner) => transition = owner;

        private void OnTriggerEnter(Collider other)
        {
            if (transition == null) return;
            if (other.GetComponentInParent<FirstPersonWalker>() != null) transition.AtExit();
        }
    }
}
