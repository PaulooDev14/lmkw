using Assets.Game.Events;
using Core.Events;
using System;
using System.Collections;
using UnityEngine;

public class CinemathicBarsController : MonoBehaviour
{
    [Header("Ui references")]
    [SerializeField] private RectTransform topBar;
    [SerializeField] private RectTransform bottomBar;

    [Header("Standard Settings")]
    [SerializeField] private float standardHeight = 120f;
    [SerializeField] private float standardDuration = 0.3f;

    private Coroutine _currentAnim;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    private void OnEnable()
    {
        EventBus<CinemathicBarsEvent>.Subscribe(OnCinemathicBarsEvent);
    }

    private void OnDisable()
    {
        EventBus<CinemathicBarsEvent>.Unsubscribe(OnCinemathicBarsEvent);
    }

    private void OnCinemathicBarsEvent(CinemathicBarsEvent e)
    {
        float duration = e.CustomDuration >= 0f ? e.CustomDuration : standardDuration;
        float targetHeight = e.Activate
            ? (e.CustomHeight >= 0f ? e.CustomHeight : standardHeight)
            : 0f;

        if(_currentAnim != null)
        {
            StopCoroutine(_currentAnim);
        }

        StartCoroutine(AnimateBars(e.CustomHeight, e.CustomDuration));
    }

    private IEnumerator AnimateBars(float targetHeight, float duration)
    {
        float initialHeight = topBar.sizeDelta.y;
        float time = 0f;

        while(time < duration)
        {
            time += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, time / duration);
            float easeOut = 1f - Mathf.Pow(1f - t, 3f);
            float currentHeight = Mathf.Lerp(initialHeight, targetHeight, easeOut);

            AplicateHeight(currentHeight);
            yield return null;
        }

        AplicateHeight(targetHeight);
        _currentAnim = null;
    }


    private void AplicateHeight(float height)
    {
        topBar.sizeDelta = new Vector2(topBar.sizeDelta.x, height);
        bottomBar.sizeDelta = new Vector2(bottomBar.sizeDelta.x, height);
    }
}
