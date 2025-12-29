using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Pistol : MonoBehaviour
{
    public int maxAmmoInMag = 10;          // Maximum ammo in magazine
    public int maxAmmoInStorage = 30;      // Maximum ammo in reserve
    public float shootCooldown = 0.5f;     // Time between shots
    public float reloadCooldown = 0.5f;    // Time to reload
    private float switchCooldown = 0.5f;   // For weapon switching (if used)
    public float shootRange = 100f;        // Raycast distance

    public ParticleSystem impactEffect;    // Bullet impact effect

    public int currentAmmoInMag;           // Current ammo in mag
    public int currentAmmoInStorage;       // Current ammo in reserve
    public int damager = 20;               // Damage per shot

    public bool canShoot = true;
    public bool canSwitch = true;
    private bool isReloading = false;
    private float shootTimer = 0f;

    public Transform cartridgeEjectionPoint;
    public GameObject cartridgePrefab;
    public float cartridgeEjectionForce = 5f;

    public Animator gun;
    public ParticleSystem muzzleFlash;
    public GameObject muzzleFlashLight;
    public AudioSource shoot;

    void Start()
    {
        currentAmmoInMag = maxAmmoInMag;
        currentAmmoInStorage = maxAmmoInStorage;
        canSwitch = true;
        if (muzzleFlashLight != null)
            muzzleFlashLight.SetActive(false);
    }

    void Update()
    {
        // Clamp ammo values
        currentAmmoInMag = Mathf.Clamp(currentAmmoInMag, 0, maxAmmoInMag);
        currentAmmoInStorage = Mathf.Clamp(currentAmmoInStorage, 0, maxAmmoInStorage);

        // Shooting
        if (Input.GetButtonDown("Fire1") && canShoot && !isReloading)
        {
            switchCooldown = shootCooldown;
            Debug.Log("FIRE1 PRESSED");
            Shoot();
        }

        // Reload
        if (Input.GetKeyDown(KeyCode.R))
        {
            switchCooldown = reloadCooldown;
            Reload();
        }

        // Cooldown timer
        if (shootTimer > 0f)
            shootTimer -= Time.deltaTime;
    }

    void Shoot()
    {
        // Check ammo and cooldown
        if (currentAmmoInMag <= 0 || shootTimer > 0f)
        {
            Debug.Log("Cannot shoot (no ammo or cooldown).");
            return;
        }

        canSwitch = false;

        // Visuals & sound
        if (shoot != null) shoot.Play();
        if (muzzleFlash != null) muzzleFlash.Play();
        if (muzzleFlashLight != null) muzzleFlashLight.SetActive(true);
        if (gun != null) gun.SetBool("shoot", true);

        // ---------- RAYCAST ----------
        Camera cam = Camera.main;
        if (cam == null)
        {
            Debug.LogError("No MainCamera found for pistol!");
        }
        else
        {
            RaycastHit hit;
            if (Physics.Raycast(cam.transform.position,
                                cam.transform.forward,
                                out hit,
                                shootRange))
            {
                Debug.Log("HIT: " + hit.collider.name);

                // إذا أصاب العدو
                if (hit.collider.CompareTag("Enemy"))
                {
                    // Damage
                    EnemyHealth enemyHealth = hit.collider.GetComponentInParent<EnemyHealth>();
                    if (enemyHealth != null)
                    {
                        Debug.Log("DAMAGE!");
                        enemyHealth.TakeDamage(damager);
                    }

                    // تنبيه الذكاء الاصطناعي للعدو
                    EnemyController enemyAI = hit.collider.GetComponentInParent<EnemyController>();
                    if (enemyAI != null)
                    {
                        enemyAI.OnShotHeard(transform.position);
                    }
                }

                // تأثير الاصطدام
                if (impactEffect != null)
                    Instantiate(impactEffect, hit.point, Quaternion.LookRotation(hit.normal));
            }
            else
            {
                Debug.Log("NO HIT");
            }
        }
        // ---------- END RAYCAST ----------

        // Spawn cartridge
        if (cartridgePrefab != null && cartridgeEjectionPoint != null)
        {
            GameObject cartridge = Instantiate(cartridgePrefab,
                                               cartridgeEjectionPoint.position,
                                               cartridgeEjectionPoint.rotation);
            Rigidbody rb = cartridge.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.AddForce(cartridgeEjectionPoint.right * cartridgeEjectionForce,
                            ForceMode.Impulse);
            }
        }

        StartCoroutine(endAnimations());
        StartCoroutine(endLight());
        StartCoroutine(canswitchshoot());

        // Ammo & cooldown
        currentAmmoInMag--;
        shootTimer = shootCooldown;
    }

    void Reload()
    {
        switchCooldown -= Time.deltaTime;

        if (isReloading || currentAmmoInStorage <= 0)
            return;

        int bulletsToReload = maxAmmoInMag - currentAmmoInMag;
        if (bulletsToReload <= 0)
        {
            Debug.Log("Cannot reload (mag already full).");
            return;
        }

        if (gun != null)
        {
            gun.SetBool("reload", true);
            StartCoroutine(endAnimations());
        }

        int bulletsAvailable = Mathf.Min(bulletsToReload, currentAmmoInStorage);
        currentAmmoInMag += bulletsAvailable;
        currentAmmoInStorage -= bulletsAvailable;

        Debug.Log("Reloaded " + bulletsAvailable + " bullets");

        StartCoroutine(ReloadCooldown());
    }

    IEnumerator ReloadCooldown()
    {
        isReloading = true;
        canShoot = false;
        canSwitch = false;

        yield return new WaitForSeconds(reloadCooldown);

        isReloading = false;
        canShoot = true;
        canSwitch = true;
    }

    IEnumerator endAnimations()
    {
        yield return new WaitForSeconds(.1f);
        if (gun != null)
        {
            gun.SetBool("shoot", false);
            gun.SetBool("reload", false);
        }
    }

    IEnumerator endLight()
    {
        yield return new WaitForSeconds(.1f);
        if (muzzleFlashLight != null)
            muzzleFlashLight.SetActive(false);
    }

    IEnumerator canswitchshoot()
    {
        yield return new WaitForSeconds(shootCooldown);
        canSwitch = true;
    }
}
