using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class Player : MonoBehaviour
{
    [Header("Health")]
    public int startingHealth;
    private bool canTakeDamage = true;

    [Header("Movement")]
    public float rotationSpeed;
    public float velocityLimit;
    public float acceleration = 10f;
    public float decelaration = 8f;

    [Header("Gravitational Force")]
    public LayerMask planetMask;
    public float planetDetectionRadius = 4f;

    [Header("Cannon")]
    public GameObject cannonObject;
    public GameObject bulletPrefab;
    public float shootingCooldown = 0.15f;
    public KeyCode shootingKey = KeyCode.Mouse0;

    [Header("VFX")]
    public ParticleSystem explosion;
    public ParticleSystem cannonVFX;
    public GameObject engineAnimation;
    public GameObject puffLeft, puffRight;

    [Header("UI")]
    public TextMeshProUGUI healthText;
    public GameObject DeathScreen;
    public Image tripleShot, energyShield, potatoBomb;
    public Transform worldSpaceCanvasPivot;
    private Canvas worldSpaceCanvas;
    private TextMeshProUGUI PowerUpText;

    [Header("Power Ups Stuff")]
    bool tripleShotActive = false, shieldActive = false, hasPotatoBomb = false;
    public float tripleShotDuration = 30f;
    public KeyCode bombKey;
    public PotatoBomb bombObject;
    public GameObject cannon2, cannon3;
    public Transform pivot, pivot2, pivot3;
    float timer;
    public SpriteRenderer shieldSprite;

    [Header("Private Variables")]
    private float vertical, horizontal;
    private float shootTimer, flashTimer;
    public float velocity;
    private float startingCamSize;
    private bool spriteBool = false;
    private Collider2D[] planets;
    private Rigidbody2D rb;
    private CapsuleCollider2D collider;
    private AudioManager audioManager;
    private SpriteRenderer renderer;
    private Vector2 startPivotPos;

    [HideInInspector]
    public int currentHealth;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        collider = GetComponent<CapsuleCollider2D>();
        renderer = GetComponent<SpriteRenderer>();
        worldSpaceCanvas = GetComponentInChildren<Canvas>();

        if(worldSpaceCanvas != null && worldSpaceCanvas.worldCamera == null)
        {
            worldSpaceCanvas.worldCamera = Camera.main;
        }
        PowerUpText = worldSpaceCanvas.GetComponentInChildren<TextMeshProUGUI>();
    }

    void Start()
    {
        audioManager = FindObjectOfType<AudioManager>();

        currentHealth = startingHealth;
        shootTimer = shootingCooldown;
        flashTimer = 0.125f;
        timer = tripleShotDuration;
        startingCamSize = Camera.main.orthographicSize;

        startPivotPos = worldSpaceCanvasPivot.transform.localPosition;
        if (currentHealth > 0)
        {
            audioManager.Play("Jet Engine");
        }
    }

    void Update()
    {
        engineAnimation.gameObject.SetActive(vertical == 1);

        if(vertical == 1 && velocity > 0f)
        {
            audioManager.sounds[5].source.UnPause();
        }

        else
        {
            audioManager.sounds[5].source.Pause();
        }

        if (currentHealth <= 0 && DeathScreen != null)
            Die();
        
        
        UIElements();
        ShootingTimer();
        VelocityControl();
        InvulnerablePerks();
        PuffControl();
        CameraSizeChange();
        HealthControl();
        ActivatePotatoBomb();
        SetPivots();
        SFX();

        if(tripleShotActive)
        {
            TripleShots();
        }

        if(energyShield != null)
        {
            energyShield.gameObject.SetActive(shieldActive);
            shieldSprite.enabled = shieldActive;
            potatoBomb.gameObject.SetActive(hasPotatoBomb);
        }
        if(tripleShot !=null)
        {
            tripleShot.fillAmount = timer / tripleShotDuration;
            cannon2.SetActive(tripleShotActive);
            cannon3.SetActive(tripleShotActive);
            tripleShot.gameObject.SetActive(tripleShotActive);
        }
    }

    private void FixedUpdate()
    {
        Movement();
        GravityOfYou();
        Rotate();
        Shoot();
    }

    void Movement()
    {
        vertical = Input.GetAxisRaw("Vertical");
        horizontal = Input.GetAxisRaw("Horizontal");

        if (vertical == 1)
            rb.AddForce(transform.up * vertical * acceleration);
        else if (vertical == -1)
            rb.AddForce(rb.linearVelocity * vertical * decelaration);

        velocity = rb.linearVelocity.magnitude;
        
    }

    void GravityOfYou()
    {
        planets = Physics2D.OverlapCircleAll(transform.position, planetDetectionRadius, planetMask);

        if (planets != null)
        {
            foreach (Collider2D planet in planets)
            {
                Vector2 direction = planet.transform.position - transform.position;
                rb.AddForce(direction * 0.1f);
            }
        }

        else
            return;
    }

    void Rotate()
    {
        transform.Rotate(0f, 0f, -horizontal * rotationSpeed);
        worldSpaceCanvasPivot.transform.rotation = Quaternion.identity;        
    }

    void Shoot()
    {
        if(Input.GetKey(shootingKey) && shootTimer <= 0f)
        {
            audioManager.Play("Shoot");
            cannonVFX.Play();
            Instantiate(bulletPrefab, cannonObject.transform.position, cannonObject.transform.rotation);
            if(cannon2.activeInHierarchy && cannon3.activeInHierarchy)
            {
                Instantiate(bulletPrefab, cannon2.transform.position, cannon2.transform.rotation);
                Instantiate(bulletPrefab, cannon3.transform.position, cannon3.transform.rotation);
            }
            shootTimer = shootingCooldown;
        }
    }

    public void TakeDamage(int damage)
    {
        if(canTakeDamage)
        {
            if(!shieldActive)
            {
                audioManager.Play("Player Damaged");
                currentHealth -= damage;
                StartCoroutine(InvulnerableFrames());
            }

            if (shieldActive)
            {
                shieldActive = false;
            }
        }

        else
        {
            return;
        }
    }

    public void Die()
    {
        Instantiate(explosion.gameObject, transform.position - Vector3.one, explosion.transform.rotation);
        audioManager.PlayRandomExlposion();
        if(DeathScreen  != null)
        {
            DeathScreen.SetActive(true);
            //game over
            Destroy(gameObject);
        }
    }

    IEnumerator InvulnerableFrames()
    {
        canTakeDamage = false;
        yield return new WaitForSeconds(3f);
        canTakeDamage = true;
    }

    void UIElements()
    {
        if(healthText  != null)
        {
            healthText.text = currentHealth.ToString();
        }
    }

    void ShootingTimer()
    {
        shootTimer -= Time.deltaTime;

        if(shootTimer <= 0f)
        {
            shootTimer = 0f;
        }
    }

    void VelocityControl()
    {
        if (velocity >= velocityLimit)
        {
            velocity = velocityLimit;
        }

        if (vertical == -1 && velocity < 0.01f)
        {
            rb.linearVelocity = Vector3.zero;
        }
    }

    void InvulnerablePerks()
    {
        if (!canTakeDamage)
        {
          //  collider.enabled = false;
            FlashingSprite();
        }
        else
        {
           // collider.enabled = true;
            renderer.enabled = true;
        }
    }

    void FlashingSprite()
    {
        flashTimer -= Time.deltaTime;

        if (flashTimer <= 0f)
        {
            spriteBool = !spriteBool;
            flashTimer = 0.125f;
        }

        renderer.enabled = spriteBool;
        engineAnimation.gameObject.GetComponent<SpriteRenderer>().enabled = spriteBool;
        puffLeft.gameObject.GetComponent<SpriteRenderer>().enabled = spriteBool;
        puffRight.gameObject.GetComponent<SpriteRenderer>().enabled = spriteBool;
    }

    void PuffControl()
    {
        if(horizontal == -1)
        {
            puffRight.gameObject.SetActive(true);
        }

        if(horizontal == 1)
        {
            puffLeft.gameObject.SetActive(true);
        }

        if(horizontal == 0)
        {
            puffRight.gameObject.SetActive(false);
            puffLeft.gameObject.SetActive(false);
        }
    }

    void CameraSizeChange()
    {
        Camera.main.orthographicSize = startingCamSize + rb.linearVelocity.magnitude;

        if(Camera.main.orthographicSize >= 10f)
        {
            Camera.main.orthographicSize = 10f;
        }
    }

    void HealthControl()
    {
        if (currentHealth >= startingHealth)
            currentHealth = startingHealth;
    }

    void SFX()
    {
        if(currentHealth <= 0)
        {
            audioManager.sounds[5].source.Stop();
        }

        if(horizontal != 0 && !audioManager.sounds[6].source.isPlaying)
        {
            audioManager.Play("Rotating Ship");
        }

        else if(horizontal == 0)
        {
            audioManager.sounds[6].source.Stop();
        }
    }

    void TripleShots()
    {
        timer -= Time.deltaTime;

        if(timer <= 0f)
        {
            timer = tripleShotDuration;
            tripleShotActive = false;
        }
    }

    public void TripleShotsActive()
    {
        tripleShotActive = true;
        PowerUpText.text = "Triple Shot";
        StartCoroutine(ActivatePowerupText());
    }

    public void EnergyShieldActive()
    {
        shieldActive = true;
        PowerUpText.text = "Energy Shield";
        StartCoroutine(ActivatePowerupText());
    }

    public void PotatoBomb()
    {
        hasPotatoBomb = true;
        PowerUpText.text = "Potato Nuke";
        StartCoroutine(ActivatePowerupText());
    }

    void ActivatePotatoBomb()
    {
        if (hasPotatoBomb)
        {
            //UI Update
            if (Input.GetKeyDown(bombKey))
            {
                Instantiate(bombObject, transform.position, Quaternion.identity);
                hasPotatoBomb = false;
            }
        }

        else
            return;
    }

    public IEnumerator ActivatePowerupText()
    {
        PowerUpText.enabled = true;
        yield return new WaitForSeconds(3f);
        PowerUpText.enabled = false;
    }

    void SetPivots()
    {
        pivot2.eulerAngles = new Vector3(0f, 0f, pivot.rotation.z + 120f);
        pivot3.eulerAngles = new Vector3(0f, 0f, pivot.rotation.z + 240f);
    }

    public void ResetTripleShots()
    {
        timer = tripleShotDuration;
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, planetDetectionRadius);
    }
}
