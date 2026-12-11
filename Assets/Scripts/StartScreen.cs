using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class StartScreen : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private Image tintPanel;
    [SerializeField] private RectTransform logo;
    [SerializeField] private RectTransform playButton;
    [SerializeField] private Button playButtonComponent;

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
        buttonStartPosition = playButton.anchoredPosition;
        buttonStartScale = playButton.localScale;

        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = true;

        logo.anchoredPosition = logoStartPosition + Vector2.up * 900f;
        playButton.anchoredPosition = buttonStartPosition + Vector2.down * 700f;

        playButtonComponent.onClick.AddListener(StartGame);

        Sequence intro = DOTween.Sequence();

        intro.Append(logo.DOAnchorPos(logoStartPosition, 0.9f)
            .SetEase(Ease.OutBack));

        intro.Append(playButton.DOAnchorPos(buttonStartPosition, 0.65f)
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

        outro.Append(playButton.DOScale(
            new Vector3(buttonStartScale.x * 1.15f,
                        buttonStartScale.y * 0.8f,
                        buttonStartScale.z),
            0.12f));

        outro.Append(playButton.DOScale(buttonStartScale, 0.12f));

        outro.Append(playButton.DOAnchorPos(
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
        playButtonComponent?.onClick.RemoveListener(StartGame);
        logoRockTween?.Kill();
    }
}