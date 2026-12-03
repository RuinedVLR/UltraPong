using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class UpgradePanel : MonoBehaviour
{
    [SerializeField] private UpgradeSelector selector;
    [SerializeField] private GameObject cardPrefab;
    [SerializeField] private Transform cardsContainer;
    [SerializeField] private int upgradesCount = 3;
    [SerializeField] private int screensPerBattle = 2;

    [Header("Selection Animation")]
    [Tooltip("How far (in local Y units) the deselected cards fade in place before being destroyed.")]
    [SerializeField] private float deselectedFadeDuration = 0.25f;
    [Tooltip("How far down the selected card dips before launching, like pulling back a slingshot.")]
    [SerializeField] private float pullBackDistance = 30f;
    [SerializeField] private float pullBackDuration = 0.12f;
    [Tooltip("How far up the selected card flies off screen.")]
    [SerializeField] private float launchDistance = 800f;
    [SerializeField] private float launchDuration = 0.35f;

    private readonly List<UpgradeCardUI> spawnedCards = new();
    private int remainingScreens;
    private bool isAnimatingSelection;

    public void Show()
    {
        remainingScreens = screensPerBattle;
        ShowNextScreen();
    }

    private void ShowNextScreen()
    {
        Clear();
        isAnimatingSelection = false;

        var layoutGroup = cardsContainer.GetComponent<UnityEngine.UI.LayoutGroup>();
        if (layoutGroup != null)
            layoutGroup.enabled = true;

        var upgrades = selector.GetRandomUpgrades(upgradesCount);

        foreach (var upgrade in upgrades)
        {
            var cardObj = Instantiate(cardPrefab, cardsContainer);
            var card = cardObj.GetComponent<UpgradeCardUI>();
            card.Setup(upgrade, HandleUpgradeSelected);
            spawnedCards.Add(card);
        }

        gameObject.SetActive(true);

        // Force the LayoutGroup to compute real positions immediately so we can later
        // snapshot/freeze them before disabling it for the selection animation.
        LayoutRebuilder.ForceRebuildLayoutImmediate(cardsContainer as RectTransform);
    }

    private void HandleUpgradeSelected(UpgradeCardUI selectedCard)
    {
        if (isAnimatingSelection)
            return;

        isAnimatingSelection = true;
        StartCoroutine(PlaySelectionAnimation(selectedCard));
    }

    private IEnumerator PlaySelectionAnimation(UpgradeCardUI selectedCard)
    {
        var layoutGroup = cardsContainer.GetComponent<UnityEngine.UI.LayoutGroup>();
        var cachedPositions = new Dictionary<RectTransform, Vector2>();

        foreach (var card in spawnedCards)
        {
            if (card == null)
                continue;

            RectTransform rt = card.transform as RectTransform;
            if (rt != null)
                cachedPositions[rt] = rt.anchoredPosition;
        }

        if (layoutGroup != null)
            layoutGroup.enabled = false;

        foreach (var kvp in cachedPositions)
        {
            kvp.Key.anchoredPosition = kvp.Value;
        }

        foreach (var card in spawnedCards)
        {
            if (card == null || card == selectedCard)
                continue;

            CanvasGroup group = card.GetComponent<CanvasGroup>();
            if (group == null)
                group = card.gameObject.AddComponent<CanvasGroup>();

            group.DOFade(0f, deselectedFadeDuration).SetEase(Ease.InQuad);
            card.transform.DOScale(0.85f, deselectedFadeDuration).SetEase(Ease.InQuad);
        }

        if (selectedCard != null)
        {
            RectTransform rt = selectedCard.transform as RectTransform;
            Vector3 startPos = rt != null ? (Vector3)rt.anchoredPosition : selectedCard.transform.localPosition;

            Sequence launchSequence = DOTween.Sequence();

            if (rt != null)
            {
                launchSequence.Append(rt.DOAnchorPosY(startPos.y - pullBackDistance, pullBackDuration).SetEase(Ease.OutQuad));
                launchSequence.Append(rt.DOAnchorPosY(startPos.y + launchDistance, launchDuration).SetEase(Ease.InQuad));
            }
            else
            {
                launchSequence.Append(selectedCard.transform.DOLocalMoveY(startPos.y - pullBackDistance, pullBackDuration).SetEase(Ease.OutQuad));
                launchSequence.Append(selectedCard.transform.DOLocalMoveY(startPos.y + launchDistance, launchDuration).SetEase(Ease.InQuad));
            }

            yield return launchSequence.WaitForCompletion();
        }
        else
        {
            yield return new WaitForSeconds(pullBackDuration + launchDuration);
        }

        remainingScreens--;

        if (remainingScreens > 0)
        {
            ShowNextScreen();
        }
        else
        {
            Hide();
            GameManager.Instance.OnUpgradeChosenContinue();
        }
    }

    public void Hide()
    {
        Clear();
        gameObject.SetActive(false);
    }

    private void Clear()
    {
        foreach (var card in spawnedCards)
        {
            if (card != null)
                Destroy(card.gameObject);
        }
        spawnedCards.Clear();
    }
}