using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class NumberSettingRow : MonoBehaviour
{
    [Tooltip("Which value this row changes.")]
    public SettingId setting;
    [Tooltip("The text that shows the value, e.g. '45°'.")]
    public TMP_Text value;
    public Button minus;
    public Button plus;
}
