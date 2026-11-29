using System.Collections.Generic;
using UnityEngine;

public class ScenarioLoader : MonoBehaviour
{
    public static ScenarioLoader Instance { get; private set; }

    private ScenarioList scenarioList;
    private readonly Dictionary<string, ScenarioData> scenariosById = new Dictionary<string, ScenarioData>();

    public bool IsReady { get; private set; }
    public string LoadError { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        LoadScenarios();
    }

    public static ScenarioLoader EnsureExists()
    {
        if (Instance != null) return Instance;

        GameObject loaderObject = new GameObject("ScenarioLoader");
        return loaderObject.AddComponent<ScenarioLoader>();
    }

    private void LoadScenarios()
    {
        TextAsset jsonFile = Resources.Load<TextAsset>("Scenarios/scenarios");
        if (jsonFile == null)
        {
            Fail("Не найден файл Resources/Scenarios/scenarios.json");
            return;
        }

        scenarioList = JsonUtility.FromJson<ScenarioList>(jsonFile.text);
        if (scenarioList?.scenarios == null || scenarioList.scenarios.Count == 0)
        {
            Fail("Файл сценариев пуст или имеет неверную структуру");
            return;
        }

        scenariosById.Clear();
        foreach (ScenarioData scenario in scenarioList.scenarios)
        {
            if (scenario == null || string.IsNullOrWhiteSpace(scenario.id))
            {
                Fail("В файле есть сценарий без идентификатора");
                return;
            }

            if (scenariosById.ContainsKey(scenario.id))
            {
                Fail("Повторяется идентификатор сценария: " + scenario.id);
                return;
            }

            scenariosById.Add(scenario.id, scenario);
        }

        IsReady = true;
        Debug.Log($"Загружено сценариев: {scenariosById.Count}");
    }

    private void Fail(string message)
    {
        IsReady = false;
        LoadError = message;
        Debug.LogError(message);
    }

    public ScenarioData GetScenario(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        scenariosById.TryGetValue(id, out ScenarioData scenario);
        return scenario;
    }

    public List<ScenarioData> GetAllScenarios()
    {
        return scenarioList?.scenarios ?? new List<ScenarioData>();
    }

    public List<ScenarioData> GetScenariosByType(string type)
    {
        return scenarioList?.scenarios.FindAll(s => s.type == type) ?? new List<ScenarioData>();
    }
}
