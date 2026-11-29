using MemoryPack;

namespace ROMA2.Shared.Data;

[MemoryPackable]
public partial struct NeedleworkEffectDto
{
    public int[] NeedlesReferences { get; set; }
}