using UnityEngine;

public class RoomDoorway : MonoBehaviour
{
    [Header("Направление выхода")]
    [SerializeField] private RoomDirection direction = RoomDirection.North;

    [Header("Состояния проёма")]
    [Tooltip("Косяки, колонны проёма и порог на полу — активны, когда проход открыт.")]
    [SerializeField] private GameObject openVisualRoot;
    [Tooltip("Глухая секция стены + её коллайдер — активны, когда соседа нет.")]
    [SerializeField] private GameObject closedWallRoot;

    public RoomDirection Direction => direction;
    public bool IsOpen { get; private set; }

    public void SetOpen(bool open)
    {
        IsOpen = open;

        if (openVisualRoot != null && openVisualRoot.activeSelf != open)
            openVisualRoot.SetActive(open);

        if (closedWallRoot != null && closedWallRoot.activeSelf != !open)
            closedWallRoot.SetActive(!open);
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = IsOpen
            ? new Color(0.25f, 0.9f, 0.45f, 0.85f)
            : new Color(0.9f, 0.35f, 0.25f, 0.65f);

        Gizmos.DrawWireCube(transform.position, new Vector3(0.8f, 0.8f, 0.1f));
    }
}