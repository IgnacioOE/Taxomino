using TMPro;
using UnityEngine;

public partial class MenuController
{
    [Header("Menu principal")]
    public GameObject MainMenuView;
    public GameObject InstructionsView;
    public GameObject CreditsView;

    private void ResolveMainMenuPanels()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) return;
        if (MainMenuView == null) MainMenuView = canvas.transform.Find("MainMenu")?.gameObject;
        if (InstructionsView == null) InstructionsView = canvas.transform.Find("instruccpanel")?.gameObject;
        if (CreditsView == null) CreditsView = canvas.transform.Find("Cr\u00e9ditosPanel")?.gameObject;
        DisableInformationTextRaycasts(InstructionsView);
        DisableInformationTextRaycasts(CreditsView);
    }

    private static void DisableInformationTextRaycasts(GameObject panel)
    {
        if (panel == null) return;
        foreach (TMP_Text label in panel.GetComponentsInChildren<TMP_Text>(true))
            label.raycastTarget = false;
    }

    public void ShowMainMenu()
    {
        SetScreen(MainMenuView);
    }

    public void ShowMainView()
    {
        SetScreen(MainView);
    }

    public void ShowInstructions()
    {
        SetScreen(InstructionsView);
    }

    public void ShowCredits()
    {
        SetScreen(CreditsView);
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
