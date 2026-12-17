using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;

public class MainMenu : MonoBehaviour
{
    public Button play, profile, save, cancel, quit;
    public GameObject dialog;
    public Text playerLabel, bestLabel, cancelLabel;
    public InputField nickname;
    bool loading;

    void Start()
    {
        Time.timeScale = 1;
        quit.gameObject.SetActive(Application.platform != RuntimePlatform.WebGLPlayer && !Application.isMobilePlatform);
        profile.onClick.AddListener(Edit);
        save.onClick.AddListener(Save);
        cancel.onClick.AddListener(Close);
        nickname.onValueChanged.AddListener(UpdateActions);
        Refresh();
        if (!PlayerProfile.Chosen) Edit();
    }

    void Refresh()
    {
        playerLabel.text = PlayerProfile.Guest ? "GUEST" : PlayerProfile.Name.ToUpperInvariant();
        bestLabel.text = $"BEST  {PlayerProfile.Best:00000}";
    }

    void Edit()
    {
        profile.interactable = false;
        dialog.SetActive(true);
        cancelLabel.text = PlayerProfile.Chosen ? "CANCEL" : "PLAY AS GUEST";
        nickname.text = PlayerProfile.Name;
        UpdateActions(nickname.text);
        if (PlayerProfile.Chosen || !Application.isMobilePlatform)
        {
            nickname.Select();
            nickname.ActivateInputField();
        }
    }

    void UpdateActions(string value)
    {
        save.interactable = !string.IsNullOrWhiteSpace(value);
        // An empty first visit can go straight to a local guest run.
        play.interactable = value.Trim() == PlayerProfile.Name;
    }

    void Save()
    {
        if (!save.interactable) return;
        PlayerProfile.Select(nickname.text);
        Close();
    }

    void Close()
    {
        if (!PlayerProfile.Chosen) PlayerProfile.Select("");
        dialog.SetActive(false);
        play.interactable = profile.interactable = quit.interactable = true;
        Refresh();
        EventSystem.current.SetSelectedGameObject(null);
    }

    void LateUpdate()
    {
        if (!dialog.activeSelf) return;
        if (Input.GetKeyDown(KeyCode.Escape)) Close();
        else if ((Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            && EventSystem.current.currentSelectedGameObject == nickname.gameObject) Save();
    }

    public void StartGame()
    {
        if (loading || !play.interactable) return;
        if (dialog.activeSelf) Close();
        loading = true;
        SceneManager.LoadScene("MainScene");
    }

    public void QuitGame() => Application.Quit();
}
