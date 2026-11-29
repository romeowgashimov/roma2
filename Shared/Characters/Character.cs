using System;
using System.Collections.Generic;
using System.Linq;
using GodotDict = Godot.Collections.Dictionary;
using Godot;
using ROMA2.Shared.Data;
using ROMA2.Shared.Interfaces;
using ROMA2.Shared.Projectiles;

namespace ROMA2.Shared.Characters;

public abstract partial class Character : CharacterBody3D, INetworkTransform, ITickable, IDamageable, IEffectable
{
    [Export] protected float _rangedAttackCooldown = 0.5f;
    protected float _rangedAttackCurrentTime;
    [Export] protected float _rangedAttackDelay = 0.2f;
    protected bool _isRangedAttacking;
    protected float _rangedAttackDelayTimer;
    protected int _rangedAttackConfigId;
    private AnimationState _animationState;
    protected ClientInput _input; 
    protected List<DamageCalculator> _damageCalculators = new();
    protected List<EffectModifier> _effectModifiers = new();
    private bool _isTicking;
    private readonly List<Effect> _effects = new();
    private readonly List<Effect> _toAdd = new();

    public readonly float Gravity = 9.8f; 
    public readonly float JumpVelocity = 4.5f;

    [Export] public float RotationSmoothing = 10f;

    [Export] public Vector3 NetworkPosition { get; set; }
    [Export] public Quaternion NetworkQuaternion { get; set; }
    [Export] public AnimationState AnimationState 
    { 
        get 
        { 
            return _animationState;
        }
        set
        {
            _animationState = value;

            AnimationStateChanged?.Invoke(value);
        }
    }
    [Export] public byte CastOrUseAbilityIndex { get; set; } = byte.MinValue;
    [Export] public uint ServerTick { get; set; }

    [Export] public float CurrentHealth { get; set; }
    [Export] public float MoveSpeed { get; set; } = 5;

    public long OwnerPeer { get; set; }
    public int Reference { get; set; }
    public AnimationState PreviousAnimationState { get; set; }
    public abstract ClientInput Input { get; set; }
    public List<NetworkState> StateBuffer { get; set; }
    public float VirtualRenderTick { get; set; } = -1;
    [Export] public MultiplayerSynchronizer Synchronizer { get; set; }
    public ProjectileExtendedFactory ProjectileFactory { get; private set; }

    public event Action<int, int, int, byte, byte, float, float, byte[], bool> SyncEffect;
    public event Action<AnimationState> AnimationStateChanged;

    public int GetCollisions()
    {
        int count = GetSlideCollisionCount();
        int added = 0;
        
        for (int i = 0; i < count; i++)
        {
            var collision = GetSlideCollision(i);
            if (collision.GetCollider() is Character character)
            {
                // AddCollision(character);
                added++;
            }
        }
        return added;
    }

    public virtual void Init(ProjectileExtendedFactory projFactory)
    {
        ProjectileFactory = projFactory;
        AnimationState = AnimationState.Idle;
        StateBuffer = new(10);
    }

    public void Tick(float delta)
    {
        _isTicking = true;

        for (int i = _effects.Count - 1; i >= 0; i--)
        {
            var effect = _effects[i];
            
            effect.Tick(delta);

            if (effect.End)
            {
                // Быстрое удаление O(1): ставим последний элемент на место удаляемого
                int lastIndex = _effects.Count - 1;
                _effects[i] = _effects[lastIndex];
                _effects.RemoveAt(lastIndex);

                UnsubscribeEffect(effect);

                effect.Reset();
            }
        }

        _isTicking = false;

        if (_toAdd.Count > 0)
        {
            _effects.AddRange(_toAdd);
            _toAdd.Clear();
        }

        OnTick(delta);
    }

    protected virtual void OnTick(float delta) { }

    public void TakeDamage(Damage damage)
    {
        foreach (var calculator in _damageCalculators)
        {
            calculator(ref damage);

            if (damage.Amount <= 0)
                break;
        }

        if (damage.Amount > 0)
            ApplyFinalDamage(damage);
    }

    private void ApplyFinalDamage(Damage damage)
    {
        int finalDamage = (int)Math.Clamp(damage.Amount, 0, CurrentHealth);
        CurrentHealth -= finalDamage;

        if (damage.Sender is Character character)
            // Мб, сделать интерфейс для тех, кому нужно отправлять обработанный урон,
            // условным вампризмом могут обладать не только персонажи
            // character.SendFinalDamage(damage); 

        if (CurrentHealth <= 0)
            QueueFree();
    }

    public void TakeEffect(Effect effect)
    {
        var effects = GetEffects(effect.Identifier);

        if (effects != null)
        {
            foreach (var activeEffect in effects)
                if (activeEffect.Equals(effect))
                {
                    activeEffect.Update();
                    
                    return;
                }
        }

        foreach (var modifier in _effectModifiers)
        {
            modifier(effect);

            if (effect.End)
                return;
        }

        effect.Init(this);

        if (_isTicking) _toAdd.Add(effect);
        else _effects.Add(effect);
    }

    public IEnumerable<Effect> GetEffects(int identifier)
    {
        return _effects.FindAll(x => x.Identifier == identifier);
    }

    public bool HasEffect(int identifier)
    {
        return _effects.FirstOrDefault(x => x.Identifier == identifier) != default;
    }

    // CharacterRpcHandler
    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    public virtual void SyncCharacterRpc(GodotDict data)
    {
        
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void SyncEffectRpc(
        int effectId, 
        int senderRef, 
        int receiverRef, 
        byte source, 
        byte sourceId, 
        float duration, 
        float currTime,
        byte[] payload,
        bool end) =>
        SyncEffect?.Invoke(effectId, senderRef, receiverRef, source, sourceId, duration, currTime, payload, end);

    private void OnSyncEffectRpc(Effect effect)
    {
        if (effect is ServerEffect serverEffect)
        {
            Rpc(
                nameof(SyncEffectRpc), 
                serverEffect.Identifier,
                serverEffect.SenderReference,
                serverEffect.ReceiverReference,
                (byte)serverEffect.Source,
                serverEffect.SourceIdentifier,
                serverEffect.Duration,
                serverEffect.CurrentTime,
                serverEffect.Serialize(),
                serverEffect.End);
        }
    }

    public Effect FindEffect(int effectId, int senderRef, EffectSource source, int sourceId)
    {
        foreach (var effect in _effects)
        {
            if (effect.Equals(effectId, senderRef, source, sourceId))
                return effect;
        }

        return null;
    }

    protected void SubscribeEffect(Effect effect)
    {
        effect.Added += OnSyncEffectRpc;
        effect.Updated += OnSyncEffectRpc;
        effect.Ended += OnSyncEffectRpc;
    }

    protected void UnsubscribeEffect(Effect effect)
    {
        effect.Added -= OnSyncEffectRpc;
        effect.Updated -= OnSyncEffectRpc;
        effect.Ended -= OnSyncEffectRpc;
    }
}