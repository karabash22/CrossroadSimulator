using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class RoadView : MonoBehaviour
{
    private const float Scale = 61f;
    private static readonly Color Asphalt = Hex("49565C");
    private static readonly Color AsphaltSecondary = Hex("59666A");
    private static readonly Color Marking = Hex("E9E4CF");
    private static readonly Color Grass = Hex("C9DCC8");

    private readonly Dictionary<string, ActorView> actorViews = new Dictionary<string, ActorView>();
    private readonly List<GameObject> content = new List<GameObject>();
    private ScenarioData scenario;
    private Font font;
    private Image blinkingYellow;
    private GameObject collisionMarker;
    private Coroutine animationCoroutine;
    private AudioSource audioSource;
    private AudioClip encounterClip;

    private class ActorView
    {
        public Actor data;
        public RectTransform rect;
        public List<Vector2> points;
        public Image[] leftIndicators;
        public Image[] rightIndicators;
        public int turnDirection;
    }

    public void Build(ScenarioData data)
    {
        StopAllCoroutines();
        scenario = data;
        font = Resources.Load<Font>("Fonts/Arial");
        actorViews.Clear();
        blinkingYellow = null;
        collisionMarker = null;
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;
        encounterClip = Resources.Load<AudioClip>("Audio/brake_then_hit");

        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            GameObject child = transform.GetChild(i).gameObject;
            child.SetActive(false);
            Destroy(child);
        }

        bool staticBackground = TryBuildStaticRoad();
        if (!staticBackground)
        {
            if (scenario.road_layout.type == "roundabout") BuildRoundabout();
            else BuildCrossroad();
        }

        if (scenario.road_layout.has_crosswalk && !staticBackground) BuildCrosswalks();
        BuildStopLine();
        if (scenario.road_layout.has_traffic_light) BuildTrafficLights();
        if (scenario.road_layout.has_signs) BuildSigns();
        BuildActors();
        BuildLegend();
    }

    private bool TryBuildStaticRoad()
    {
        string backgroundName = scenario.road_layout.type == "roundabout" ? "roundabout_park" : "crossroad_park";
        Sprite backgroundSprite = LoadSprite("RoadTemplates/" + backgroundName);
        if (backgroundSprite == null) return false;

        Image background = Rect(Color.white, Vector2.zero, new Vector2(866, 746), "StaticRoadBackground");
        background.sprite = backgroundSprite;
        background.preserveAspect = false;
        return true;
    }

    private void BuildStopLine()
    {
        if (scenario.road_layout.type == "roundabout") return;
        bool secondaryApproach = scenario.road_layout.has_signs && scenario.road_layout.main_road_direction == "horizontal";
        bool controlledApproach = scenario.road_layout.has_traffic_light || scenario.road_layout.has_regulator;
        if (secondaryApproach || controlledApproach)
        {
            Rect(Color.white, new Vector2(40, -176), new Vector2(82, 8), "StopLine");
        }
    }

    private void BuildCrossroad()
    {
        Rect(Grass, Vector2.zero, new Vector2(866, 746), "Ground");
        Rect(Hex("B6B9B4"), Vector2.zero, new Vector2(866, 252), "HorizontalSidewalk");
        Rect(Hex("B6B9B4"), Vector2.zero, new Vector2(252, 746), "VerticalSidewalk");
        Color horizontalColor = scenario.road_layout.main_road_direction == "vertical" ? AsphaltSecondary : Asphalt;
        Color verticalColor = scenario.road_layout.main_road_direction == "horizontal" ? AsphaltSecondary : Asphalt;
        Image horizontal = Rect(horizontalColor, Vector2.zero, new Vector2(866, 224), "HorizontalRoad");
        Image vertical = Rect(verticalColor, Vector2.zero, new Vector2(224, 746), "VerticalRoad");
        ApplyAsphalt(horizontal);
        ApplyAsphalt(vertical);

        for (int i = -6; i <= 6; i++)
        {
            if (Mathf.Abs(i) < 2) continue;
            Rect(Marking, new Vector2(i * 62, 0), new Vector2(34, 4), "HorizontalDash");
            Rect(Marking, new Vector2(0, i * 62), new Vector2(4, 34), "VerticalDash");
            Rect(new Color(1, 1, 1, 0.34f), new Vector2(i * 62, 107), new Vector2(62, 3), "EdgeLine");
            Rect(new Color(1, 1, 1, 0.34f), new Vector2(i * 62, -107), new Vector2(62, 3), "EdgeLine");
            Rect(new Color(1, 1, 1, 0.34f), new Vector2(107, i * 62), new Vector2(3, 62), "EdgeLine");
            Rect(new Color(1, 1, 1, 0.34f), new Vector2(-107, i * 62), new Vector2(3, 62), "EdgeLine");
        }
    }

    private void BuildRoundabout()
    {
        Vector2 center = new Vector2(0, 28);
        Rect(Grass, Vector2.zero, new Vector2(866, 746), "Ground");
        Rect(Hex("B6B9B4"), center, new Vector2(866, 254), "RoundaboutSidewalkHorizontal");
        Rect(Hex("B6B9B4"), center, new Vector2(254, 746), "RoundaboutSidewalkVertical");
        Image horizontal = Rect(Asphalt, center, new Vector2(866, 230), "RoundaboutApproachHorizontal");
        Image vertical = Rect(Asphalt, center, new Vector2(230, 746), "RoundaboutApproachVertical");
        ApplyAsphalt(horizontal);
        ApplyAsphalt(vertical);

        Image ring = Rect(Asphalt, center, new Vector2(424, 424), "Roundabout");
        ring.sprite = CreateRingSprite();
        ring.type = Image.Type.Simple;
        Image curb = Rect(Hex("D7D5C9"), center, new Vector2(222, 222), "IslandCurb");
        curb.sprite = CreateCircleSprite(256);
        Image island = Rect(Hex("78A878"), center, new Vector2(198, 198), "Island");
        island.sprite = CreateCircleSprite(256);

        for (int i = -6; i <= 6; i++)
        {
            if (Mathf.Abs(i) < 3) continue;
            Rect(Marking, new Vector2(i * 62, center.y), new Vector2(34, 4), "ApproachLaneHorizontal");
            Rect(Marking, new Vector2(0, i * 62 + center.y), new Vector2(4, 34), "ApproachLaneVertical");
        }

        for (int i = 0; i < 24; i++)
        {
            float angle = i * 15f;
            float radians = angle * Mathf.Deg2Rad;
            Vector2 position = new Vector2(Mathf.Sin(radians) * 157, Mathf.Cos(radians) * 157) + center;
            Rect(new Color(1, 1, 1, 0.52f), position, new Vector2(20, 4), "RingLaneMark").rectTransform.localRotation = Quaternion.Euler(0, 0, -angle);
        }

        Rect(Marking, new Vector2(40, -174), new Vector2(82, 8), "RoundaboutEntryLine");
    }

    private void BuildCrosswalks()
    {
        if (scenario.road_layout.type == "roundabout") return;
        for (int i = -4; i <= 4; i++)
        {
            Rect(new Color(1, 1, 1, 0.78f), new Vector2(i * 23, 145), new Vector2(13, 38), "CrosswalkNorth");
            Rect(new Color(1, 1, 1, 0.78f), new Vector2(i * 23, -145), new Vector2(13, 38), "CrosswalkSouth");
            Rect(new Color(1, 1, 1, 0.78f), new Vector2(145, i * 23), new Vector2(38, 13), "CrosswalkEast");
            Rect(new Color(1, 1, 1, 0.78f), new Vector2(-145, i * 23), new Vector2(38, 13), "CrosswalkWest");
        }
    }

    private void BuildTrafficLights()
    {
        BuildTrafficLight(new Vector2(144, -170), true);
        BuildTrafficLight(new Vector2(-144, 170), false);
    }

    private void BuildTrafficLight(Vector2 position, bool playerLight)
    {
        Rect(Hex("26343A"), position, new Vector2(42, 100), "TrafficLight");
        string state = scenario.road_layout.light_state;
        bool red = playerLight && (state == "red" || state == "red_arrow_left");
        bool green = playerLight && state == "green";
        bool yellow = playerLight && state == "yellow_blink";
        Circle(red ? Hex("FF5454") : Hex("552F32"), position + new Vector2(0, 30), 22, "Red");
        Image yellowImage = Circle(yellow ? Hex("FFD34D") : Hex("5C5433"), position, 22, "Yellow");
        Circle(green ? Hex("51E18B") : Hex("294B3B"), position + new Vector2(0, -30), 22, "Green");
        if (yellow) blinkingYellow = yellowImage;

        if (state == "red_arrow_left" && playerLight)
        {
            Vector2 sectionPosition = position + new Vector2(-40, -30);
            Rect(Hex("26343A"), sectionPosition, new Vector2(36, 40), "AdditionalSection_Left");
            Label("←", sectionPosition, new Vector2(34, 36), 29, Hex("51E18B"), FontStyle.Bold);
        }
    }

    private void BuildSigns()
    {
        bool mainHorizontal = scenario.road_layout.main_road_direction == "horizontal";
        Vector2 signPosition = new Vector2(225, -225);
        string signNumber = mainHorizontal ? "2.4" : "2.1";
        Image sign = Rect(Color.white, signPosition, new Vector2(76, 76), "PrioritySign_" + signNumber);
        sign.sprite = CreatePrioritySignSprite(signNumber);
        sign.preserveAspect = true;
        if (scenario.road_layout.has_regulator) BuildRegulator(new Vector2(56, 48));
    }

    private void BuildRegulator(Vector2 position)
    {
        string pose = string.IsNullOrEmpty(scenario.road_layout.regulator_pose) ? "arms_down" : scenario.road_layout.regulator_pose;
        Image regulator = Rect(Color.white, position, new Vector2(88, 116), "Regulator_" + pose);
        regulator.sprite = LoadSprite("Regulator/" + pose);
        regulator.preserveAspect = true;
    }

    private void BuildActors()
    {
        if (scenario.actors == null) return;
        foreach (Actor actor in scenario.actors)
        {
            if (actor == null) continue;
            if (actor.type == "regulator")
            {
                BuildRegulator(ToLocal(actor.start_pos ?? actor.position ?? new Position()));
                continue;
            }

            Vector2 start = ToLocal(actor.start_pos ?? new Position());
            if (actor.type == "pedestrian")
            {
                Image pedestrian = Rect(Color.white, start, new Vector2(42, 64), actor.id);
                pedestrian.sprite = LoadSprite("Pedestrian/person");
                pedestrian.preserveAspect = true;
                actorViews[actor.id] = new ActorView { data = actor, rect = pedestrian.rectTransform, points = PathFor(actor) };
                continue;
            }

            bool isPlayer = actor.type == "player";
            Image car = Rect(Color.white, start, new Vector2(48, 82), actor.id);
            car.sprite = LoadSprite(isPlayer ? "Cars/blue_sedan" : "Cars/red_sedan");
            car.preserveAspect = true;
            car.rectTransform.localRotation = Quaternion.Euler(0, 0, -actor.start_rotation);
            List<Vector2> points = PathFor(actor);
            Image[] leftIndicators;
            Image[] rightIndicators;
            BuildIndicators(car.rectTransform, out leftIndicators, out rightIndicators);
            actorViews[actor.id] = new ActorView
            {
                data = actor,
                rect = car.rectTransform,
                points = points,
                leftIndicators = leftIndicators,
                rightIndicators = rightIndicators,
                turnDirection = GetTurnDirection(points)
            };
        }
    }

    private void BuildIndicators(RectTransform car, out Image[] left, out Image[] right)
    {
        Color amber = Hex("FFB51B");
        left = new[]
        {
            Rect(amber, new Vector2(-22, -27), new Vector2(7, 12), "IndicatorLeftFront", car),
            Rect(amber, new Vector2(-22, 27), new Vector2(7, 12), "IndicatorLeftRear", car)
        };
        right = new[]
        {
            Rect(amber, new Vector2(22, -27), new Vector2(7, 12), "IndicatorRightFront", car),
            Rect(amber, new Vector2(22, 27), new Vector2(7, 12), "IndicatorRightRear", car)
        };
    }

    private static int GetTurnDirection(List<Vector2> points)
    {
        if (points == null || points.Count < 3) return 0;
        Vector2 initial = points[1] - points[0];
        Vector2 final = points[points.Count - 1] - points[points.Count - 2];
        float turn = Cross(initial, final);
        if (turn > 100f) return 1;
        if (turn < -100f) return -1;
        return 0;
    }

    private void BuildLegend()
    {
        string hint = scenario.road_layout.type == "roundabout" ? "Движение против часовой стрелки  •  Синий автомобиль — вы" : "Вид сверху  •  Синий автомобиль — вы";
        Rect(new Color(0.07f, 0.13f, 0.16f, 0.92f), new Vector2(0, 330), new Vector2(610, 42), "SceneHintBackground");
        Label(hint, new Vector2(0, 330), new Vector2(580, 34), 16, Color.white, FontStyle.Bold);
    }

    public void Play(Option option, Action completed)
    {
        if (animationCoroutine != null) StopCoroutine(animationCoroutine);
        animationCoroutine = StartCoroutine(PlayRoutine(option, completed));
    }

    private IEnumerator PlayRoutine(Option option, Action completed)
    {
        if (collisionMarker != null) Destroy(collisionMarker);
        ActorView player = FindPlayer();
        List<ActorView> others = FindOthers();

        if (!option.is_correct && (option.animation == "collision" || option.animation == "violation"))
        {
            yield return PlayDangerEncounter();
        }
        else if (option.animation == "wait" || option.animation == "stop")
        {
            if (others.Count > 0) yield return MoveMany(others, 1.8f, false);
            else yield return new WaitForSeconds(0.65f);
        }
        else if (option.animation == "yield" && option.is_correct)
        {
            if (others.Count > 0) yield return MoveMany(others, 1.7f, false);
            if (player != null) yield return MoveMany(new List<ActorView> { player }, 1.8f, true);
        }
        else if (option.is_correct)
        {
            List<ActorView> moving = new List<ActorView>();
            foreach (ActorView actor in actorViews.Values)
            {
                if (actor.data.type == "player" || actor.data.priority != "wait") moving.Add(actor);
            }
            yield return MoveMany(moving, 2.15f, true);
        }
        else
        {
            yield return MoveMany(new List<ActorView>(actorViews.Values), 2.0f, true);
        }

        yield return new WaitForSeconds(0.25f);
        completed?.Invoke();
        animationCoroutine = null;
    }

    private IEnumerator PlayDangerEncounter()
    {
        ActorView player = FindPlayer();
        List<ActorView> others = FindOthers();
        if (player == null || others.Count == 0)
        {
            if (player != null) yield return MoveMany(new List<ActorView> { player }, 2.1f, true);
            yield break;
        }

        ActorView other = others[0];
        DrawPath(player);
        DrawPath(other);
        float playerDistance;
        float otherDistance;
        Vector2 encounterPoint;
        if (!TryFindIntersection(player.points, other.points, out encounterPoint, out playerDistance, out otherDistance))
        {
            FindClosestPoints(player.points, other.points, out encounterPoint, out playerDistance, out otherDistance);
        }

        float safetyGap = other.data.type == "pedestrian" ? 43f : 58f;
        float playerStop = Mathf.Max(0f, playerDistance - safetyGap);
        float otherStop = Mathf.Max(0f, otherDistance - safetyGap);
        PlaySound(encounterClip);
        yield return MoveToDistances(player, playerStop, other, otherStop, 1.9f);
        ShowCollision(encounterPoint);
    }

    private IEnumerator MoveToDistances(ActorView first, float firstDistance, ActorView second, float secondDistance, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            float braking = 1f - (1f - progress) * (1f - progress);
            SetPositionAtDistance(first, firstDistance * braking);
            SetPositionAtDistance(second, secondDistance * braking);
            yield return null;
        }

        SetPositionAtDistance(first, firstDistance);
        SetPositionAtDistance(second, secondDistance);
    }

    private static bool TryFindIntersection(List<Vector2> first, List<Vector2> second, out Vector2 point, out float firstDistance, out float secondDistance)
    {
        firstDistance = 0f;
        secondDistance = 0f;
        point = Vector2.zero;
        float accumulatedFirst = 0f;
        for (int i = 0; i < first.Count - 1; i++)
        {
            float firstLength = Vector2.Distance(first[i], first[i + 1]);
            float accumulatedSecond = 0f;
            for (int j = 0; j < second.Count - 1; j++)
            {
                float secondLength = Vector2.Distance(second[j], second[j + 1]);
                float firstT;
                float secondT;
                if (SegmentIntersection(first[i], first[i + 1], second[j], second[j + 1], out point, out firstT, out secondT))
                {
                    firstDistance = accumulatedFirst + firstLength * firstT;
                    secondDistance = accumulatedSecond + secondLength * secondT;
                    return true;
                }
                accumulatedSecond += secondLength;
            }
            accumulatedFirst += firstLength;
        }
        return false;
    }

    private static bool SegmentIntersection(Vector2 a, Vector2 b, Vector2 c, Vector2 d, out Vector2 point, out float firstT, out float secondT)
    {
        Vector2 firstDirection = b - a;
        Vector2 secondDirection = d - c;
        float denominator = Cross(firstDirection, secondDirection);
        point = Vector2.zero;
        firstT = 0f;
        secondT = 0f;
        if (Mathf.Abs(denominator) < 0.001f) return false;

        Vector2 difference = c - a;
        firstT = Cross(difference, secondDirection) / denominator;
        secondT = Cross(difference, firstDirection) / denominator;
        if (firstT < 0f || firstT > 1f || secondT < 0f || secondT > 1f) return false;
        point = a + firstDirection * firstT;
        return true;
    }

    private static float Cross(Vector2 first, Vector2 second)
    {
        return first.x * second.y - first.y * second.x;
    }

    private static void FindClosestPoints(List<Vector2> first, List<Vector2> second, out Vector2 point, out float firstDistance, out float secondDistance)
    {
        float firstLength = PathLength(first);
        float secondLength = PathLength(second);
        float bestDistance = float.MaxValue;
        Vector2 firstPoint = first[0];
        Vector2 secondPoint = second[0];
        firstDistance = 0f;
        secondDistance = 0f;
        for (int i = 0; i <= 50; i++)
        {
            float firstSample = firstLength * i / 50f;
            Vector2 firstCandidate = PositionAtDistance(first, firstSample);
            for (int j = 0; j <= 50; j++)
            {
                float secondSample = secondLength * j / 50f;
                Vector2 secondCandidate = PositionAtDistance(second, secondSample);
                float distance = Vector2.Distance(firstCandidate, secondCandidate);
                if (distance >= bestDistance) continue;
                bestDistance = distance;
                firstPoint = firstCandidate;
                secondPoint = secondCandidate;
                firstDistance = firstSample;
                secondDistance = secondSample;
            }
        }
        point = (firstPoint + secondPoint) * 0.5f;
    }

    private static float PathLength(List<Vector2> path)
    {
        float length = 0f;
        for (int i = 0; i < path.Count - 1; i++) length += Vector2.Distance(path[i], path[i + 1]);
        return length;
    }

    private static Vector2 PositionAtDistance(List<Vector2> path, float distance)
    {
        float remaining = distance;
        for (int i = 0; i < path.Count - 1; i++)
        {
            float segmentLength = Vector2.Distance(path[i], path[i + 1]);
            if (remaining <= segmentLength)
            {
                return Vector2.LerpUnclamped(path[i], path[i + 1], segmentLength > 0.001f ? remaining / segmentLength : 0f);
            }
            remaining -= segmentLength;
        }
        return path[path.Count - 1];
    }

    private static void SetPositionAtDistance(ActorView actor, float distance)
    {
        float remaining = distance;
        for (int i = 0; i < actor.points.Count - 1; i++)
        {
            Vector2 from = actor.points[i];
            Vector2 to = actor.points[i + 1];
            float segmentLength = Vector2.Distance(from, to);
            if (remaining <= segmentLength)
            {
                actor.rect.anchoredPosition = Vector2.LerpUnclamped(from, to, segmentLength > 0.001f ? remaining / segmentLength : 0f);
                Vector2 direction = to - from;
                if (direction.sqrMagnitude > 0.1f && actor.data.type != "pedestrian")
                {
                    actor.rect.localRotation = Quaternion.Euler(0, 0, -Mathf.Atan2(direction.x, direction.y) * Mathf.Rad2Deg);
                }
                return;
            }
            remaining -= segmentLength;
        }
        actor.rect.anchoredPosition = actor.points[actor.points.Count - 1];
    }

    private void PlaySound(AudioClip clip)
    {
        if (audioSource != null && clip != null) audioSource.PlayOneShot(clip);
    }

    private IEnumerator MoveMany(List<ActorView> actors, float duration, bool drawPaths)
    {
        if (drawPaths)
        {
            foreach (ActorView actor in actors) DrawPath(actor);
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            foreach (ActorView actor in actors) SetPositionOnPath(actor, t);
            yield return null;
        }

        foreach (ActorView actor in actors) SetPositionOnPath(actor, 1f);
    }

    private void SetPositionOnPath(ActorView actor, float t)
    {
        if (actor.points == null || actor.points.Count == 0) return;
        if (actor.points.Count == 1)
        {
            actor.rect.anchoredPosition = actor.points[0];
            return;
        }

        float scaled = t * (actor.points.Count - 1);
        int index = Mathf.Min(Mathf.FloorToInt(scaled), actor.points.Count - 2);
        float localT = scaled - index;
        Vector2 from = actor.points[index];
        Vector2 to = actor.points[index + 1];
        actor.rect.anchoredPosition = Vector2.LerpUnclamped(from, to, localT);
        Vector2 delta = to - from;
        if (delta.sqrMagnitude > 0.1f && actor.data.type != "pedestrian")
        {
            float rotation = -Mathf.Atan2(delta.x, delta.y) * Mathf.Rad2Deg;
            actor.rect.localRotation = Quaternion.Euler(0, 0, rotation);
        }
    }

    private void DrawPath(ActorView actor)
    {
        if (actor.points == null) return;
        Color pathColor = actor.data.type == "player" ? new Color(0.08f, 0.54f, 0.68f, 0.55f) : new Color(0.91f, 0.44f, 0.32f, 0.4f);
        for (int i = 0; i < actor.points.Count - 1; i++)
        {
            Vector2 from = actor.points[i];
            Vector2 to = actor.points[i + 1];
            float distance = Vector2.Distance(from, to);
            int dashes = Mathf.Max(1, Mathf.FloorToInt(distance / 28));
            for (int j = 1; j <= dashes; j++)
            {
                Vector2 point = Vector2.Lerp(from, to, j / (float)(dashes + 1));
                Circle(pathColor, point, 7, "Trajectory");
            }
        }
    }

    private void ShowCollision(Vector2 encounterPoint)
    {
        Image marker = Circle(new Color(0.9f, 0.16f, 0.16f, 0.88f), encounterPoint, 72, "CollisionMarker");
        collisionMarker = marker.gameObject;
        Label("!", new Vector2(0, -1), new Vector2(70, 70), 50, Color.white, FontStyle.Bold, marker.rectTransform);
    }

    private ActorView FindPlayer()
    {
        foreach (ActorView actor in actorViews.Values) if (actor.data.type == "player") return actor;
        return null;
    }

    private List<ActorView> FindOthers()
    {
        List<ActorView> others = new List<ActorView>();
        foreach (ActorView actor in actorViews.Values)
        {
            if (actor.data.type != "player" && actor.data.priority != "wait") others.Add(actor);
        }
        return others;
    }

    private List<Vector2> PathFor(Actor actor)
    {
        List<Vector2> result = new List<Vector2>();
        if (actor.path != null && actor.path.Count > 0)
        {
            foreach (Position point in actor.path) result.Add(ToLocal(point));
        }
        else
        {
            result.Add(ToLocal(actor.start_pos ?? new Position()));
            if (actor.target_pos != null) result.Add(ToLocal(actor.target_pos));
        }
        return result;
    }

    private void Update()
    {
        if (blinkingYellow != null)
        {
            Color color = blinkingYellow.color;
            color.a = Mathf.PingPong(Time.time * 1.8f, 0.75f) + 0.25f;
            blinkingYellow.color = color;
        }

        bool indicatorOn = Mathf.Repeat(Time.time, 0.9f) < 0.45f;
        foreach (ActorView actor in actorViews.Values)
        {
            if (actor.leftIndicators == null) continue;
            float leftAlpha = actor.turnDirection == 1 && indicatorOn ? 1f : 0.16f;
            float rightAlpha = actor.turnDirection == -1 && indicatorOn ? 1f : 0.16f;
            foreach (Image indicator in actor.leftIndicators) SetAlpha(indicator, leftAlpha);
            foreach (Image indicator in actor.rightIndicators) SetAlpha(indicator, rightAlpha);
        }
    }

    private static void SetAlpha(Image image, float alpha)
    {
        Color color = image.color;
        color.a = alpha;
        image.color = color;
    }

    private Vector2 ToLocal(Position position)
    {
        // The supplied roundabout asset is centered at (0, 0), unlike the old procedural ring.
        float centerOffset = scenario != null && scenario.road_layout.type == "roundabout" ? 0.45f : 0f;
        return new Vector2(position.x * Scale, (position.y - centerOffset) * Scale);
    }

    private Image Rect(Color color, Vector2 position, Vector2 size, string name, Transform parent = null)
    {
        GameObject item = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        item.transform.SetParent(parent == null ? transform : parent, false);
        RectTransform rect = item.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Image image = item.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private Image Circle(Color color, Vector2 position, float diameter, string name, Transform parent = null)
    {
        Image image = Rect(color, position, new Vector2(diameter, diameter), name, parent);
        image.sprite = CreateCircleSprite(64);
        return image;
    }

    private Text Label(string value, Vector2 position, Vector2 size, int fontSize, Color color, FontStyle style, Transform parent = null)
    {
        GameObject item = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        item.transform.SetParent(parent == null ? transform : parent, false);
        RectTransform rect = item.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Text text = item.GetComponent<Text>();
        text.font = font;
        text.text = value;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.color = color;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.raycastTarget = false;
        return text;
    }

    private static void AddOutline(Image image, Color color, float thickness = 2)
    {
        Outline outline = image.gameObject.AddComponent<Outline>();
        outline.effectColor = color;
        outline.effectDistance = new Vector2(thickness, thickness);
    }

    private static Sprite circleSprite;
    private static Sprite ringSprite;
    private static Sprite asphaltSprite;
    private static Sprite mainRoadSignSprite;
    private static Sprite giveWaySignSprite;

    private static void ApplyAsphalt(Image image)
    {
        image.sprite = CreateAsphaltSprite();
        image.type = Image.Type.Tiled;
    }

    private static Sprite LoadSprite(string resourcePath)
    {
        Texture2D texture = Resources.Load<Texture2D>(resourcePath);
        if (texture == null)
        {
            Debug.LogError("Не загружен спрайт: " + resourcePath);
            return null;
        }
        Sprite sprite = Sprite.Create(texture, new UnityEngine.Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f));
        sprite.name = resourcePath;
        return sprite;
    }

    private static Sprite CreateAsphaltSprite()
    {
        if (asphaltSprite != null) return asphaltSprite;
        const int size = 128;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Repeat;
        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int value = 205 + (x * 17 + y * 31 + (x * y) % 23) % 45;
                float shade = value / 255f;
                pixels[y * size + x] = new Color(shade, shade, shade, 1f);
            }
        }
        texture.SetPixels(pixels);
        texture.Apply();
        asphaltSprite = Sprite.Create(texture, new UnityEngine.Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        return asphaltSprite;
    }

    private static Sprite CreateCircleSprite(int size)
    {
        if (circleSprite != null) return circleSprite;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[size * size];
        float radius = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), new Vector2(radius - 0.5f, radius - 0.5f));
                float alpha = Mathf.Clamp01(radius - distance);
                pixels[y * size + x] = new Color(1, 1, 1, alpha);
            }
        }
        texture.SetPixels(pixels);
        texture.Apply();
        circleSprite = Sprite.Create(texture, new UnityEngine.Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        return circleSprite;
    }

    private static Sprite CreateRingSprite()
    {
        if (ringSprite != null) return ringSprite;
        const int size = 512;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[size * size];
        float center = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                float outerAlpha = Mathf.Clamp01(254f - distance);
                float innerAlpha = Mathf.Clamp01(distance - 124f);
                pixels[y * size + x] = new Color(1, 1, 1, Mathf.Min(outerAlpha, innerAlpha));
            }
        }
        texture.SetPixels(pixels);
        texture.Apply();
        ringSprite = Sprite.Create(texture, new UnityEngine.Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        return ringSprite;
    }

    private static Sprite CreatePrioritySignSprite(string signNumber)
    {
        if (signNumber == "2.1" && mainRoadSignSprite != null) return mainRoadSignSprite;
        if (signNumber == "2.4" && giveWaySignSprite != null) return giveWaySignSprite;

        string resourcePath = signNumber == "2.1" ? "RoadSigns/sign_2_1" : "RoadSigns/sign_2_4";
        Texture2D texture = Resources.Load<Texture2D>(resourcePath);
        if (texture == null)
        {
            Debug.LogError("Не загружено изображение знака: " + resourcePath);
            return null;
        }

        Sprite sprite = Sprite.Create(texture, new UnityEngine.Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f));
        sprite.name = "PDD_" + signNumber;
        if (signNumber == "2.1") mainRoadSignSprite = sprite;
        else giveWaySignSprite = sprite;
        return sprite;
    }

    private static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out Color color);
        return color;
    }
}
