using UnityEngine;
using UnityEngine.InputSystem;

namespace Crownfall
{
    public sealed class ShowcaseAnimationSelector : MonoBehaviour
    {
        private static readonly Key[] NumberKeys =
        {
            Key.Digit1,
            Key.Digit2,
            Key.Digit3,
            Key.Digit4,
            Key.Digit5,
            Key.Digit6,
            Key.Digit7,
            Key.Digit8,
            Key.Digit9
        };

        [SerializeField] private Animator target;
        [SerializeField] private string[] stateNames = { "Idle", "Run", "Attack1", "Attack2", "Guard" };
        [SerializeField] private int initialState;

        private void Start()
        {
            Play(initialState);
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            for (int index = 0; index < stateNames.Length && index < NumberKeys.Length; index++)
            {
                if (keyboard[NumberKeys[index]].wasPressedThisFrame)
                {
                    Play(index);
                }
            }
        }

        public void Configure(Animator animator, string[] states, int initialIndex)
        {
            target = animator;
            stateNames = states;
            initialState = initialIndex;
        }

        public void Play(int index)
        {
            if (target == null || stateNames == null || index < 0 || index >= stateNames.Length)
            {
                return;
            }

            initialState = index;
            target.Play(stateNames[index], 0, 0f);
        }
    }
}
