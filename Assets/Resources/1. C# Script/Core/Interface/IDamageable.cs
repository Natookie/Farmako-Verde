public interface IDamageable
{
    void TakeDamage(float amount);
}

//Marker
public interface IMineable : IDamageable { }
public interface IEnemy : IDamageable { }