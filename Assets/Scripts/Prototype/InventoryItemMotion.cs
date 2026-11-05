using UnityEngine;
using UnityEngine.UI;

namespace MallowSpellpack
{
    // 그림만 움직여 드래그 판정/격자/효과 좌표는 고정한다.
    public sealed class InventoryItemMotion : MonoBehaviour
    {
        private RectTransform imageRect;
        private Image image;
        private Sprite restingSprite, waitingSprite, openSprite;
        private Vector2 home;
        private float phase, requestStarted;
        private bool requestingFood;
        private bool animateIdle;
        private float rejectedUntil;
        public void RejectPlacement() => rejectedUntil = Time.unscaledTime + .55f;

        public void Initialize(Image icon, bool pet, int seed, string petIcon = "slime", bool idleMotion = true)
        {
            imageRect = icon.rectTransform;
            image = icon;
            restingSprite = icon.sprite;
            home = imageRect.anchoredPosition;
            phase = seed * 1.71f;
            animateIdle = idleMotion;
            if (!pet)
                return;
            waitingSprite = PrototypeIcons.Get(petIcon + "_waiting");
            openSprite = PrototypeIcons.Get(petIcon + "_open_mouth");
        }

        public void SetFoodRequest(bool value)
        {
            bool next = value && openSprite != null;
            if (next && !requestingFood)
                requestStarted = Time.unscaledTime;
            requestingFood = next;
            if (image != null)
                image.sprite = requestingFood ? waitingSprite ?? openSprite : restingSprite;
        }

        private void Update()
        {
            if (imageRect == null)
                return;
            float wave = Mathf.Sin(Time.unscaledTime * 2 + phase);
            imageRect.localScale = Vector3.one * (animateIdle ? 1 + .012f * wave : 1);
            imageRect.localRotation = Quaternion.Euler(0, 0, (animateIdle ? wave * .8f : 0) + (Time.unscaledTime < rejectedUntil ? Mathf.Sin((rejectedUntil - Time.unscaledTime) * 38) * 14 : 0));
            imageRect.anchoredPosition = home + Vector2.up * (requestingFood
                ? 2 + Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5 + phase)) * 2 : animateIdle ? wave * .7f : 0);
            if (requestingFood)
            {
                float elapsed = Time.unscaledTime - requestStarted;
                // 원래 입을 포함한 표정 전체를 교체해 입이 두 개로 겹치지 않게 한다.
                image.sprite = elapsed < .12f || Mathf.Repeat(elapsed, .7f) < .16f
                    ? waitingSprite ?? openSprite : openSprite;
            }
        }

        private void OnDisable()
        {
            SetFoodRequest(false);
            if (imageRect == null)
                return;
            imageRect.localScale = Vector3.one;
            imageRect.localRotation = Quaternion.identity;
            imageRect.anchoredPosition = home;
        }
    }
}
