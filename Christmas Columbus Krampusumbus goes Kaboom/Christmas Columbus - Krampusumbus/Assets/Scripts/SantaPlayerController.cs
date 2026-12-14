
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;

[RequireComponent(typeof(CharacterController))]
public class SantaPlayerController : MonoBehaviour
{
    [Header("Player")]
    [FormerlySerializedAs("moveSpeead")]
    public float moveSpeed = 6f;
    public float sprintSpeed = 9f;
    public float jumpForce = 7f;
    public float gravity = -20f;

    [Header("Camera")]
    public Transform playerCamera;
    public float mouseSensitivity = 0.15f;
    public float walkBobAmount = 0.035f;
    public float sprintBobAmount = 0.065f;
    public float walkBobSpeed = 9f;
    public float sprintBobSpeed = 14f;

    [Header("Equipment")]
    public GameObject presentInHand;
    public GameObject candyCaneLauncher;
    public Transform throwPoint;
    public GameObject presentPrefab;
    public GameObject candyProjectilePrefab;
    public WeaponArmAnimator weaponArmAnimator;

    [Header("Weapon Icons")]
    public Sprite presentIcon;
    public Sprite candyCaneIcon;

    [Header("Weapon Settings")]
    public float presentThrowForce = 8f;
    public float candyCaneForce = 35f;
    [Tooltip("Multiplies the imported Candy Cane prefab size when it is fired.")]
    public float candyProjectileScaleMultiplier = 20f;
    [Tooltip("How far in front of the Throw Point the cane appears.")]
    public float candyProjectileSpawnDistance = 1.2f;
    [Tooltip("Seconds before a fired candy cane is automatically removed.")]
    public float candyProjectileLifetime = 5f;
    public int candyAmmo = 30;
    public float fireRate = 0.3f;

    [Header("Player Stats")]
    public float maxHealth = 100f;
    public float maxShield = 100f;
    public float currentHealth = 100f;
    public float currentShield = 100f;

    private CharacterController controller;
    private Vector3 velocity;
    private float cameraRotation;
    private Vector3 cameraStartPosition;
    private Vector3 cameraBobVelocity;
    private Vector3 currentMoveDirection;
    private bool isSprinting;
    private int equippedItem;
    private float nextFireTime;
    private bool paused;

    private Canvas hudCanvas;
    private Image[] slotOutlines = new Image[3];
    private Image[] slotBackgrounds = new Image[3];
    private Image[] weaponImages = new Image[3];
    private Text[] slotLabels = new Text[3];

    private Image healthFill;
    private Image shieldFill;
    private Text healthText;
    private Text shieldText;
    private Text ammoText;
    private GameObject pausePanel;

    private Font hudFont;

    private readonly Color dark =
        new Color(0.025f, 0.035f, 0.05f, 0.94f);

    private readonly Color gold =
        new Color(1f, 0.76f, 0.24f);

    private readonly Color red =
        new Color(0.65f, 0.08f, 0.10f);

    private readonly Color green =
        new Color(0.12f, 0.42f, 0.24f);

    private readonly Color healthGreen =
        new Color(0.18f, 0.82f, 0.36f);

    private readonly Color shieldBlue =
        new Color(0.18f, 0.58f, 1f);

    void Start()
    {
        controller = GetComponent<CharacterController>();

        if (playerCamera == null)
        {
            Camera cam = GetComponentInChildren<Camera>();

            if (cam != null)
                playerCamera = cam.transform;
        }

        if (playerCamera == null)
            Debug.LogError("Main Camera is missing!");
        else
            cameraStartPosition = playerCamera.localPosition;

        currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);
        currentShield = Mathf.Clamp(currentShield, 0, maxShield);

        // Unity 6 built-in legacy font
        hudFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        if (hudFont == null)
        {
            Debug.LogError("HUD font could not be loaded. Check Unity's built-in font resources.");
            return;
        }

        CreateEventSystem();
        BuildHUD();

        EquipItem(0);
        UpdateHUD();

