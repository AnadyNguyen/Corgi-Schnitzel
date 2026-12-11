using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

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
        if (gameStarting)
            return;

        gameStarting = true;
        canvasGroup.interactable = false;

        logoRockTween?.Kill();

        Sequence outro = DOTween.Sequence();

        outro.Append(restartButton.DOScale(
            new Vector3(buttonStartScale.x * 1.15f,
                        buttonStartScale.y * 0.8f,
                        buttonStartScale.z),
            0.12f));

        outro.Append(restartButton.DOScale(buttonStartScale, 0.12f));

        outro.Append(restartButton.DOAnchorPos(
            buttonStartPosition + Vector2.down * 700f, 0.5f)
            .SetEase(Ease.InCubic));

        outro.Join(logo.DORotate(Vector3.zero, 0.3f));

        outro.Append(logo.DOAnchorPos(
            logoStartPosition + Vector2.up * 900f, 0.6f)
            .SetEase(Ease.InCubic));

        outro.Append(tintPanel.DOFade(0f, 0.7f));

        outro.OnComplete(() =>
        {
            canvasGroup.blocksRaycasts = false;

            playerMovement.SetInputEnabled(true);
            wallController.BeginGame();
        });
    }

    private void OnDestroy()
    {
        restartButtonComponent?.onClick.RemoveListener(StartGame);
        logoRockTween?.Kill();
    }
}