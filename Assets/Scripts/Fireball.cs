using UnityEngine;

public class Fireball : MonoBehaviour
{
    public float speed = 10f;
    public float lifeTime = 2f;

    public float damage = 20f;
    public float healPercentage = 15f; 

    private Health playerHealth; 

    private void Start()
    {
        Destroy(gameObject, lifeTime);
    }

    private void Update()
    {
        transform.Translate(Vector3.right * speed * Time.deltaTime);
    }

    public void SetPlayerHealth(Health hp)
    {
        playerHealth = hp;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Enemy"))
        {
            Health enemyHealth = collision.GetComponent<Health>();
            if (enemyHealth != null)
            {
                enemyHealth.TakeDamage(damage); 

                if (playerHealth != null)
                {
                    playerHealth.Heal(healPercentage); 
                }
            }
            Destroy(gameObject);
        }
    }
}