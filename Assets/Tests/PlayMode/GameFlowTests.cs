using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class GameFlowTests
{
    private GameManager manager;
    private MethodInfo selectOption;
    private static readonly string ScreenshotDirectory = Path.GetFullPath("Artifacts/Tests");

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        Directory.CreateDirectory(ScreenshotDirectory);
    }

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        foreach (ScenarioData scenario in ScenarioLoader.EnsureExists().GetAllScenarios())
        {
            PlayerPrefs.DeleteKey("scenario_result_" + scenario.id);
        }

        SceneManager.LoadScene("GameScene", LoadSceneMode.Single);
        yield return null;
        yield return new WaitForSeconds(0.25f);
        manager = Object.FindObjectOfType<GameManager>();
        Assert.IsNotNull(manager, "GameManager не создан");
        selectOption = typeof(GameManager).GetMethod("SelectOption", BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.IsNotNull(selectOption);
    }

    [UnityTest]
    public IEnumerator MenuAndAllScenariosOpen()
    {
        ScenarioLoader loader = ScenarioLoader.Instance;
        Assert.IsNotNull(loader);
        Assert.IsTrue(loader.IsReady, loader.LoadError);
        Assert.AreEqual(12, loader.GetAllScenarios().Count);
        UnityEngine.UI.Button[] menuButtons = Object.FindObjectsOfType<UnityEngine.UI.Button>();
        Assert.Greater(menuButtons.Length, 0, "В меню нет кнопок");
        foreach (UnityEngine.UI.Button button in menuButtons)
        {
            Assert.IsNotNull(button.GetComponentInParent<Canvas>(), "Кнопка меню находится вне Canvas и не отображается");
        }
        ScreenCapture.CaptureScreenshot(Path.Combine(ScreenshotDirectory, "01_menu.png"));
        yield return null;

        foreach (ScenarioData scenario in loader.GetAllScenarios())
        {
            Assert.IsNotNull(scenario.road_layout, scenario.id + ": нет дороги");
            Assert.IsNotNull(scenario.actors, scenario.id + ": нет участников");
            Assert.GreaterOrEqual(scenario.options.Count, 2, scenario.id + ": мало ответов");
            int correct = 0;
            foreach (Option option in scenario.options) if (option.is_correct) correct++;
            Assert.AreEqual(1, correct, scenario.id + ": должен быть один верный ответ");
            AssertRightHandTraffic(scenario);

            manager.OpenScenario(scenario.id);
            yield return null;
            Assert.IsNotNull(Object.FindObjectOfType<RoadView>(), scenario.id + ": дорога не создана");
            GameObject background = GameObject.Find("StaticRoadBackground");
            Assert.IsNotNull(background, scenario.id + ": не создан статический фон дороги");
            Assert.IsNotNull(background.GetComponent<UnityEngine.UI.Image>().sprite, scenario.id + ": не загружено изображение дороги");
            if (scenario.road_layout.type == "cross")
            {
                Assert.IsNull(GameObject.Find("HorizontalRoad"), scenario.id + ": программная дорога дублирует статический фон");
                Assert.IsNull(GameObject.Find("CrosswalkNorth"), scenario.id + ": пешеходный переход дублирует статический фон");
            }
            else
            {
                Assert.IsNull(GameObject.Find("Roundabout"), scenario.id + ": программный круг дублирует статический фон");
                Assert.IsNull(GameObject.Find("RingLaneMark"), scenario.id + ": разметка круга дублирует статический фон");
            }
            GameObject player = GameObject.Find("player");
            Assert.IsNotNull(player, scenario.id + ": нет автомобиля игрока");
            UnityEngine.UI.Image playerImage = player.GetComponent<UnityEngine.UI.Image>();
            Assert.IsNotNull(playerImage.sprite, scenario.id + ": не загружен спрайт автомобиля игрока");
            Assert.AreEqual("Cars/blue_sedan", playerImage.sprite.name, scenario.id + ": у игрока неверный спрайт");
            Assert.IsNull(player.GetComponent<UnityEngine.UI.Outline>(), scenario.id + ": рамка игрока должна быть убрана");
            if (scenario.id == "light_arrow_left")
            {
                Assert.IsNotNull(GameObject.Find("IndicatorLeftFront"), "У поворачивающего автомобиля нет поворотника");
                UnityEngine.UI.Image pedestrian = GameObject.Find("pedestrian").GetComponent<UnityEngine.UI.Image>();
                Assert.IsNotNull(pedestrian.sprite, "Пешеход должен использовать спрайт человека");
            }
            if (scenario.road_layout.has_regulator)
            {
                GameObject regulator = GameObject.Find("Regulator_" + scenario.road_layout.regulator_pose);
                Assert.IsNotNull(regulator, scenario.id + ": не создан регулировщик");
                Assert.IsNotNull(regulator.GetComponent<UnityEngine.UI.Image>().sprite, scenario.id + ": нет спрайта жеста");
            }
            if (scenario.id == "roundabout_enter")
            {
                Actor circleCar = scenario.actors.Find(actor => actor.id == "npc_circle");
                Assert.Less(circleCar.start_pos.x, 0, "Автомобиль на круге должен приближаться к въезду слева");
                Assert.Less(circleCar.path[1].y, circleCar.path[0].y, "На западной части круга движение должно быть на юг — против часовой стрелки");
                Assert.IsNotNull(GameObject.Find("StaticRoadBackground"), "На круге нет разметки статического фона");
                foreach (UnityEngine.UI.Text text in Object.FindObjectsOfType<UnityEngine.UI.Text>()) Assert.AreNotEqual("КРУГ", text.text);
            }
            if (scenario.road_layout.has_signs && scenario.road_layout.type != "roundabout")
            {
                string signNumber = scenario.road_layout.main_road_direction == "horizontal" ? "2.4" : "2.1";
                GameObject sign = GameObject.Find("PrioritySign_" + signNumber);
                Assert.IsNotNull(sign, scenario.id + ": не создан знак " + signNumber);
                UnityEngine.UI.Image signImage = sign.GetComponent<UnityEngine.UI.Image>();
                Assert.IsNotNull(signImage.sprite, scenario.id + ": у знака нет настоящей формы");
                Assert.IsTrue(signImage.sprite.name.StartsWith("PDD_"), scenario.id + ": используется не изображение знака ПДД");
                Assert.Greater(signImage.rectTransform.anchoredPosition.x, 0, scenario.id + ": знак должен быть справа по ходу движения игрока");
            }
            if (scenario.road_layout.has_traffic_light)
            {
                RectTransform red = GameObject.Find("Red").GetComponent<RectTransform>();
                RectTransform green = GameObject.Find("Green").GetComponent<RectTransform>();
                Assert.Greater(red.anchoredPosition.y, green.anchoredPosition.y, scenario.id + ": красный должен быть сверху");
                if (scenario.road_layout.light_state == "red_arrow_left")
                {
                    RectTransform section = GameObject.Find("AdditionalSection_Left").GetComponent<RectTransform>();
                    Assert.AreEqual(green.anchoredPosition.y, section.anchoredPosition.y, 0.01f, "Дополнительная секция не на уровне зелёного");
                    Assert.Less(section.anchoredPosition.x, red.anchoredPosition.x, "Левая дополнительная секция должна быть слева от светофора");
                }
            }
            bool needsStopLine = scenario.road_layout.has_traffic_light || scenario.road_layout.has_regulator || (scenario.road_layout.has_signs && scenario.road_layout.main_road_direction == "horizontal");
            if (needsStopLine) Assert.IsNotNull(GameObject.Find("StopLine"), scenario.id + ": нет стоп-линии");
            foreach (UnityEngine.UI.Button button in Object.FindObjectsOfType<UnityEngine.UI.Button>())
            {
                Assert.IsNotNull(button.GetComponentInParent<Canvas>(), scenario.id + ": кнопка находится вне Canvas");
            }
        }

        ScreenCapture.CaptureScreenshot(Path.Combine(ScreenshotDirectory, "02_last_scenario.png"));
        yield return null;
    }

    [UnityTest]
    public IEnumerator CorrectAnswerSavesProgressAndShowsFeedback()
    {
        ScenarioData scenario = ScenarioLoader.Instance.GetScenario("eq_straight_right");
        manager.OpenScenario(scenario.id);
        yield return null;
        ScreenCapture.CaptureScreenshot(Path.Combine(ScreenshotDirectory, "03_scenario.png"));
        yield return null;

        Option correct = scenario.options.Find(option => option.is_correct);
        selectOption.Invoke(manager, new object[] { correct });
        yield return new WaitForSeconds(4.5f);

        Assert.AreEqual(1, PlayerPrefs.GetInt("scenario_result_" + scenario.id, -1));
        GameUI ui = Object.FindObjectOfType<GameUI>();
        Assert.IsNotNull(ui);
        Assert.IsTrue(ui.CanContinue, "После анимации не появился переход дальше");
        ScreenCapture.CaptureScreenshot(Path.Combine(ScreenshotDirectory, "04_feedback.png"));
        yield return null;
    }

    [UnityTest]
    public IEnumerator IncorrectAnswerIsSavedAsError()
    {
        ScenarioData scenario = ScenarioLoader.Instance.GetScenario("light_red_stop");
        manager.OpenScenario(scenario.id);
        yield return null;
        Option incorrect = scenario.options.Find(option => !option.is_correct);
        selectOption.Invoke(manager, new object[] { incorrect });
        yield return new WaitForSeconds(3.2f);

        Assert.AreEqual(0, PlayerPrefs.GetInt("scenario_result_" + scenario.id, -1));
        Assert.IsTrue(Object.FindObjectOfType<GameUI>().CanContinue);
    }

    [UnityTest]
    public IEnumerator IncorrectAnswerStopsBothVehiclesBeforeContact()
    {
        ScenarioData scenario = ScenarioLoader.Instance.GetScenario("eq_straight_right");
        manager.OpenScenario(scenario.id);
        yield return null;
        Option incorrect = scenario.options.Find(option => option.animation == "collision");
        selectOption.Invoke(manager, new object[] { incorrect });
        yield return new WaitForSeconds(3f);

        Vector2 playerPosition = GameObject.Find("player").GetComponent<RectTransform>().anchoredPosition;
        Vector2 npcPosition = GameObject.Find("npc_right").GetComponent<RectTransform>().anchoredPosition;
        Vector2 encounter = new Vector2(0.65f * 61f, 0.65f * 61f);
        Assert.AreEqual(encounter.y - 58f, playerPosition.y, 0.5f, "Игрок не остановился перед точкой контакта");
        Assert.AreEqual(encounter.x + 58f, npcPosition.x, 0.5f, "Второй автомобиль не остановился синхронно");
        Assert.Greater(Vector2.Distance(playerPosition, npcPosition), 76f, "Спрайты автомобилей наложились");
        Assert.IsNotNull(GameObject.Find("CollisionMarker"));
        Assert.IsNotNull(Resources.Load<AudioClip>("Audio/brake_then_hit"));
    }

    private static void AssertRightHandTraffic(ScenarioData scenario)
    {
        if (scenario.road_layout.type == "roundabout") return;
        foreach (Actor actor in scenario.actors)
        {
            if (actor.type != "player" && actor.type != "npc") continue;
            Assert.GreaterOrEqual(actor.path.Count, 2, scenario.id + "/" + actor.id + ": нет траектории");
            AssertLane(actor, true, scenario.id);
            AssertLane(actor, false, scenario.id);

            Position start = actor.path[0];
            Position next = actor.path[1];
            float expectedRotation = Mathf.Atan2(next.x - start.x, next.y - start.y) * Mathf.Rad2Deg;
            Assert.AreEqual(0, Mathf.DeltaAngle(actor.start_rotation, expectedRotation), scenario.id + "/" + actor.id + ": автомобиль развёрнут не по движению");
        }
    }

    private static void AssertLane(Actor actor, bool start, string scenarioId)
    {
        int pointIndex = start ? 0 : actor.path.Count - 1;
        int otherIndex = start ? 1 : actor.path.Count - 2;
        Position point = actor.path[pointIndex];
        Position other = actor.path[otherIndex];
        float dx = start ? other.x - point.x : point.x - other.x;
        float dy = start ? other.y - point.y : point.y - other.y;
        string message = scenarioId + "/" + actor.id + (start ? ": старт на встречной полосе" : ": завершение на встречной полосе");

        if (Mathf.Abs(dx) > Mathf.Abs(dy))
        {
            if (dx > 0) Assert.Less(point.y, 0, message);
            else Assert.Greater(point.y, 0, message);
        }
        else
        {
            if (dy > 0) Assert.Greater(point.x, 0, message);
            else Assert.Less(point.x, 0, message);
        }
    }

    [TearDown]
    public void TearDown()
    {
        if (ScenarioLoader.Instance == null) return;
        foreach (ScenarioData scenario in ScenarioLoader.Instance.GetAllScenarios())
        {
            PlayerPrefs.DeleteKey("scenario_result_" + scenario.id);
        }
        PlayerPrefs.DeleteKey("total_score");
    }
}
