using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class PromptUI : MonoBehaviour
{
    public TMP_InputField input;     // assign in Inspector
    public Button submit;            // assign in Inspector
    public AiWorldManager world;     // assign in Inspector

    void Awake()
    {
        submit.onClick.AddListener(() =>
        {
            var text = input.text.Trim();
            if (!string.IsNullOrEmpty(text))
            {
                world.SendPrompt(text);
                input.text = "";
                input.ActivateInputField();
            }
        });
    }
}
