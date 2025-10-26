using System.Collections;
using UnityEngine;
using TMPro;

[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(MaterializeEffect))]
public class Chest : MonoBehaviour, IUseable
{
    [Header("MATERIALIZE SETTINGS")]
    [Tooltip("Set this to the colour to be used for the materialization effect")]
    [ColorUsage(false, true)] 
    [SerializeField] private Color materializeColor;

    [Tooltip("Set this to the time it will take to materialize the chest")]
    [SerializeField] private float materializeTime = 3f;

    [Header("ITEM SPAWN SETTINGS")]
    [Tooltip("Populate with ItemSpawnPoint transform")]
    [SerializeField] private Transform itemSpawnPoint;

    private int healthPercent;
    private WeaponDetailsSO weaponDetails;
    private int ammoPercent;

    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private MaterializeEffect materializeEffect;
    private TextMeshPro messageTextTMP;

    private bool isEnabled = false;
    private ChestState chestState = ChestState.closed;

    private GameObject chestItemGameObject;
    private ChestItem chestItem;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        materializeEffect = GetComponent<MaterializeEffect>();
        messageTextTMP = GetComponentInChildren<TextMeshPro>();
    }

    /// <summary>
    /// Initialize Chest and either make it visible immediately or materialize it.
    /// </summary>
    public void Initialize(bool shouldMaterialize, int healthPercent, WeaponDetailsSO weaponDetails, int ammoPercent)
    {
        this.healthPercent = healthPercent;
        this.weaponDetails = weaponDetails;
        this.ammoPercent = ammoPercent;

        if (shouldMaterialize)
            StartCoroutine(MaterializeChest());
        else
            EnableChest();
    }

    /// <summary>
    /// Materialize the chest.
    /// </summary>
    private IEnumerator MaterializeChest()
    {
        SpriteRenderer[] spriteRenderers = { spriteRenderer };

        yield return StartCoroutine(materializeEffect.MaterializeRoutine(
            GameResources.Instance.materializeShader,
            materializeColor,
            materializeTime,
            spriteRenderers,
            GameResources.Instance.litMaterial
        ));

        EnableChest();
    }

    /// <summary>
    /// Enable the chest for interaction.
    /// </summary>
    private void EnableChest()
    {
        isEnabled = true;
    }

    /// <summary>
    /// Use the chest — action depends on current chest state.
    /// </summary>
    public void UseItem()
    {
        if (!isEnabled) return;

        switch (chestState)
        {
            case ChestState.closed:
                OpenChest();
                break;
            case ChestState.healthItem:
                CollectHealthItem();
                break;
            case ChestState.ammoItem:
                CollectAmmoItem();
                break;
            case ChestState.weaponItem:
                CollectWeaponItem();
                break;
            case ChestState.empty:
            default:
                return;
        }
    }

    /// <summary>
    /// Open the chest on first use.
    /// </summary>
    private void OpenChest()
    {
        animator.SetBool(Settings.use, true);
        SoundEffectManager.Instance.PlaySoundEffect(GameResources.Instance.chestOpen);

        if (weaponDetails != null && GameManager.Instance.GetPlayer().IsWeaponHeldByPlayer(weaponDetails))
            weaponDetails = null;

        UpdateChestState();
    }

    /// <summary>
    /// Update the chest state and spawn appropriate items.
    /// </summary>
    private void UpdateChestState()
    {
        if (healthPercent != 0)
        {
            chestState = ChestState.healthItem;
            InstantiateHealthItem();
        }
        else if (ammoPercent != 0)
        {
            chestState = ChestState.ammoItem;
            InstantiateAmmoItem();
        }
        else if (weaponDetails != null)
        {
            chestState = ChestState.weaponItem;
            InstantiateWeaponItem();
        }
        else
        {
            chestState = ChestState.empty;
        }
    }

    /// <summary>
    /// Instantiate a chest item base object.
    /// </summary>
    private void InstantiateItem()
    {
        chestItemGameObject = Instantiate(GameResources.Instance.chestItemPrefab, transform);
        chestItem = chestItemGameObject.GetComponent<ChestItem>();
    }

    /// <summary>
    /// Instantiate a health item.
    /// </summary>
    private void InstantiateHealthItem()
    {
        InstantiateItem();
        chestItem.Initialize(
            GameResources.Instance.heartIcon,
            $"{healthPercent}%",
            itemSpawnPoint.position,
            materializeColor
        );
    }

    /// <summary>
    /// Collect the health item and add it to the player.
    /// </summary>
    private void CollectHealthItem()
    {
        if (chestItem == null || !chestItem.isItemMaterialized) return;

        GameManager.Instance.GetPlayer().health.AddHealth(healthPercent);
        SoundEffectManager.Instance.PlaySoundEffect(GameResources.Instance.healthPickup);

        healthPercent = 0;
        Destroy(chestItemGameObject);
        UpdateChestState();
    }

    /// <summary>
    /// Instantiate an ammo item.
    /// </summary>
    private void InstantiateAmmoItem()
    {
        InstantiateItem();
        chestItem.Initialize(
            GameResources.Instance.bulletIcon,
            $"{ammoPercent}%",
            itemSpawnPoint.position,
            materializeColor
        );
    }

    /// <summary>
    /// Collect ammo and add it to player's weapon.
    /// </summary>
    private void CollectAmmoItem()
    {
        if (chestItem == null || !chestItem.isItemMaterialized) return;

        Player player = GameManager.Instance.GetPlayer();
        player.reloadWeaponEvent.CallReloadWeaponEvent(
            player.activeWeapon.GetCurrentWeapon(),
            ammoPercent
        );

        SoundEffectManager.Instance.PlaySoundEffect(GameResources.Instance.ammoPickup);

        ammoPercent = 0;
        Destroy(chestItemGameObject);
        UpdateChestState();
    }

    /// <summary>
    /// Instantiate a weapon item.
    /// </summary>
    private void InstantiateWeaponItem()
    {
        InstantiateItem();
        chestItem.Initialize(
            weaponDetails.weaponSprite,
            weaponDetails.weaponName,
            itemSpawnPoint.position,
            materializeColor
        );
    }

    /// <summary>
    /// Collect weapon and add to player's inventory.
    /// </summary>
    private void CollectWeaponItem()
    {
        if (chestItem == null || !chestItem.isItemMaterialized) return;

        Player player = GameManager.Instance.GetPlayer();

        if (!player.IsWeaponHeldByPlayer(weaponDetails))
        {
            player.AddWeaponToPlayer(weaponDetails);
            SoundEffectManager.Instance.PlaySoundEffect(GameResources.Instance.weaponPickup);
        }
        else
        {
            StartCoroutine(DisplayMessage("WEAPON\nALREADY\nEQUIPPED", 5f));
        }

        weaponDetails = null;
        Destroy(chestItemGameObject);
        UpdateChestState();
    }

    /// <summary>
    /// Display a temporary message above the chest.
    /// </summary>
    private IEnumerator DisplayMessage(string messageText, float messageDisplayTime)
    {
        messageTextTMP.text = messageText;
        yield return new WaitForSeconds(messageDisplayTime);
        messageTextTMP.text = "";
    }
}
