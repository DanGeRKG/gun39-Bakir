using UnityEngine;

public class Health : MonoBehaviour
{
    public float maxHealth = 100f;
    public float currentHealth;

    private void Start()
    {
        currentHealth = maxHealth;
    }

    public void TakeDamage(float amount)
    {
        currentHealth -= amount;
        Debug.Log(gameObject.name + " получил урон! Осталось ХП: " + currentHealth);

        PlayerStateMachine psm = GetComponent<PlayerStateMachine>();
        if (psm != null)
        {
            psm.ChangeState(psm.StunnedState);
        }

        EnemyStateMachine esm = GetComponent<EnemyStateMachine>();
        if (esm != null)
        {
            esm.ChangeState(esm.HittedState); 
        }

        if (currentHealth <= 0)
        {
            Destroy(gameObject);
        }
    }

    public void Heal(float percent)
    {
        float healAmount = maxHealth * (percent / 100f);
        currentHealth += healAmount;

        if (currentHealth > maxHealth)
        {
            currentHealth = maxHealth;
        }

        Debug.Log("Вылечились! Текущее здоровье: " + currentHealth);
    }
}