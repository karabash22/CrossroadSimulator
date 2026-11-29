using System;
using System.Collections.Generic;

[Serializable]
public class ScenarioData
{
    public string id;
    public string type;
    public string title;
    public string description;
    public int difficulty;
    public RoadLayout road_layout;
    public List<Actor> actors = new List<Actor>();
    public string question;
    public List<Option> options = new List<Option>();
}

[Serializable]
public class RoadLayout
{
    public string type;
    public int lanes;
    public bool has_traffic_light;
    public bool has_crosswalk;
    public bool has_regulator;
    public bool has_signs;
    public List<string> signs = new List<string>();
    public string main_road_direction;
    public string light_state;
    public string regulator_pose;
}

[Serializable]
public class Actor
{
    public string id;
    public string type;
    public string sprite;
    public Position start_pos;
    public int start_rotation;
    public Position target_pos;
    public List<Position> path = new List<Position>();
    public Position position;
    public string facing;
    public string gesture;
    public string priority;
}

[Serializable]
public class Position
{
    public float x;
    public float y;

    public Position() { }

    public Position(float x, float y)
    {
        this.x = x;
        this.y = y;
    }
}

[Serializable]
public class Option
{
    public string id;
    public string text;
    public bool is_correct;
    public string feedback;
    public string animation;
}

[Serializable]
public class ScenarioList
{
    public string version;
    public List<ScenarioData> scenarios = new List<ScenarioData>();
}
