using System;
using ROMA2.Server.Logic.Characters;
using ROMA2.Shared.Characters;
using ROMA2.Shared.Data;
using static ROMA2.Shared.Configurations.EffectConfiguration;

namespace ROMA2.Server.Logic.Effects;

public class NeedleworkEffect : ServerEffect<NeedleworkEffectDto>
{
    public NeedleworkEffect(
        Character sender,
        EffectSource source,
        byte sourceIdentifier,
        float duration) : base(sender, source, sourceIdentifier, duration) =>
        Identifier = GetEffectIdentifier(nameof(NeedleworkEffect));

    protected override NeedleworkEffectDto CreateData()
    {
        if (Sender is ServerAurora aurora)
        {
            var count = aurora.Needles.Count;

            var needleArr = new int[count];

            for (int i = 0; i < count; i++)
                needleArr[i] = aurora.Needles[i].Reference;

            return new() { NeedlesReferences = needleArr };
        }

        throw new Exception();
    }

    protected override void OnUpdate() => CurrentTime = 0;
}