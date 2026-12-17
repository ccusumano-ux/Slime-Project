using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class HighScoreManager : MonoBehaviour
{
    [Header("UI References")]
    public GameObject deathCanvas;
    public GameObject darkPanel;
    public GameObject boxPanel;
    public TextMeshProUGUI textYouDied;
    public TextMeshProUGUI textHighScore;
    public TextMeshProUGUI textPoints;
    public TMP_InputField nameInputField;
    public GameObject nameEntryPanel;
    public GameObject buttonRetry;
    public GameObject buttonMenu;

    [Header("Online Score API")]
    public GoogleSheetsAPI googleSheetAPI;

    private GoogleSheetsAPI.ScoreData[] onlineScores;
    private string panelMessage;
    private GoogleSheetsAPI run;
    private bool finished;

    public void BeginRun()
    {
        if (googleSheetAPI == null || PlayerProfile.Guest || string.IsNullOrWhiteSpace(googleSheetAPI.siteUrl)) return;
        // Keep this run's token separate from the next run during an immediate retry.
        run = new GameObject("Score submission").AddComponent<GoogleSheetsAPI>();
        run.siteUrl = googleSheetAPI.siteUrl;
        run.gameSlug = googleSheetAPI.gameSlug;
        run.requestTimeout = googleSheetAPI.requestTimeout;
        run.BeginRun();
    }

    private void Start()
    {
        if (googleSheetAPI != null)
        {
            googleSheetAPI.onGetLeaderboard += OnLeaderboardReceived;
            if (MainMenuLeaderboard.cachedLeaderboard?.Count > 0)
                onlineScores = MainMenuLeaderboard.cachedLeaderboard.OrderByDescending(score => score.score).Take(5).ToArray();
            googleSheetAPI.GetLeaderboard();
        }

        nameEntryPanel.SetActive(false);
    }

    private void OnDestroy()
    {
        if (googleSheetAPI != null) googleSheetAPI.onGetLeaderboard -= OnLeaderboardReceived;
        if (run != null) run.onPostResult -= OnScoreSubmitted;
    }

    private void OnLeaderboardReceived(string json)
    {
        if (string.IsNullOrEmpty(json))
            return;
        try
        {
            onlineScores = JsonHelper.FromJson<GoogleSheetsAPI.ScoreData>(json)
                .Where(score => score.score > 0).OrderByDescending(score => score.score).Take(5).ToArray();
            MainMenuLeaderboard.cachedLeaderboard = onlineScores.ToList();
            if (panelMessage != null) DisplayScores(panelMessage);
        }
        catch (Exception error)
        {
            Debug.LogWarning("Could not load leaderboard: " + error.Message);
        }
    }

    public void ShowPanel(int finalScore, float durationSeconds)
    {
        if (finished) return;
        finished = true;
        PlayerProfile.Record(finalScore);
        OpenPanel("YOU DIED");
        nameEntryPanel.SetActive(false);
        if (finalScore <= 0 || run == null)
        {
            DisplayScores("Run score: " + finalScore);
            return;
        }
        DisplayScores("Submitting your run…");
        DontDestroyOnLoad(run.gameObject);
        run.onPostResult += OnScoreSubmitted;
        var request = run;
        request.onPostResult += _ => Destroy(request.gameObject);
        request.PostScore(PlayerProfile.Name, finalScore, durationSeconds);
    }

    // Retained for the legacy, hidden name panel's serialized button.
    public void ConfirmName() { }

    private void OnScoreSubmitted(bool success)
    {
        if (!success)
        {
            DisplayScores("Saved locally. " + (run.LastSubmissionError ?? "Could not submit your score."));
            return;
        }
        string status = run.LastSubmissionStatus;
        DisplayScores(status == "pending" ? "Run submitted for review." :
            status == "hidden" ? "This run is hidden." : "Run submitted.");
        googleSheetAPI.GetLeaderboard();
    }

    private void OpenPanel(string heading)
    {
        deathCanvas.SetActive(true);
        darkPanel.SetActive(true);
        boxPanel.SetActive(true);
        textYouDied.text = heading;
        textHighScore.text = "HIGHSCORES";
        buttonRetry.SetActive(true);
        buttonMenu.SetActive(true);
    }

    private void DisplayScores(string message)
    {
        panelMessage = message;
        textPoints.richText = false;
        textPoints.text = message;
        if (onlineScores == null) return;
        for (int i = 0; i < onlineScores.Length; i++)
            textPoints.text += $"\n{i + 1}. {onlineScores[i].name} - {onlineScores[i].score}";
    }

    public void RetryGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void ReturnToMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }

    public void ForceDebugScore(int score)
    {
        OpenPanel("DEBUG RUN");
        finished = true;
        nameEntryPanel.SetActive(false);
        DisplayScores("Debug score: " + score);
    }
}