        LockCursor();
    }

    void Update()
    {
        if (Keyboard.current == null)
            return;

        if (Keyboard.current.escapeKey.wasPressedThisFrame)
            TogglePause();

        if (paused)
            return;

        MovePlayer();
        CameraBob();
        LookAround();
        SwitchEquipment();
        UseEquipment();
    }

    void MovePlayer()
    {
        float horizontal = 0f;
        float vertical = 0f;

        if (Keyboard.current.aKey.isPressed) horizontal = -1f;
        if (Keyboard.current.dKey.isPressed) horizontal = 1f;
        if (Keyboard.current.wKey.isPressed) vertical = 1f;
        if (Keyboard.current.sKey.isPressed) vertical = -1f;

        Vector3 move =
            transform.right * horizontal +
            transform.forward * vertical;

        move.Normalize();

        isSprinting = Keyboard.current.leftShiftKey.isPressed;
        float speed = isSprinting ? sprintSpeed : moveSpeed;
        currentMoveDirection = move;

        controller.Move(move * speed * Time.deltaTime);

        if (controller.isGrounded && velocity.y < 0f)
            velocity.y = -2f;

        if (controller.isGrounded &&
            Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            velocity.y = jumpForce;
        }

        velocity.y += gravity * Time.deltaTime;
        controller.Move(velocity * Time.deltaTime);
    }

    void CameraBob()
    {
        if (playerCamera == null || controller == null)
            return;

        bool isMoving = currentMoveDirection.sqrMagnitude > 0.01f;
        float bobAmount = isSprinting ? sprintBobAmount : walkBobAmount;
        float bobSpeed = isSprinting ? sprintBobSpeed : walkBobSpeed;

        float targetX = cameraStartPosition.x;
        float targetY = cameraStartPosition.y;

        if (isMoving && controller.isGrounded)
        {
            targetY += Mathf.Sin(Time.time * bobSpeed) * bobAmount;
            targetX += Mathf.Cos(Time.time * bobSpeed * 0.5f) * bobAmount * 0.5f;
        }

        Vector3 targetPosition = new Vector3(
            targetX,
            targetY,
            cameraStartPosition.z
        );

        playerCamera.localPosition = Vector3.SmoothDamp(
            playerCamera.localPosition,
            targetPosition,
            ref cameraBobVelocity,
            0.08f
        );
    }

    void LookAround()
    {
        if (Mouse.current == null || playerCamera == null)
            return;

        Vector2 mouseInput = Mouse.current.delta.ReadValue();

        transform.Rotate(
            Vector3.up * mouseInput.x * mouseSensitivity
        );

        cameraRotation -= mouseInput.y * mouseSensitivity;
        cameraRotation = Mathf.Clamp(cameraRotation, -85f, 85f);

        playerCamera.localRotation =
            Quaternion.Euler(cameraRotation, 0f, 0f);
    }

    void SwitchEquipment()
    {
        if (Mouse.current != null)
        {
            float scroll = Mouse.current.scroll.ReadValue().y;

            if (scroll > 0f) EquipItem(equippedItem - 1);
            if (scroll < 0f) EquipItem(equippedItem + 1);
        }

        // 1 = empty hands, 2 = present, 3 = candy cane projectile.
        if (Keyboard.current.digit1Key.wasPressedThisFrame)
            EquipItem(0);

        if (Keyboard.current.digit2Key.wasPressedThisFrame)
            EquipItem(1);

        if (Keyboard.current.digit3Key.wasPressedThisFrame)
            EquipItem(2);
    }

    void EquipItem(int item)
    {
        equippedItem = Mathf.Clamp(item, 0, 2);

        if (presentInHand != null)
            presentInHand.SetActive(equippedItem == 1);

        if (candyCaneLauncher != null)
            candyCaneLauncher.SetActive(equippedItem == 2);

        // Smoothly switch the first-person arms image with the equipped item.
        if (weaponArmAnimator != null)
        {
            if (equippedItem == 0)
                weaponArmAnimator.EquipIdle();
            else if (equippedItem == 1)
                weaponArmAnimator.EquipPresent();
            else
                weaponArmAnimator.EquipCandyCane();
        }

        UpdateHUD();
    }

    void UseEquipment()
    {
        if (Mouse.current == null ||
            !Mouse.current.leftButton.wasPressedThisFrame)
            return;

        if (equippedItem == 1)
            ThrowPresent();

        if (equippedItem == 2)
            FireCandyCane();
    }

    void ThrowPresent()
    {
        if (presentPrefab == null || throwPoint == null)
        {
            Debug.LogWarning("Present Prefab or Throw Point is missing!");
            return;
        }

        GameObject present = Instantiate(
            presentPrefab,
            throwPoint.position,
            throwPoint.rotation
        );

        Rigidbody rb = present.GetComponent<Rigidbody>();

        if (rb == null)
        {
            Debug.LogError("Present prefab needs a Rigidbody!");
            Destroy(present);
            return;
        }

        // Prevent the present from colliding with Santa immediately after spawning.
        CharacterController playerCollider =
            GetComponent<CharacterController>();

        Collider[] presentColliders =
            present.GetComponentsInChildren<Collider>();

        if (playerCollider != null)
        {
            foreach (Collider col in presentColliders)
            {
                Physics.IgnoreCollision(col, playerCollider);
            }
        }

        // Launch the present forward with a controlled amount of force.
        rb.AddForce(
            throwPoint.forward * presentThrowForce,
            ForceMode.Impulse
        );

        // Add a small amount of spin.
        rb.AddTorque(Random.insideUnitSphere * 2f);
    }

    void FireCandyCane()
    {
        if (Time.time < nextFireTime || candyAmmo <= 0)
            return;

        if (candyProjectilePrefab == null)
        {
            Debug.LogError("Candy Projectile Prefab is missing! Assign the 3D Candy Cane prefab in the Inspector.");
            return;
        }

        if (throwPoint == null)
        {
            Debug.LogError("Throw Point is missing! Assign the same Throw Point used by the present.");
            return;
        }

        Vector3 spawnPosition = throwPoint.position +
                                throwPoint.forward * candyProjectileSpawnDistance;

        GameObject projectile = Instantiate(
            candyProjectilePrefab,
            spawnPosition,
            throwPoint.rotation
        );

        projectile.name = "Candy Cane Projectile";
        projectile.SetActive(true);

        // Enlarge the entire prefab hierarchy so even a tiny imported model is visible.
        projectile.transform.localScale *= Mathf.Max(0.01f, candyProjectileScaleMultiplier);

        // Make sure the model and all of its child meshes are visible.
        Renderer[] modelRenderers = projectile.GetComponentsInChildren<Renderer>(true);
        foreach (Renderer modelRenderer in modelRenderers)
        {
            modelRenderer.gameObject.SetActive(true);
            modelRenderer.enabled = true;
        }

        if (modelRenderers.Length == 0)
            Debug.LogWarning("The Candy Cane prefab has no Renderer. Check that its 3D model/mesh is inside the prefab.");

        Rigidbody rb = projectile.GetComponent<Rigidbody>();
        if (rb == null)
            rb = projectile.GetComponentInChildren<Rigidbody>();

        if (rb == null)
        {
            Debug.LogError("Candy Cane projectile needs a Rigidbody on its root or a child object!");
            Destroy(projectile);
            return;
        }

        // Non-convex MeshColliders cannot be used on moving rigidbodies.
        MeshCollider[] meshColliders = projectile.GetComponentsInChildren<MeshCollider>(true);
        foreach (MeshCollider meshCollider in meshColliders)
        {
            if (meshCollider != null && !meshCollider.convex)
                meshCollider.convex = true;
        }

        // Prevent the projectile from immediately hitting Santa.
        Collider[] projectileColliders = projectile.GetComponentsInChildren<Collider>(true);
        if (controller != null)
        {
            foreach (Collider projectileCollider in projectileColliders)
            {
                if (projectileCollider != null)
                    Physics.IgnoreCollision(projectileCollider, controller, true);
            }
        }

        rb.isKinematic = false;
        // Keep the candy cane on a straight, level flight path instead of letting gravity pull it down.
        rb.useGravity = false;
        rb.linearVelocity = throwPoint.forward.normalized * candyCaneForce;
        rb.angularVelocity = Vector3.zero;
        rb.constraints |= RigidbodyConstraints.FreezeRotation;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        // Clean up the fired cane after a few seconds so the scene does not fill up.
        Destroy(projectile, Mathf.Max(0.1f, candyProjectileLifetime));

        nextFireTime = Time.time + fireRate;
        candyAmmo--;

        Debug.Log("Candy Cane fired. Model renderers found: " + modelRenderers.Length +
                  ". Projectile scale: " + projectile.transform.localScale);
        UpdateHUD();
    }

    // ---------------- HUD ----------------

    void BuildHUD()
    {
        GameObject canvasObject = new GameObject("Christmas HUD");

        hudCanvas = canvasObject.AddComponent<Canvas>();
        hudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        hudCanvas.sortingOrder = 100;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasObject.AddComponent<GraphicRaycaster>();

        BuildInventory();
        BuildStats();
        BuildPauseMenu();
    }

    void BuildInventory()
    {
        for (int i = 0; i < 3; i++)
        {
            GameObject slot = CreateUI(
                "Inventory Slot " + (i + 1),
                hudCanvas.transform
            );

            RectTransform rect = slot.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(1f, 0f);
            rect.sizeDelta = new Vector2(88f, 88f);
            rect.anchoredPosition = new Vector2(-28f - i * 95f, 28f);

            Image background = slot.AddComponent<Image>();
            background.color = dark;
            slotBackgrounds[i] = background;

            GameObject outlineObject = CreateUI(
                "Selection Border", slot.transform
            );

            RectTransform outlineRect =
                outlineObject.GetComponent<RectTransform>();

            Stretch(outlineRect);

            Image outline = outlineObject.AddComponent<Image>();
            outline.color = gold;
            slotOutlines[i] = outline;

            GameObject iconObject = CreateUI(
                "Weapon Icon", slot.transform
            );

            RectTransform iconRect =
                iconObject.GetComponent<RectTransform>();

            iconRect.anchorMin = new Vector2(0.1f, 0.27f);
            iconRect.anchorMax = new Vector2(0.9f, 0.83f);
            iconRect.offsetMin = Vector2.zero;
            iconRect.offsetMax = Vector2.zero;

            Image iconImage = iconObject.AddComponent<Image>();
            iconImage.preserveAspect = true;
            iconImage.raycastTarget = false;
            weaponImages[i] = iconImage;

            GameObject labelObject = CreateText(
                i == 0 ? "EMPTY HANDS" :
                i == 1 ? "PRESENT" : "CANDY CANE",
                slot.transform, 10,
                TextAnchor.MiddleCenter, Color.white
            );

            RectTransform labelRect =
                labelObject.GetComponent<RectTransform>();

            labelRect.anchorMin = new Vector2(0f, 0f);
            labelRect.anchorMax = new Vector2(1f, 0.28f);
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;

            slotLabels[i] = labelObject.GetComponent<Text>();

            GameObject numberObject = CreateText(
                (i + 1).ToString(),
                slot.transform, 14,
                TextAnchor.UpperLeft, Color.white
            );

            RectTransform numberRect =
                numberObject.GetComponent<RectTransform>();

            numberRect.anchorMin = new Vector2(0f, 1f);
            numberRect.anchorMax = new Vector2(0f, 1f);
            numberRect.pivot = new Vector2(0f, 1f);
            numberRect.anchoredPosition = new Vector2(6f, -4f);
            numberRect.sizeDelta = new Vector2(22f, 20f);

            if (i == 0)
                CreateFallbackIcon(slot.transform, "HANDS");

            if (i == 1)
                CreateFallbackIcon(slot.transform, "GIFT");

            if (i == 2)
                CreateFallbackIcon(slot.transform, "CANE");
        }

        GameObject ammoObject = CreateText(
            "", hudCanvas.transform, 20,
            TextAnchor.MiddleRight, Color.white
        );

        RectTransform ammoRect =
            ammoObject.GetComponent<RectTransform>();

        ammoRect.anchorMin = new Vector2(1f, 0f);
        ammoRect.anchorMax = new Vector2(1f, 0f);
        ammoRect.pivot = new Vector2(1f, 0f);
        ammoRect.anchoredPosition = new Vector2(-28f, 125f);
        ammoRect.sizeDelta = new Vector2(350f, 30f);

        ammoText = ammoObject.GetComponent<Text>();
    }

    void CreateFallbackIcon(Transform parent, string label)
    {
        GameObject obj = CreateText(
            label, parent, 17,
            TextAnchor.MiddleCenter, gold
        );

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.1f, 0.27f);
        rect.anchorMax = new Vector2(0.9f, 0.83f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    void BuildStats()
    {
        CreateStatBar(
            "HEALTH", new Vector2(30f, 48f),
            healthGreen, out healthFill, out healthText
        );

        CreateStatBar(
            "SHIELD", new Vector2(30f, 88f),
            shieldBlue, out shieldFill, out shieldText
        );
    }

    void CreateStatBar(
        string label,
        Vector2 position,
        Color fillColor,
        out Image fillImage,
        out Text valueText)
    {
        GameObject panel = CreateUI(
            label + " Bar", hudCanvas.transform
        );

        RectTransform panelRect =
            panel.GetComponent<RectTransform>();

        panelRect.anchorMin = new Vector2(0f, 0f);
        panelRect.anchorMax = new Vector2(0f, 0f);
        panelRect.pivot = new Vector2(0f, 0f);
        panelRect.anchoredPosition = position;
        panelRect.sizeDelta = new Vector2(290f, 28f);

        Image background = panel.AddComponent<Image>();
        background.color = dark;

        GameObject fill = CreateUI(
            label + " Fill", panel.transform
        );

        RectTransform fillRect =
            fill.GetComponent<RectTransform>();

        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = new Vector2(3f, 3f);
        fillRect.offsetMax = new Vector2(-3f, -3f);

        fillImage = fill.AddComponent<Image>();
        fillImage.color = fillColor;
        fillImage.type = Image.Type.Filled;
        fillImage.fillMethod = Image.FillMethod.Horizontal;
        fillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
        fillImage.fillAmount = 1f;

        GameObject textObject = CreateText(
            label + " 100", panel.transform,
            14, TextAnchor.MiddleCenter, Color.white
        );

        Stretch(textObject.GetComponent<RectTransform>());

        valueText = textObject.GetComponent<Text>();
        valueText.fontStyle = FontStyle.Bold;
    }

    void UpdateHUD()
    {
        if (hudCanvas == null || slotOutlines[0] == null)
            return;

        for (int i = 0; i < 3; i++)
        {
            slotOutlines[i].enabled = i == equippedItem;

            slotBackgrounds[i].color =
                i == equippedItem
                ? new Color(0.13f, 0.11f, 0.07f, 0.98f)
                : dark;
        }

        // Slot 1 is empty hands and intentionally has no weapon icon.
        weaponImages[0].sprite = null;
        weaponImages[0].enabled = false;

        weaponImages[1].sprite = presentIcon;
        weaponImages[1].enabled = presentIcon != null;

        weaponImages[2].sprite = candyCaneIcon;
        weaponImages[2].enabled = candyCaneIcon != null;

        if (ammoText != null)
        {
            ammoText.text = equippedItem == 2
                ? "CANDY CANE AMMO: " + candyAmmo
                : equippedItem == 1 ? "PRESENT" : "EMPTY HANDS";
        }

        if (healthFill != null)
        {
            healthFill.fillAmount = maxHealth > 0f
                ? currentHealth / maxHealth : 0f;

            healthText.text =
                "HEALTH   " + Mathf.CeilToInt(currentHealth);
        }

        if (shieldFill != null)
        {
            shieldFill.fillAmount = maxShield > 0f
                ? currentShield / maxShield : 0f;

            shieldText.text =
                "SHIELD   " + Mathf.CeilToInt(currentShield);
        }
    }

    // ---------------- PAUSE MENU ----------------

    void BuildPauseMenu()
    {
        pausePanel = CreateUI(
            "Pause Menu", hudCanvas.transform
        );

        RectTransform panelRect =
            pausePanel.GetComponent<RectTransform>();

        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(420f, 340f);
        panelRect.anchoredPosition = Vector2.zero;

        Image panelImage = pausePanel.AddComponent<Image>();
        panelImage.color = new Color(0.025f, 0.035f, 0.05f, 0.97f);

        CreateText(
            "GAME PAUSED", pausePanel.transform,
            32, TextAnchor.MiddleCenter, gold,
            new Vector2(0f, 115f), new Vector2(380f, 55f)
        );

        CreatePauseButton(
            "RESUME", new Vector2(0f, 40f),
            green, TogglePause
        );

        CreatePauseButton(
            "SETTINGS", new Vector2(0f, -30f),
            dark, () => Debug.Log("Settings coming soon!")
        );

        CreatePauseButton(
            "LEAVE GAME", new Vector2(0f, -100f),
            red, () => Debug.Log("Return to main menu")
        );

        pausePanel.SetActive(false);
    }

    void CreatePauseButton(
        string label,
        Vector2 position,
        Color color,
        UnityEngine.Events.UnityAction action)
    {
        GameObject buttonObject = CreateUI(
            label + " Button", pausePanel.transform
        );

        RectTransform rect =
            buttonObject.GetComponent<RectTransform>();

        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(280f, 52f);
        rect.anchoredPosition = position;

        Image image = buttonObject.AddComponent<Image>();
        image.color = color;

        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(action);

        GameObject textObject = CreateText(
            label, buttonObject.transform,
            18, TextAnchor.MiddleCenter, Color.white
        );

        Stretch(textObject.GetComponent<RectTransform>());
    }

    // ---------------- UI HELPERS ----------------

    GameObject CreateUI(string objectName, Transform parent)
    {
        GameObject obj = new GameObject(
            objectName, typeof(RectTransform)
        );

        obj.transform.SetParent(parent, false);
        return obj;
    }

    GameObject CreateText(
        string content,
        Transform parent,
        int size,
        TextAnchor alignment,
        Color color,
        Vector2? position = null,
        Vector2? dimensions = null)
    {
        GameObject obj = CreateUI("Text", parent);

        Text text = obj.AddComponent<Text>();
        text.text = content;
        text.font = hudFont;
        text.fontSize = size;
        text.alignment = alignment;
        text.color = color;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;

        RectTransform rect =
            obj.GetComponent<RectTransform>();

        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = dimensions ?? new Vector2(200f, 35f);
        rect.anchoredPosition = position ?? Vector2.zero;

        return obj;
    }

    void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    void CreateEventSystem()
    {
        if (FindAnyObjectByType<EventSystem>() != null)
            return;

        GameObject eventObject = new GameObject("EventSystem");
        eventObject.AddComponent<EventSystem>();
        eventObject.AddComponent<InputSystemUIInputModule>();
    }

    // ---------------- PAUSE AND CURSOR ----------------

    void LockCursor()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void TogglePause()
    {
        paused = !paused;
        Time.timeScale = paused ? 0f : 1f;

        if (pausePanel != null)
            pausePanel.SetActive(paused);

        if (paused)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else
        {
            LockCursor();
        }
    }

    void LateUpdate()
    {
        if (!paused)
            UpdateHUD();
    }

    void OnDisable()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
