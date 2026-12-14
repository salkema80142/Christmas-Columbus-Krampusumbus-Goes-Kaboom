using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class WeaponArmAnimator : MonoBehaviour
{
    [Header("Arm Image")]
    public Image armsImage;

    [Header("Arm Sprites")]
    public Sprite idleHand;
    public Sprite presentHand;
    public Sprite candyCaneHand;

    [Header("Screen Positions")]
    [Tooltip("Position for the present, relative to the bottom-center anchor.")]
    public Vector2 presentPosition = new Vector2(-300f, -100f);
    [Tooltip("Position for the candy cane launcher, relative to the bottom-center anchor.")]
    public Vector2 candyCanePosition = new Vector2(300f, -100f);
    [Tooltip("Position used for the empty/idle hands.")]
    public Vector2 idlePosition = new Vector2(0f, -100f);

    [Header("Transition")]
    public float transitionDuration = 0.2f;
    public float dropDistance = 300f;

    private RectTransform armsRect;
    private Coroutine transition;

    void Awake()
    {
        if (armsImage == null)
            armsImage = GetComponent<Image>();

        if (armsImage == null)
        {
            Debug.LogError("WeaponArmAnimator needs an Image reference.");
            enabled = false;
            return;
        }

        armsRect = armsImage.GetComponent<RectTransform>();
        armsRect.anchoredPosition = idlePosition;
    }

    public void EquipIdle()
    {
        SwitchArms(idleHand, idlePosition);
    }

    public void EquipPresent()
    {
        SwitchArms(presentHand, presentPosition);
    }

    public void EquipCandyCane()
    {
        SwitchArms(candyCaneHand, candyCanePosition);
    }

    void SwitchArms(Sprite newSprite, Vector2 newPosition)
    {
        if (newSprite == null)
        {
            Debug.LogWarning("A sprite for the selected weapon is not assigned.");
            return;
        }

        if (transition != null)
            StopCoroutine(transition);

        transition = StartCoroutine(ChangeArms(newSprite, newPosition));
    }

    IEnumerator ChangeArms(Sprite newSprite, Vector2 newPosition)
    {
        Vector2 startingPosition = armsRect.anchoredPosition;
        Vector2 loweredPosition = startingPosition - new Vector2(0f, dropDistance);
        float duration = Mathf.Max(0.01f, transitionDuration);
        float elapsed = 0f;

        // Lower the currently equipped arms out of view.
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            t = t * t * (3f - 2f * t);
            armsRect.anchoredPosition = Vector2.Lerp(startingPosition, loweredPosition, t);
            yield return null;
        }

        armsRect.anchoredPosition = loweredPosition;
        armsImage.sprite = newSprite;

        // Move horizontally to the new weapon's side while the arms are lowered.
        Vector2 raisedStartPosition = new Vector2(newPosition.x, loweredPosition.y);
        armsRect.anchoredPosition = raisedStartPosition;

        // Raise the newly equipped arms into their assigned position.
        elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            t = t * t * (3f - 2f * t);
            armsRect.anchoredPosition = Vector2.Lerp(raisedStartPosition, newPosition, t);
            yield return null;
        }

        armsRect.anchoredPosition = newPosition;
        transition = null;
    }
}
