using System;
using System.Collections.Generic;
using ROMA2.Shared.Data;
using ROMA2.Shared.Repositories;
using ROMA2.Shared.Characters;
using static ROMA2.Shared.Configurations.EffectConfiguration;

namespace ROMA2.Client.Logic.Effects;

public class EffectFactory(CharacterRepository charRepo)
{
    private Dictionary<int, Func<byte[], Character, Effect>> _factories = new()
    {
        { GetEffectIdentifier(nameof(NeedleworkEffect)), (rawBytes, sender) => new NeedleworkEffect(rawBytes, sender) }
    };

    public bool TryCreate(
        int effectId, 
        int senderRef, 
        int receiverRef, 
        byte source, 
        byte sourceId, 
        float duration, 
        float currTime,
        byte[] payload,
        bool end,
        out Effect effect)
    {
        if (_factories.TryGetValue(effectId, out var factory))
        {
            effect = factory(payload, charRepo.Get(senderRef));
            effect.Source = (EffectSource)source;
            effect.SourceIdentifier = sourceId;
            effect.Duration = duration;
            effect.CurrentTime = currTime;
            effect.End = end;

            return true;
        }

        effect = null;
        return false;
    }
}