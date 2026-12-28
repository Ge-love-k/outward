using UnityEngine;

[CreateAssetMenu(menuName = "Outbound/Visitor Data")]
public class VisitorData : ScriptableObject
{
    public string driverName;
    public string plateNumber;
    public string passNumber;
    public string passIssueDate;
    public string passExpiryDate;
    public string destination;
    public string cargoInfo;
    public bool hasSpecialPermit;
    public string specialPermitLabel;
    public string arrivalTime;

    [TextArea(2, 4)]
    public string dialogueLine;
    [TextArea(1, 3)]
    public string allowReaction;
    [TextArea(1, 3)]
    public string denyReaction;
    public AudioClip voiceClip;
    public AudioClip voiceBlipClip;
    public float voiceBlipPitch = 1f;
    public AudioClip arrivalStingClip;
    public float arrivalStingVolume = 1f;
    public float dialogueDelayAfterSting = 0f;
    public bool runOnApproach = false;
    public float approachSpeedOverride = 0f;

    public bool shouldAllow;
    [TextArea(1, 2)]
    public string violationReason;

    public bool isPhoneCall;
    public AudioClip phoneCallClip;
    public bool isFinalVisitor;
    [Range(0, 2)] public int carModelIndex = 0;
    public Color carColor = Color.white;
    public int driverModelIndex = 0;
    public bool fromOppositeSide = false;
    public bool headlightsOn = true;

    public bool hasPostDecisionCall = false;
    [TextArea(2, 4)]
    public string allowCallLine;
    [TextArea(2, 4)]
    public string denyCallLine;
    public AudioClip allowCallClip;
    public AudioClip denyCallClip;
    public float postDecisionCallDuration = 8f;

    public string FormatPassText(int valueColumnPercent = 45)
    {
        const string labelColor = "#52473A"; 
        const string valueColor = "#241E18"; 
        const string permitColor = "#243828";

        string col = $"<pos={valueColumnPercent}%>";

        string Line(string label, string value, string customColor = null)
        {
            string c = customColor ?? valueColor;
            return $"<color={labelColor}>{label}:</color>{col}<color={c}>{value}</color>\n";
        }

        string permit = hasSpecialPermit
            ? (string.IsNullOrEmpty(specialPermitLabel) ? "ДА" : specialPermitLabel)
            : "НЕТ";

        return
            Line("ФИО", driverName) +
            Line("ГОС. НОМЕР", plateNumber) +
            Line("ПРОПУСК №", passNumber) +
            Line("ЦЕЛЬ", destination) +
            Line("ДАТА ВЫДАЧИ", passIssueDate) +
            Line("СРОК", $"ДО {passExpiryDate}") +
            Line("ГРУЗ", cargoInfo) +
            Line("СПЕЦДОПУСК", permit, hasSpecialPermit ? permitColor : valueColor) +
            Line("ВРЕМЯ", arrivalTime);
    }
}