using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ToggleSettingRow : MonoBehaviour
{
    [Tooltip("Which on/off value this row changes.")]
    public SettingId setting;
    public Toggle toggle;

    public TMP_Text stateLabel;
    string onText = "On";
    string offText = "Off";
    public void ShowState()
    {
        if (stateLabel != null && toggle != null) 
            stateLabel.text = toggle.isOn ? onText : offText;
    }
}
