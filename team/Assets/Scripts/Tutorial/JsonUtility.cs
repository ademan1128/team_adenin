using System;

[Serializable]
public class Dialogue
{
    public string type;
    public string practiceType;
    public string name;
    public string serif;
}

[Serializable]
public class DialogueData
{
    public Dialogue[] dialogues;
}