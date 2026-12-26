using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace JetpackShooter
{
    /// <summary>
    /// The overlay a player opens during the match, which never stops the game, and the results
    /// at the end.
    /// </summary>
    public class MatchMenus : MonoBehaviour
    {
        [SerializeField] Match match;
        [SerializeField] LocalPlayerInput input;
        [SerializeField] TouchControls touch;

        [Header("Pause overlay")]
        [SerializeField] GameObject pausePanel;
        [SerializeField] Button resumeButton, quitButton;

        [Header("Quit confirmation")]
        [SerializeField] GameObject confirmPanel;
        [SerializeField] Button stayButton, leaveButton;
        [SerializeField] Text confirmDetail;

        [Header("Results")]
        [SerializeField] GameObject resultsPanel;
        [SerializeField] Text winnerText;
        [SerializeField] Text closingText;

        int shownSeconds = -1;

        void Awake()
        {
            pausePanel.SetActive(false);
            confirmPanel.SetActive(false);
            resultsPanel.SetActive(false);
        }

        void OnEnable()
        {
            match.Finished += OnFinished;
            resumeButton.onClick.AddListener(Close);
            quitButton.onClick.AddListener(AskToQuit);
            stayButton.onClick.AddListener(Stay);
            leaveButton.onClick.AddListener(match.Leave);
        }

        void OnDisable()
        {
            match.Finished -= OnFinished;
            resumeButton.onClick.RemoveListener(Close);
            quitButton.onClick.RemoveListener(AskToQuit);
            stayButton.onClick.RemoveListener(Stay);
            leaveButton.onClick.RemoveListener(match.Leave);
        }

        void Update()
        {
            if (!match.IsPlaying)
            {
                ShowCountdown();
                return;
            }

            // The Back button of an Android phone arrives as Escape.
            bool toggled = touch.ConsumePauseTap();
            toggled |= Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
            toggled |= Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame;
            if (!toggled) return;
            if (confirmPanel.activeSelf) Stay();
            else SetPaused(!pausePanel.activeSelf);
        }

        void Close() => SetPaused(false);
        void Stay() => confirmPanel.SetActive(false);

        void AskToQuit()
        {
            confirmDetail.text = match.Decides ? "You are the host, so this ends the match for everyone."
                : "The match goes on without you.";
            confirmPanel.SetActive(true);
        }

        void SetPaused(bool open)
        {
            pausePanel.SetActive(open);
            input.Blocked = open;
        }

        void OnFinished()
        {
            pausePanel.SetActive(false);
            confirmPanel.SetActive(false);
            resultsPanel.SetActive(true);
            input.Blocked = true;
            string[] winners = match.Standings.Where(match.IsWinner).Select(fighter => fighter.DisplayName).ToArray();
            winnerText.text = winners.Length == 1 ? $"{winners[0]} wins!" : $"Draw: {string.Join(", ", winners)}";
        }

        void ShowCountdown()
        {
            int seconds = Mathf.Max(0, Mathf.CeilToInt(match.ResultLeft));
            if (seconds == shownSeconds) return;
            shownSeconds = seconds;
            closingText.text = $"Back to the lobby in {seconds}";
        }
    }
}
