using UnityEngine;

[CreateAssetMenu(fileName = "Visitor_", menuName = "Outbound04/Visitor")]
public class VisitorData : ScriptableObject
{
    public string visitorName = "Иванов А.";
    public string carPlate = "А 402 КТ";
    public string passNumber = "04-118";
    public string destination = "Лесопилка №2";
    [TextArea(2, 4)] public string dialogue = "Добрый вечер, еду со смены.";
    public Color carColor = new Color(0.35f, 0.1f, 0.1f);
    public bool shouldAllow = true;
}