using System;
using MemoryPack;
using ROMA2.Shared.Characters;
using ROMA2.Shared.Interfaces;

namespace ROMA2.Shared.Data;

public abstract class Effect(
    Character sender, 
    EffectSource source, 
    int sourceIdentifier, 
    float duration) : ITickable
{
    private bool _end;

    public float Duration { get; set; } = duration;
    public float CurrentTime { get; set; }
    public bool End 
    { 
        get => _end;
        set
        {
            if (Immutable && CurrentTime < Duration) return;

            if (!value) return;

            Ended?.Invoke(this);

            _end = value;
        }
    }
    public bool Immutable { get; protected set; }
    public int Identifier { get; init; }
    public EffectSource Source { get; set; } = source;
    // Какое конкретное умение или предмет спровоцировало эффект
    public byte SourceIdentifier { get; set; } = (byte)sourceIdentifier;
    public Character Sender { get; init; } = sender;
    public int SenderReference { get; init; } = sender.Reference;
    public IEffectable Receiver { get; set; }
    public int ReceiverReference { get; set; }

    public event Action<Effect> Added;
    public event Action<Effect> Updated;
    public event Action<Effect> Ended;

    public Effect(Character sender) : this(
        sender, 
        EffectSource.Unknown, 
        byte.MaxValue, 
        float.MaxValue) { }

    public void Init(Character receiver)
    {
        Receiver = receiver;
        ReceiverReference = receiver.Reference;

        OnInit();

        Added?.Invoke(this);
    }

    protected virtual void OnInit() { }

    public void Tick(float delta)
    {
        CurrentTime += delta;

        if (CurrentTime >= Duration) 
            End = true;

        OnTick(delta);
    }

    protected virtual void OnTick(float delta) { }

    public void Update()
    {
        OnUpdate();

        Updated?.Invoke(this);
    }

    protected virtual void OnUpdate() { }

    public virtual void Reset() { }

    public bool Equals(Effect effect)
    {
        if (Identifier == effect.Identifier
            && Sender == effect.Sender
            && Source == effect.Source 
            && SourceIdentifier == effect.SourceIdentifier)
            return true; 

        return false;
    }

    public bool Equals(int effectId, int senderRef, EffectSource source, int sourceId)
    {
        if (Identifier == effectId
            && SenderReference == senderRef
            && Source == source 
            && SourceIdentifier == sourceId)
            return true; 

        return false;
    }
}

public abstract class ClientEffect(Character sender) : Effect(sender)
{
    public virtual void Deserialize(byte[] rawBytes) { }
}

public abstract class ClientEffect<TData>(Character sender) : ClientEffect(sender) where TData : struct
{
    public override void Deserialize(byte[] rawBytes)
    {
        TData data = MemoryPackSerializer.Deserialize<TData>(rawBytes);
        ApplyData(data);
    }

    protected abstract void ApplyData(TData data);
}

public abstract class ServerEffect(
    Character sender,
    EffectSource source, 
    int sourceIdentifier, 
    float duration) : Effect(sender, source, sourceIdentifier, duration)
{
    public virtual byte[] Serialize() => [];
}

public abstract class ServerEffect<TData>(
    Character sender,
    EffectSource source, 
    int sourceIdentifier, 
    float duration) : ServerEffect(sender, source, sourceIdentifier, duration) where TData : struct
{
    protected abstract TData CreateData();

    public override byte[] Serialize()
    {
        TData data = CreateData();
        return MemoryPackSerializer.Serialize(data);
    }
}

public enum EffectSource : byte
{
    Ability = 0,
    Item    = 1,

    Unknown = byte.MaxValue
}

public delegate void EffectModifier(Effect effect);
