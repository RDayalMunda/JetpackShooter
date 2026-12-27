using System;
using UnityEngine;
using UnityEngine.UI;

namespace JetpackShooter
{
    /// <summary>A row of buttons of which one is chosen.</summary>
    public class OptionChoice : MonoBehaviour
    {
        [SerializeField] Button[] buttons;
        [SerializeField] Color chosenColor = Color.blue, otherColor = Color.gray;

        /// <summary>Raised with the number of the button that the player presses, from 0.</summary>
        public event Action<int> Changed;

        void Awake()
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                int number = i;
                buttons[i].onClick.AddListener(() =>
                {
                    Show(number);
                    Changed?.Invoke(number);
                });
            }
        }

        public void Show(int chosen)
        {
            for (int i = 0; i < buttons.Length; i++) buttons[i].image.color = i == chosen ? chosenColor : otherColor;
        }
    }
}
