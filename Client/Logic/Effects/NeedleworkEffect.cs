using System.Collections.Generic;
using ROMA2.Client.Logic.Projectiles;
using ROMA2.Shared.Characters;
using ROMA2.Shared.Data;
using static ROMA2.Shared.Configurations.EffectConfiguration;

namespace ROMA2.Client.Logic.Effects;

public class NeedleworkEffect : ClientEffect<NeedleworkEffectDto>
{
    private List<ClientNeedle> _needles = new();

    public NeedleworkEffect(
        byte[] rawBytes, 
        Character sender) : base(sender) 
    {
        Identifier = GetEffectIdentifier(nameof(NeedleworkEffect));
        Deserialize(rawBytes);
    }
    
    public override void Reset()
    {
        foreach (var needle in _needles)
            needle.Unhighlight();

        _needles.Clear();
    }

    protected override void ApplyData(NeedleworkEffectDto data)
    {
        _needles.Clear();

        var projFactory = Sender.ProjectileFactory;

        foreach (int needleRef in data.NeedlesReferences)
        {
            ClientNeedle needle = (ClientNeedle)projFactory.GetActiveProjectile(needleRef);

            _needles.Add(needle);

            needle.Highlight();
        }
    }
}