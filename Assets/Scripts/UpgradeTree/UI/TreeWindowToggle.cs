using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TreeWindowToggle : MonoBehaviour
{
    [Header("Ссылки на UI")]
    [Tooltip("Объект TreePanel, внутри которого лежат линии и узлы")]
    [SerializeField] private GameObject treePanel;
    [Tooltip("Кнопка на экране для сворачивания/разворачивания")]
    [SerializeField] private Button toggleButton;
    [SerializeField] private TMP_Text buttonLabel;

    [Header("Настройки управления")]
    [SerializeField] private KeyCode toggleHotkey = KeyCode.Tab;
    [SerializeField] private bool startHidden = true;
    [SerializeField] private string openText = "Дерево [Tab]";
    [SerializeField] private string closeText = "Закрыть [Tab]";

    [Header("Блокировка игрока при открытом окне")]
    [SerializeField] private bool lockPlayerWhenOpen = true;
    [SerializeField] private PlayerMovementController playerController;

    private bool _isOpen;

    private void Awake()
    {
        if (toggleButton != null)
        {
            toggleButton.onClick.AddListener(ToggleTree);
        }

        SetTreeState(!startHidden);
    }

    private void Update()
    {
        if (Input.GetKeyDown(toggleHotkey))
        {
            ToggleTree();
        }
    }

    public void ToggleTree()
    {
        SetTreeState(!_isOpen);
    }

    public void SetTreeState(bool isOpen)
    {
        _isOpen = isOpen;

        if (treePanel != null)
        {
            treePanel.SetActive(_isOpen);
        }

        if (buttonLabel != null)
        {
            buttonLabel.text = _isOpen ? closeText : openText;
        }

        if (lockPlayerWhenOpen && playerController != null)
        {
            playerController.SetMovementLocked(_isOpen);
        }
    }
}