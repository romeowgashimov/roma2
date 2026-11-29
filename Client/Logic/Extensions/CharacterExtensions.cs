using ROMA2.Client.Logic.Interfaces;
using ROMA2.Shared.Characters;
using ROMA2.Shared.Data;

namespace ROMA2.Client.Logic.Extensions;

public static class CharacterExtensions
{
    private const string IDLE_STATE = "Idle_anm"; 
    private const string WALK_STATE = "Run_anm";

    public static void Animate(this Character character, AnimationState state)
    {
        if (character is IClientCharacter clientCharacter)
            switch (state)
            {
                case AnimationState.Idle:
                    clientCharacter.AnimationStateMachine.Travel(IDLE_STATE);
                    character.PreviousAnimationState = character.AnimationState;
                    break;
                    
                case AnimationState.Walk:
                    clientCharacter.AnimationStateMachine.Travel(WALK_STATE);
                    character.PreviousAnimationState = character.AnimationState;
                    break;
            }
    }

    public static void ClientSyncEffect(
        this Character character, 
        int effectId, 
        int senderRef, 
        int receiverRef, 
        byte source, 
        byte sourceId, 
        float duration, 
        float currTime,
        byte[] payload,
        bool end)
    {
        var effect = (ClientEffect)character.FindEffect(effectId, senderRef, (EffectSource)source, sourceId);

        if (effect == null)
        {
            if (character is IClientEffectable effectable)
                if (effectable.EffectFactory != null 
                    && effectable.EffectFactory.TryCreate(effectId, 
                                                          senderRef, 
                                                          receiverRef, 
                                                          source, 
                                                          sourceId, 
                                                          duration, 
                                                          currTime,
                                                          payload,
                                                          end,
                                                          out var newEffect))
                {
                    effectable.TakeEffect(newEffect);

                    return;
                }
        }

        else 
        {
            effect.Source = (EffectSource)source;
            effect.SourceIdentifier = sourceId;
            effect.Duration = duration;
            effect.CurrentTime = currTime;
            effect.End = end;
            effect.Deserialize(payload);
        }
    }
}