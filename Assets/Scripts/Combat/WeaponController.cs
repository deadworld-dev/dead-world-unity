using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class WeaponController : MonoBehaviour
{
    [Header("Ammo")]
    [SerializeField] private int magazineCapacity = 12;
    [SerializeField] private int reserveAmmo = 48;
    [SerializeField] private float reloadDuration = 2.0f;
    [SerializeField] private float fireCooldown = 0.22f;

    [Header("References")]
    [SerializeField] private Animator weaponAnimator;
    [SerializeField] private Camera aimCamera;
    [SerializeField] private float range = 80f;
    [SerializeField] private int damage = 35;
    [SerializeField] private LayerMask hitMask = ~0;

    [Header("Events")]
    [SerializeField] private UnityEvent<int, int> onAmmoChanged;
    [SerializeField] private UnityEvent onEmpty;
    [SerializeField] private UnityEvent onShot;

    private int magazineAmmo;
    private float nextShotTime;
    private bool isReloading;
    private float damageMultiplier = 1f;
    public void SetDamageMultiplier(float value) => damageMultiplier = Mathf.Clamp(value, .1f, 3f);
    public void AddReserveAmmo(int amount) { if (amount > 0) { reserveAmmo += amount; PublishAmmo(); } }

    public void SetAimCamera(Camera value) { if (value) aimCamera = value; }

    public int MagazineAmmo => magazineAmmo;
    public int ReserveAmmo => reserveAmmo;
    public bool IsReloading => isReloading;

    private void Awake()
    {
        magazineAmmo = magazineCapacity;
        PublishAmmo();
    }

    public void Fire()
    {
        if (isReloading || Time.time < nextShotTime) return;
        if (magazineAmmo <= 0)
        {
            onEmpty?.Invoke();
            return;
        }

        magazineAmmo--;
        nextShotTime = Time.time + fireCooldown;
        weaponAnimator?.SetTrigger("Fire");
        onShot?.Invoke();
        PublishAmmo();

        if (aimCamera && Physics.Raycast(aimCamera.transform.position,
            aimCamera.transform.forward, out RaycastHit hit, range, hitMask,
            QueryTriggerInteraction.Ignore))
        {
            ZombieHealth zombie = hit.collider.GetComponentInParent<ZombieHealth>();
            if (zombie != null)
            {
                ZombieHitZone zone = hit.collider.GetComponentInParent<ZombieHitZone>();
                zombie.TakeDamage(Mathf.RoundToInt(damage * damageMultiplier), zone, hit.point, aimCamera.transform.forward);
            }
            else
            {
                BreakableProp breakable = hit.collider.GetComponentInParent<BreakableProp>();
                if (breakable != null)
                    breakable.TakeDamage(Mathf.RoundToInt(damage * damageMultiplier), hit.point, aimCamera.transform.forward);
            }
        }
    }

    public void Reload()
    {
        if (!isReloading && magazineAmmo < magazineCapacity && reserveAmmo > 0)
            StartCoroutine(ReloadRoutine());
    }

    private IEnumerator ReloadRoutine()
    {
        isReloading = true;
        weaponAnimator?.ResetTrigger("Fire");
        weaponAnimator?.SetTrigger("Reload");

        // The Animator owns the hand, magazine and slide animation.
        yield return new WaitForSeconds(reloadDuration);

        int needed = magazineCapacity - magazineAmmo;
        int loaded = Mathf.Min(needed, reserveAmmo);
        magazineAmmo += loaded;
        reserveAmmo -= loaded;
        isReloading = false;
        PublishAmmo();
    }

    private void PublishAmmo() => onAmmoChanged?.Invoke(magazineAmmo, reserveAmmo);
}
