using UnityEngine;

[DisallowMultipleComponent]
public class Inspectable : MonoBehaviour
{
    [SerializeField] private string title;
    [SerializeField] private string description;
    [SerializeField] private string[] colorIds = new string[0];

    public string Title => title;
    public string Description => description;
    public string[] ColorIds => colorIds;

    public void Configure(string newTitle, string newDescription, string[] colors)
    {
        title = newTitle;
        description = newDescription;
        colorIds = colors != null ? (string[])colors.Clone() : new string[0];
    }
}
