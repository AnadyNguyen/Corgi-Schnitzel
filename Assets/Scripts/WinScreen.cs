using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using UnityEngine.SceneManagement;

public class WinScreen : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private Image tintPanel;
    [SerializeField] private RectTransform logo;
    [SerializeField] private RectTransform restartButton;
    [SerializeField] private RectTransform winText;
    [SerializeField] private Button restartButtonComponent;

    [Header("Gameplay References")]
    [SerializeField] private Movement playerMovement;
    [SerializeField] private AdvancingWall wallController;
    

    private Vector2 logoStartPosition;
    private Vector2 buttonStartPosition;
    private Vector3 buttonStartScale;

    private Tween logoRockTween;
    private bool gameStarting;

    private void Start()
    {
        logoStartPosition = logo.anchoredPosition;
        buttonStartPosition = restartButton.anchoredPosition;
        buttonStartScale = restartButton.localScale;

        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = true;

        logo.anchoredPosition = logoStartPosition + Vector2.up * 900f;
        restartButton.anchoredPosition = buttonStartPosition + Vector2.down * 700f;

        restartButtonComponent.onClick.AddListener(StartGame);

        Sequence intro = DOTween.Sequence();

        intro.Append(logo.DOAnchorPos(logoStartPosition, 0.9f)
            .SetEase(Ease.OutBack));

        intro.Append(restartButton.DOAnchorPos(buttonStartPosition, 0.65f)
            .SetEase(Ease.OutCubic));

        intro.AppendCallback(() =>
        {
            canvasGroup.interactable = true;

            logoRockTween = logo.DORotate(
                new Vector3(0f, 0f, 4f), 1.2f)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo);
        });
    }

    private void StartGame()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); // Reloads scene
    }

    private void OnDestroy()
    {
        restartButtonComponent?.onClick.RemoveListener(StartGame);
        logoRockTween?.Kill();
    }
}