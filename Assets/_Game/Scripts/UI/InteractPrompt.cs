using UnityEngine;
using UnityEngine.UI;

namespace JetpackShooter
{
    /// <summary>Shows what the interact button does right now, and which key it is.</summary>
    public class InteractPrompt : MonoBehaviour
    {
        [SerializeField] PlayerInteraction interaction;
        [SerializeField] LocalPlayerInput input;
        [SerializeField] GameObject panel;
        [SerializeField] Text keyText;
        [SerializeField] Text actionText;
        [Tooltip("Grows across the panel while an execution is being held.")]
        [SerializeField] RectTransform holdFill;
        [Tooltip("Width of everything in the panel except the action text.")]
        [SerializeField] float extraWidth = 134f;

        string shown;

        RectTransform panelShape;

        void Start()
        {
            panelShape = (RectTransform)panel.transform;
            panel.SetActive(false);
        }

        void Update()
        {
            holdFill.anchorMax = new Vector2(interaction.HoldProgress, 1f);
            string prompt = interaction.Prompt;
            if (prompt == shown) return;

            shown = prompt;
            panel.SetActive(prompt != null);
            if (prompt == null) return;
            actionText.text = prompt;
            keyText.text = input.InteractKeyName;
            panelShape.sizeDelta = new Vector2(actionText.preferredWidth + extraWidth, panelShape.sizeDelta.y);
        }
    }
}
