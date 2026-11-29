using System.Collections.Generic;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    private ScenarioLoader loader;
    private GameUI ui;
    private RoadView roadView;
    private ScenarioData currentScenario;
    private Option selectedOption;
    private bool isAnswering;
    private readonly Dictionary<string, bool> results = new Dictionary<string, bool>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        loader = ScenarioLoader.EnsureExists();
    }

    private void Start()
    {
        GameObject uiObject = new GameObject("Interface", typeof(RectTransform), typeof(GameUI));
        uiObject.transform.SetParent(transform, false);
        ui = uiObject.GetComponent<GameUI>();
        ui.Build();
        ui.ContinueRequested += Continue;

        if (!loader.IsReady)
        {
            ui.ShowError(loader.LoadError);
            return;
        }

        LoadProgress();
        ShowMenu();
    }

    private void Update()
    {
        if (currentScenario == null) return;

        if (ui.CanContinue && Input.GetKeyDown(KeyCode.Return))
        {
            Continue();
            return;
        }

        if (!isAnswering || currentScenario.options == null) return;
        for (int i = 0; i < currentScenario.options.Count && i < 4; i++)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1 + i) || Input.GetKeyDown(KeyCode.Keypad1 + i))
            {
                SelectOption(currentScenario.options[i]);
                return;
            }
        }
    }

    public void ShowMenu()
    {
        currentScenario = null;
        selectedOption = null;
        isAnswering = false;
        roadView = null;
        ui.ShowMenu(loader.GetAllScenarios(), results, OpenScenario, OpenNextScenario);
    }

    public void OpenScenario(string scenarioId)
    {
        ScenarioData scenario = loader.GetScenario(scenarioId);
        if (scenario == null)
        {
            Debug.LogError("Сценарий не найден: " + scenarioId);
            return;
        }

        currentScenario = scenario;
        selectedOption = null;
        int index = loader.GetAllScenarios().IndexOf(scenario);
        int score = CorrectAnswers();
        ui.ShowScenario(scenario, index, loader.GetAllScenarios().Count, score, SelectOption, ShowMenu);
        ui.RegisterOptions(scenario.options);

        GameObject roadObject = new GameObject("RoadView", typeof(RectTransform), typeof(RoadView));
        roadObject.transform.SetParent(ui.RoadContainer, false);
        RectTransform roadRect = roadObject.GetComponent<RectTransform>();
        roadRect.anchorMin = Vector2.zero;
        roadRect.anchorMax = Vector2.one;
        roadRect.offsetMin = Vector2.zero;
        roadRect.offsetMax = Vector2.zero;
        roadView = roadObject.GetComponent<RoadView>();
        roadView.Build(scenario);
        isAnswering = true;
    }

    private void SelectOption(Option option)
    {
        if (!isAnswering || currentScenario == null || option == null) return;
        isAnswering = false;
        selectedOption = option;

        results[currentScenario.id] = option.is_correct;
        PlayerPrefs.SetInt("scenario_result_" + currentScenario.id, option.is_correct ? 1 : 0);
        PlayerPrefs.SetInt("total_score", CorrectAnswers());
        PlayerPrefs.Save();

        ui.SetAnswersLocked(option);
        roadView.Play(option, () =>
        {
            ui.ShowFeedback(option, HasUnfinishedScenario());
        });
    }

    private void Continue()
    {
        if (selectedOption == null) return;
        OpenNextScenario();
    }

    private void OpenNextScenario()
    {
        List<ScenarioData> scenarios = loader.GetAllScenarios();
        foreach (ScenarioData scenario in scenarios)
        {
            if (!results.ContainsKey(scenario.id))
            {
                OpenScenario(scenario.id);
                return;
            }
        }

        ShowMenu();
    }

    private bool HasUnfinishedScenario()
    {
        foreach (ScenarioData scenario in loader.GetAllScenarios())
        {
            if (!results.ContainsKey(scenario.id)) return true;
        }
        return false;
    }

    private void LoadProgress()
    {
        results.Clear();
        foreach (ScenarioData scenario in loader.GetAllScenarios())
        {
            int result = PlayerPrefs.GetInt("scenario_result_" + scenario.id, -1);
            if (result >= 0) results[scenario.id] = result == 1;
        }
    }

    private int CorrectAnswers()
    {
        int score = 0;
        foreach (bool result in results.Values) if (result) score++;
        return score;
    }

    public void ResetProgress()
    {
        foreach (ScenarioData scenario in loader.GetAllScenarios())
        {
            PlayerPrefs.DeleteKey("scenario_result_" + scenario.id);
        }
        PlayerPrefs.DeleteKey("total_score");
        results.Clear();
        ShowMenu();
    }
}
