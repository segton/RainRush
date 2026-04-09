using System.Collections.Generic;
using System.Linq;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class RaceEndScreenUI : MonoBehaviour
{
    [Header("Root")]
    [SerializeField] private GameObject root;

    [Header("UI")]
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text resultsText;

    [Header("Scene")]
    [SerializeField] private string raceSceneName;
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    [Header("Results Formatting")]
    [SerializeField] private int maxNameCharacters = 15;
    [SerializeField] private int nameColumnWidth = 15;
    [SerializeField] private float monospaceWidth = 0.6f;

    [Header("Name Colors")]
    [SerializeField] private Color defaultNameColor = Color.white;
    [SerializeField] private Color playerNameColor = Color.yellow;

    private RaceTracker activeRaceTracker;

    public bool IsShowingResults => root != null && root.activeSelf;

    private void Awake()
    {
        HideInstant();
    }

    private void Update()
    {
        if (IsShowingResults && activeRaceTracker != null && resultsText != null)
            resultsText.text = BuildResultsText(activeRaceTracker);
    }

    public void ShowResults(RaceTracker raceTracker)
    {
        activeRaceTracker = raceTracker;

        if (root != null)
            root.SetActive(true);

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        if (titleText != null)
            titleText.text = "RACE RESULTS";

        if (resultsText != null)
            resultsText.text = BuildResultsText(raceTracker);
    }

    public void HideInstant()
    {
        activeRaceTracker = null;

        if (root != null)
            root.SetActive(false);
    }

    public void RetryRace()
    {
        SceneManager.LoadScene(raceSceneName);
    }

    public void GoToMainMenu()
    {
        SceneManager.LoadScene(mainMenuSceneName);
    }

    private string BuildResultsText(RaceTracker raceTracker)
    {
        if (raceTracker == null || raceTracker.participants == null)
            return "No results available.";

        List<RaceParticipant> ordered = raceTracker.participants
            .Where(p => p != null)
            .OrderBy(p => p.finished ? 0 : 1)
            .ThenBy(p => p.racePosition)
            .ThenBy(p => p.totalRaceTime)
            .ToList();

        StringBuilder sb = new StringBuilder();

        for (int i = 0; i < ordered.Count; i++)
        {
            RaceParticipant p = ordered[i];
            string rawDriverName = string.IsNullOrWhiteSpace(p.name) ? $"Driver {i + 1}" : p.name;

            string formattedName = FormatNameColumn(rawDriverName);
            string coloredName = ColorizeName(formattedName, IsPlayerParticipant(p));

            string line;
            if (p.finished)
            {
                string totalTime = raceTracker.FormatTime(p.totalRaceTime);
                line = $"{p.racePosition,2}. {coloredName}  {totalTime}";
            }
            else
            {
                line = $"{p.racePosition,2}. {coloredName}  FINISHING...";
            }

            sb.AppendLine(WrapMonospace(line));
        }

        return sb.ToString();
    }

    private string FormatNameColumn(string name)
    {
        if (string.IsNullOrEmpty(name))
            name = "Driver";

        if (name.Length > maxNameCharacters)
            name = name.Substring(0, maxNameCharacters);

        return name.PadRight(nameColumnWidth);
    }

    private string ColorizeName(string name, bool isPlayer)
    {
        string hex = ColorUtility.ToHtmlStringRGB(isPlayer ? playerNameColor : defaultNameColor);
        return $"<color=#{hex}>{name}</color>";
    }

    private string WrapMonospace(string text)
    {
        return $"<mspace={monospaceWidth}em>{text}</mspace>";
    }

    private bool IsPlayerParticipant(RaceParticipant participant)
    {
        // Replace this with your actual player check if your RaceParticipant uses a different field.
        // Example alternatives:
        // return participant.isPlayer;
        // return participant.controller != null && participant.controller.CompareTag("Player");
        // return participant.racePosition == activeRaceTracker.playerParticipant.racePosition;

        return participant != null && participant.isPlayer;
    }
}