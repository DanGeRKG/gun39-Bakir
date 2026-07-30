using UniRx;

public class PlayerModel
{
    public ReactiveProperty<int> Health { get; } = new ReactiveProperty<int>(100);
    public ReactiveProperty<int> Score { get; } = new ReactiveProperty<int>(0);

    public void TakeDamage(int damage)
    {
        Health.Value -= damage;
    }

    public void Heal(int amount)
    {
        Health.Value += amount;
        if (Health.Value > 100)
        {
            Health.Value = 100;
        }
    }

    public void AddScore(int amount)
    {
        Score.Value += amount;
    }
}