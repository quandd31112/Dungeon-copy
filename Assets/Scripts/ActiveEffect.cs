using System;

[Serializable]
public class ActiveEffect
{
    public StatusEffectType effectType;
    public float duration;  
    public float magnitude; 
    
    // --- MỚI: Biến lưu số lớp cộng dồn ---
    public int stack; 

    public ActiveEffect(StatusEffectType type, float duration, float magnitude, int stack = 1)
    {
        this.effectType = type;
        this.duration = duration;
        this.magnitude = magnitude;
        this.stack = stack;
    }
}

[Serializable]
public class ActiveWeaponEffect
{
    public WeaponEffect effectType;
    public float duration;
    public float magnitude;
    public int stack;

    public ActiveWeaponEffect(WeaponEffect type, float duration, float magnitude, int stack = 1)
    {
        this.effectType = type;
        this.duration = duration;
        this.magnitude = magnitude;
        this.stack = stack;
    }
}
