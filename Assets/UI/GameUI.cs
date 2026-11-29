using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class GameUI : MonoBehaviour
{
    private static readonly Color Background = Hex("EEF2F3");
    private static readonly Color Ink = Hex("17252E");
    private static readonly Color Muted = Hex("63747C");
    private static readonly Color Teal = Hex("087F8C");
    private static readonly Color TealDark = Hex("08646D");
    private static readonly Color Orange = Hex("F4A261");
    private static readonly Color Success = Hex("248A68");
    private static readonly Color Danger = Hex("C64B4B");

    private Font font;
    private GameObject menuRoot;
    private GameObject gameRoot;
    private Text scenarioIndexText;
    private Text scoreText;
    private Text titleText;
    private Text typeText;
    private Text descriptionText;
    private Text questionText;
    private Text feedbackTitle;
    private Text feedbackText;
    private GameObject feedbackPanel;
    private Button nextButton;
    private readonly List<Button> optionButtons = new List<Button>();
    private readonly List<Text> optionNumberTexts = new List<Text>();

    public RectTransform RoadContainer { get; private set; }
    public bool CanContinue { get; private set; }
    public event Action ContinueRequested;

    public void Build()
    {
        font = Resources.Load<Font>("Fonts/Arial");
        EnsureEventSystem();

        GameObject canvasObject = new GameObject("GameCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1440, 900);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        Image background = Panel(canvasObject.transform, "Background", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Background);
        background.rectTransform.offsetMin = Vector2.zero;
        background.rectTransform.offsetMax = Vector2.zero;
    }

    public void ShowMenu(List<ScenarioData> scenarios, Dictionary<string, bool> results, Action<string> scenarioSelected, Action nextScenario)
    {
        ClearRoots();
        menuRoot = Root("Menu", transform);
        AddHeader(menuRoot.transform, "ТРЕНАЖЁР ПДД", "12 ситуаций  /  проезд перекрёстков", null);

        Label(menuRoot.transform, "MenuTitle", "Реши. Увидь. Запомни.", new Vector2(64, -142), new Vector2(860, 64), 44, Ink, FontStyle.Bold, TextAnchor.MiddleLeft);
        Label(menuRoot.transform, "MenuSubtitle", "Выбери ситуацию и правильный порядок проезда. После ответа увидишь движение участников и разбор по ПДД.", new Vector2(66, -214), new Vector2(990, 54), 21, Muted, FontStyle.Normal, TextAnchor.UpperLeft);

        int completed = results.Count;
        int correct = 0;
        foreach (bool value in results.Values) if (value) correct++;
        Label(menuRoot.transform, "Progress", $"Пройдено {completed} из {scenarios.Count}   •   Верно {correct}", new Vector2(1020, -153), new Vector2(350, 44), 20, TealDark, FontStyle.Bold, TextAnchor.MiddleRight);

        Button continueButton = CreateButton(menuRoot.transform, "ContinueButton", completed == scenarios.Count ? "ПОВТОРИТЬ ТРЕНИРОВКУ" : "НАЧАТЬ ТРЕНИРОВКУ", new Vector2(1080, -215), new Vector2(294, 58), Teal, () => nextScenario());
        continueButton.GetComponentInChildren<Text>().fontSize = 17;

        float cardWidth = 316;
        float cardHeight = 130;
        float gapX = 20;
        float gapY = 18;
        float startX = 64;
        float startY = -310;

        for (int i = 0; i < scenarios.Count; i++)
        {
            ScenarioData scenario = scenarios[i];
            int column = i % 4;
            int row = i / 4;
            Vector2 position = new Vector2(startX + column * (cardWidth + gapX), startY - row * (cardHeight + gapY));
            bool answered = results.ContainsKey(scenario.id);
            Color cardColor = answered ? (results[scenario.id] ? Hex("E3F2EB") : Hex("F8E8E5")) : Color.white;
            Button card = CreateCard(menuRoot.transform, scenario.id, position, new Vector2(cardWidth, cardHeight), cardColor, () => scenarioSelected(scenario.id));

            string status = answered ? (results[scenario.id] ? "✓  РЕШЕНО ВЕРНО" : "↻  СТОИТ ПОВТОРИТЬ") : $"{i + 1:00}  /  {TypeName(scenario.type).ToUpperInvariant()}";
            Color statusColor = answered ? (results[scenario.id] ? Success : Danger) : Teal;
            Label(card.transform, "Status", status, new Vector2(18, -16), new Vector2(278, 24), 13, statusColor, FontStyle.Bold, TextAnchor.MiddleLeft);
            Label(card.transform, "Title", scenario.title, new Vector2(18, -46), new Vector2(278, 48), 19, Ink, FontStyle.Bold, TextAnchor.UpperLeft);
            Label(card.transform, "Difficulty", $"Сложность  {new string('●', Mathf.Clamp(scenario.difficulty, 1, 3))}{new string('○', 3 - Mathf.Clamp(scenario.difficulty, 1, 3))}", new Vector2(18, -103), new Vector2(278, 20), 13, Muted, FontStyle.Normal, TextAnchor.MiddleLeft);
        }

        Label(menuRoot.transform, "Footer", "Выбирай ответ кнопкой или клавишами 1–4. Прогресс сохраняется на этом устройстве.", new Vector2(66, -844), new Vector2(1200, 28), 16, Muted, FontStyle.Normal, TextAnchor.MiddleLeft);
    }

    public void ShowScenario(ScenarioData scenario, int index, int total, int score, Action<Option> answerSelected, Action menuRequested)
    {
        ClearRoots();
        gameRoot = Root("Scenario", transform);
        AddHeader(gameRoot.transform, "ПЕРЕКРЁСТОК", TypeName(scenario.type), menuRequested);
        scenarioIndexText.text = $"СИТУАЦИЯ {index + 1:00} / {total:00}";
        scoreText.text = $"ВЕРНО: {score}";

        Image roadPanel = Panel(gameRoot.transform, "RoadPanel", new Vector2(0, 1), new Vector2(0, 1), new Vector2(36, -102), new Vector2(866, 746), Hex("DDE6DE"));
        roadPanel.rectTransform.pivot = new Vector2(0, 1);
        RoadContainer = roadPanel.rectTransform;

        Panel(gameRoot.transform, "QuestionPanel", new Vector2(0, 1), new Vector2(0, 1), new Vector2(926, -102), new Vector2(478, 746), Color.white).rectTransform.pivot = new Vector2(0, 1);
        Label(gameRoot.transform, "Type", TypeName(scenario.type).ToUpperInvariant(), new Vector2(956, -132), new Vector2(420, 26), 14, Teal, FontStyle.Bold, TextAnchor.MiddleLeft);
        titleText = Label(gameRoot.transform, "Title", scenario.title, new Vector2(956, -168), new Vector2(420, 66), 29, Ink, FontStyle.Bold, TextAnchor.UpperLeft);
        descriptionText = Label(gameRoot.transform, "Description", scenario.description, new Vector2(956, -242), new Vector2(420, 100), 18, Muted, FontStyle.Normal, TextAnchor.UpperLeft);
        questionText = Label(gameRoot.transform, "Question", scenario.question, new Vector2(956, -356), new Vector2(420, 86), 22, Ink, FontStyle.Bold, TextAnchor.UpperLeft);

        optionButtons.Clear();
        optionNumberTexts.Clear();
        float optionY = -458;
        for (int i = 0; i < scenario.options.Count; i++)
        {
            Option option = scenario.options[i];
            Button button = CreateCard(gameRoot.transform, "Option" + i, new Vector2(950, optionY - i * 78), new Vector2(430, 66), Hex("F3F6F6"), () => answerSelected(option));
            Label(button.transform, "Number", (i + 1).ToString(), new Vector2(16, -17), new Vector2(28, 32), 17, Teal, FontStyle.Bold, TextAnchor.MiddleCenter);
            Label(button.transform, "Text", option.text, new Vector2(54, -10), new Vector2(358, 48), 17, Ink, FontStyle.Normal, TextAnchor.MiddleLeft);
            optionButtons.Add(button);
        }

        feedbackPanel = Panel(gameRoot.transform, "Feedback", new Vector2(0, 1), new Vector2(0, 1), new Vector2(950, -694), new Vector2(430, 126), Hex("E3F2EB")).gameObject;
        feedbackPanel.GetComponent<RectTransform>().pivot = new Vector2(0, 1);
        feedbackTitle = Label(feedbackPanel.transform, "FeedbackTitle", "ВЕРНО", new Vector2(18, -14), new Vector2(274, 28), 16, Success, FontStyle.Bold, TextAnchor.MiddleLeft);
        feedbackText = Label(feedbackPanel.transform, "FeedbackText", "", new Vector2(18, -43), new Vector2(394, 72), 15, Ink, FontStyle.Normal, TextAnchor.UpperLeft);
        nextButton = CreateButton(feedbackPanel.transform, "NextButton", "ДАЛЕЕ", new Vector2(310, -12), new Vector2(102, 34), Teal, () => ContinueRequested?.Invoke());
        nextButton.GetComponentInChildren<Text>().fontSize = 13;
        feedbackPanel.SetActive(false);
        CanContinue = false;
    }

    public void SetAnswersLocked(Option selected)
    {
        for (int i = 0; i < optionButtons.Count; i++)
        {
            optionButtons[i].interactable = false;
            Image image = optionButtons[i].GetComponent<Image>();
            Text[] texts = optionButtons[i].GetComponentsInChildren<Text>();
            if (i == CurrentOptions.IndexOf(selected))
            {
                image.color = selected.is_correct ? Hex("D7EEE4") : Hex("F6DEDC");
                foreach (Text text in texts) text.color = selected.is_correct ? Success : Danger;
            }
        }
    }

    private readonly List<Option> CurrentOptions = new List<Option>();

    public void RegisterOptions(IEnumerable<Option> options)
    {
        CurrentOptions.Clear();
        CurrentOptions.AddRange(options);
    }

    public void ShowFeedback(Option option, bool hasNext)
    {
        feedbackPanel.SetActive(true);
        feedbackPanel.GetComponent<Image>().color = option.is_correct ? Hex("E3F2EB") : Hex("F8E8E5");
        feedbackTitle.text = option.is_correct ? "✓  ВЕРНО" : "×  ЕСТЬ ОШИБКА";
        feedbackTitle.color = option.is_correct ? Success : Danger;
        feedbackText.text = option.feedback;
        nextButton.GetComponentInChildren<Text>().text = hasNext ? "ДАЛЕЕ" : "ИТОГИ";
        CanContinue = true;
    }

    public void ShowError(string message)
    {
        ClearRoots();
        menuRoot = Root("Error", transform);
        Label(menuRoot.transform, "ErrorTitle", "Не удалось запустить тренажёр", new Vector2(120, -260), new Vector2(1200, 70), 38, Danger, FontStyle.Bold, TextAnchor.MiddleCenter);
        Label(menuRoot.transform, "ErrorText", message, new Vector2(180, -360), new Vector2(1080, 130), 23, Ink, FontStyle.Normal, TextAnchor.UpperCenter);
    }

    private void AddHeader(Transform parent, string brand, string subtitle, Action menuRequested)
    {
        Panel(parent, "Header", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 0), new Vector2(0, 76), Ink).rectTransform.pivot = new Vector2(0.5f, 1);
        Label(parent, "Brand", brand, new Vector2(38, -20), new Vector2(400, 40), 23, Color.white, FontStyle.Bold, TextAnchor.MiddleLeft);
        Label(parent, "HeaderSubtitle", subtitle, new Vector2(410, -24), new Vector2(450, 32), 15, Hex("B7C7CC"), FontStyle.Normal, TextAnchor.MiddleCenter);
        scenarioIndexText = Label(parent, "ScenarioIndex", "", new Vector2(1000, -24), new Vector2(200, 32), 14, Hex("B7C7CC"), FontStyle.Bold, TextAnchor.MiddleRight);
        scoreText = Label(parent, "Score", "", new Vector2(1208, -24), new Vector2(140, 32), 14, Orange, FontStyle.Bold, TextAnchor.MiddleRight);
        if (menuRequested != null)
        {
            Button menuButton = CreateButton(parent, "MenuButton", "МЕНЮ", new Vector2(1318, -18), new Vector2(88, 40), Hex("2B3E48"), () => menuRequested());
            menuButton.GetComponentInChildren<Text>().fontSize = 14;
            scoreText.rectTransform.anchoredPosition = new Vector2(1120, -24);
        }
    }

    private void ClearRoots()
    {
        if (menuRoot != null) Destroy(menuRoot);
        if (gameRoot != null) Destroy(gameRoot);
        menuRoot = null;
        gameRoot = null;
        RoadContainer = null;
        CanContinue = false;
        optionButtons.Clear();
        CurrentOptions.Clear();
    }

    private GameObject Root(string name, Transform parent)
    {
        GameObject root = new GameObject(name, typeof(RectTransform));
        Transform actualParent = parent == transform ? GetComponentInChildren<Canvas>().transform : parent;
        root.transform.SetParent(actualParent, false);
        RectTransform rect = root.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return root;
    }

    private Button CreateCard(Transform parent, string name, Vector2 position, Vector2 size, Color color, Action clicked)
    {
        Button button = CreateButton(parent, name, "", position, size, color, clicked);
        Text text = button.GetComponentInChildren<Text>();
        if (text != null) Destroy(text.gameObject);
        return button;
    }

    private Button CreateButton(Transform parent, string name, string text, Vector2 position, Vector2 size, Color color, Action clicked)
    {
        Image image = Panel(parent, name, new Vector2(0, 1), new Vector2(0, 1), position, size, color);
        image.rectTransform.pivot = new Vector2(0, 1);
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.94f, 0.98f, 0.98f);
        colors.pressedColor = new Color(0.85f, 0.92f, 0.93f);
        colors.disabledColor = Color.white;
        button.colors = colors;
        button.onClick.AddListener(() => clicked());
        Label(button.transform, "Label", text, Vector2.zero, size, 19, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
        return button;
    }

    private Text Label(Transform parent, string name, string value, Vector2 position, Vector2 size, int fontSize, Color color, FontStyle style, TextAnchor alignment)
    {
        GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        textObject.transform.SetParent(parent, false);
        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0, 1);
        rect.anchorMax = new Vector2(0, 1);
        rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Text text = textObject.GetComponent<Text>();
        text.font = font;
        text.text = value;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.color = color;
        text.alignment = alignment;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.raycastTarget = false;
        text.supportRichText = true;
        return text;
    }

    private static Image Panel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size, Color color)
    {
        GameObject panelObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        panelObject.transform.SetParent(parent, false);
        RectTransform rect = panelObject.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Image image = panelObject.GetComponent<Image>();
        image.color = color;
        return image;
    }

    private static void EnsureEventSystem()
    {
        if (FindObjectOfType<EventSystem>() != null) return;
        GameObject eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        DontDestroyOnLoad(eventSystem);
    }

    public static string TypeName(string type)
    {
        switch (type)
        {
            case "equal": return "Равнозначный перекрёсток";
            case "unequal": return "Неравнозначный перекрёсток";
            case "traffic_light": return "Светофорное регулирование";
            case "regulator": return "Регулировщик";
            case "roundabout": return "Круговое движение";
            default: return "Перекрёсток";
        }
    }

    private static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out Color color);
        return color;
    }
}
